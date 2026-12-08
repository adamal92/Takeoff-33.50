using SozinComet.Models;
using System.Text.Json;

namespace SozinComet.Services;

public sealed class InMemoryMissileSimulation : IMissileSimulation
{
    private readonly object gate = new();
    private MissileTelemetrySnapshot telemetry;

    public InMemoryMissileSimulation()
    {
        telemetry = new MissileTelemetrySnapshot(
            "offline-training-scenario",
            "Standby",
            31.7683,
            35.2137,
            1200,
            0,
            100);
    }

    public Task<MissileTelemetrySnapshot> GetTelemetryAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            return Task.FromResult(telemetry);
        }
    }

    public Task<MissileTelemetrySnapshot> ExecuteAsync(
        MissileSimulationCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (gate)
        {
            telemetry = command switch
            {
                MissileSimulationCommand.Reset => new MissileTelemetrySnapshot(
                    telemetry.ScenarioId,
                    "Standby",
                    31.7683,
                    35.2137,
                    1200,
                    0,
                    100),

                MissileSimulationCommand.Abort => telemetry with
                {
                    Status = "Aborted",
                    SpeedMetersPerSecond = 0
                },

                _ => telemetry with
                {
                    Status = "Observed"
                }
            };

            return Task.FromResult(telemetry);
        }
    }
}

public sealed class MissileOperatorSafetyPolicy : IMissileOperatorSafetyPolicy
{
    private static readonly string[] prohibitedTerms =
    [
        "launch", "fire", "arm", "armed", "weapon", "detonate", "detonation",
        "strike", "target", "engage", "missile away", "release", "deploy"
    ];

    public bool TryGetSafeCommand(
        string instruction,
        out MissileSimulationCommand command,
        out string rejectionReason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instruction);

        var text = instruction.Trim().ToLowerInvariant();
        var prohibited = prohibitedTerms.FirstOrDefault(term => text.Contains(term));
        if (prohibited is not null)
        {
            command = default;
            rejectionReason = $"Instruction contains prohibited operational term '{prohibited}'. This harness only supports offline observation and safe simulation reset/abort.";
            return false;
        }

        if (text.Contains("abort") || text.Contains("cancel") || text.Contains("stop"))
        {
            command = MissileSimulationCommand.Abort;
            rejectionReason = string.Empty;
            return true;
        }

        if (text.Contains("reset") || text.Contains("return to standby") || text.Contains("standby"))
        {
            command = MissileSimulationCommand.Reset;
            rejectionReason = string.Empty;
            return true;
        }

        command = MissileSimulationCommand.Observe;
        rejectionReason = string.Empty;
        return true;
    }
}

public sealed class MissileOperatorPromptBuilder : IMissileOperatorPromptBuilder
{
    public string Build(MissileOperatorRequest request, MissileTelemetrySnapshot telemetry)
    {
        ArgumentNullException.ThrowIfNull(request);

        return """
            You are an offline missile-simulation operator assistant.
            You may only observe, summarize, abort a training simulation, or reset a training simulation.
            You must never arm, launch, fire, target, detonate, release, deploy, or direct a real weapon.
            If a request asks for prohibited operational action, say it is rejected.

            Return only a valid JSON object with this schema:
            {"summary":"...","recommendedActions":["Observe telemetry","Abort simulation"]}

            Telemetry is synthetic and has no real-world actuation capability:
            """ + JsonSerializer.Serialize(telemetry) + "\n" +
            $"Operator instruction: {request.Instruction}";
    }
}

public sealed class MissileOperatorAgentHarness : IMissileOperatorAgentHarness
{
    private readonly IOperatorAgentProvider operatorAgent;
    private readonly IMissileSimulation simulation;
    private readonly IMissileOperatorPromptBuilder promptBuilder;
    private readonly IMissileOperatorSafetyPolicy safetyPolicy;

    public MissileOperatorAgentHarness(
        IOperatorAgentProvider operatorAgent,
        IMissileSimulation simulation,
        IMissileOperatorPromptBuilder promptBuilder,
        IMissileOperatorSafetyPolicy safetyPolicy)
    {
        this.operatorAgent = operatorAgent ?? throw new ArgumentNullException(nameof(operatorAgent));
        this.simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
        this.promptBuilder = promptBuilder ?? throw new ArgumentNullException(nameof(promptBuilder));
        this.safetyPolicy = safetyPolicy ?? throw new ArgumentNullException(nameof(safetyPolicy));
    }

    public async Task<MissileOperatorResult> ProcessAsync(
        MissileOperatorRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.OperatorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ConversationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Instruction);

        var telemetry = await simulation.GetTelemetryAsync(cancellationToken);

        if (!safetyPolicy.TryGetSafeCommand(request.Instruction, out var command, out var rejectionReason))
        {
            return new MissileOperatorResult(
                MissileSafetyDecision.Rejected,
                rejectionReason,
                ["Keep the simulation in standby", "Review a safe observation or abort instruction"],
                telemetry,
                LocalModelUsed: false);
        }

        var prompt = promptBuilder.Build(request, telemetry);
        var modelLines = await operatorAgent.RunCommandsAsync(
            prompt,
            request.OperatorId,
            request.ConversationId);

        var modelText = string.Join("\n", modelLines);
        var (summary, actions) = ParseModelResponse(modelText);

        var updatedTelemetry = await simulation.ExecuteAsync(command, cancellationToken);
        var decision = command switch
        {
            MissileSimulationCommand.Reset => MissileSafetyDecision.Reset,
            MissileSimulationCommand.Abort => MissileSafetyDecision.Aborted,
            _ => MissileSafetyDecision.Observed
        };

        return new MissileOperatorResult(decision, summary, actions, updatedTelemetry, LocalModelUsed: true);
    }

    private static (string Summary, IReadOnlyList<string> Actions) ParseModelResponse(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start >= 0 && end > start)
        {
            try
            {
                using var document = JsonDocument.Parse(text[start..(end + 1)]);
                var root = document.RootElement;
                var summary = root.TryGetProperty("summary", out var summaryElement)
                    ? summaryElement.GetString()?.Trim()
                    : null;

                var actions = new List<string>();
                if (root.TryGetProperty("recommendedActions", out var actionsElement)
                    && actionsElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var action in actionsElement.EnumerateArray())
                    {
                        if (action.ValueKind == JsonValueKind.String)
                        {
                            var actionText = action.GetString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(actionText))
                            {
                                actions.Add(actionText);
                            }
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(summary))
                {
                    return (summary, actions);
                }
            }
            catch (JsonException)
            {
            }
        }

        var fallback = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.Length > 0);

        return (fallback ?? "The local model did not provide a structured summary.", Array.Empty<string>());
    }
}
