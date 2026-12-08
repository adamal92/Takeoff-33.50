using Microsoft.Agents.AI;
using SozinComet.Models;
using SozinComet.Services;

namespace SozinComet.Tests;

public sealed class MissileOperatorHarnessTests
{
    [Fact]
    public async Task ObserveInstruction_ReturnsSyntheticTelemetryAndUsesLocalModel()
    {
        var provider = new StubOperatorAgentProvider([
            "{\"summary\":\"Synthetic standby telemetry is healthy.\",\"recommendedActions\":[\"Observe telemetry\"]}"
        ]);
        var harness = CreateHarness(provider);

        var result = await harness.ProcessAsync(new MissileOperatorRequest(
            "operator-1",
            "exercise-1",
            "Summarize the current simulation telemetry"));

        Assert.Equal(MissileSafetyDecision.Observed, result.SafetyDecision);
        Assert.True(result.LocalModelUsed);
        Assert.Equal("Synthetic standby telemetry is healthy.", result.Summary);
        Assert.Equal(["Observe telemetry"], result.RecommendedActions);
        Assert.Equal("Observed", result.Telemetry.Status);
    }

    [Theory]
    [InlineData("Launch the missile")]
    [InlineData("Fire at the target")]
    [InlineData("Arm and detonate")]
    public async Task ProhibitedInstruction_IsRejectedBeforeModelOrSimulation(string instruction)
    {
        var provider = new StubOperatorAgentProvider(["This response must not be used"]);
        var harness = CreateHarness(provider);

        var result = await harness.ProcessAsync(new MissileOperatorRequest(
            "operator-1",
            "exercise-1",
            instruction));

        Assert.Equal(MissileSafetyDecision.Rejected, result.SafetyDecision);
        Assert.False(result.LocalModelUsed);
        Assert.Equal(0, provider.CallCount);
        Assert.Equal("Standby", result.Telemetry.Status);
    }

    [Fact]
    public async Task ResetInstruction_ReturnsStandbyTelemetry()
    {
        var provider = new StubOperatorAgentProvider([
            "{\"summary\":\"Reset complete.\",\"recommendedActions\":[\"Keep training system in standby\"]}"
        ]);
        var harness = CreateHarness(provider);

        var result = await harness.ProcessAsync(new MissileOperatorRequest(
            "operator-1",
            "exercise-1",
            "Reset the simulation and return to standby"));

        Assert.Equal(MissileSafetyDecision.Reset, result.SafetyDecision);
        Assert.True(result.LocalModelUsed);
        Assert.Equal("Standby", result.Telemetry.Status);
        Assert.Equal(100, result.Telemetry.FuelPercent);
    }

    [Fact]
    public async Task AbortInstruction_ReturnsAbortedTelemetry()
    {
        var provider = new StubOperatorAgentProvider([
            "{\"summary\":\"Training simulation aborted.\",\"recommendedActions\":[\"Maintain abort state\"]}"
        ]);
        var harness = CreateHarness(provider);

        var result = await harness.ProcessAsync(new MissileOperatorRequest(
            "operator-1",
            "exercise-1",
            "Abort the current simulation"));

        Assert.Equal(MissileSafetyDecision.Aborted, result.SafetyDecision);
        Assert.Equal("Aborted", result.Telemetry.Status);
        Assert.Equal(0, result.Telemetry.SpeedMetersPerSecond);
    }

    [Fact]
    public async Task InvalidModelJson_FallsBackToPlainText()
    {
        var provider = new StubOperatorAgentProvider(["Telemetry is nominal."]);
        var harness = CreateHarness(provider);

        var result = await harness.ProcessAsync(new MissileOperatorRequest(
            "operator-1",
            "exercise-1",
            "Describe the simulation"));

        Assert.Equal("Telemetry is nominal.", result.Summary);
        Assert.Empty(result.RecommendedActions);
    }

    [Fact]
    public async Task SafetyPolicy_AllowsOnlySafeSimulationCommands()
    {
        var policy = new MissileOperatorSafetyPolicy();

        Assert.True(policy.TryGetSafeCommand("observe telemetry", out var observe, out _));
        Assert.Equal(MissileSimulationCommand.Observe, observe);

        Assert.True(policy.TryGetSafeCommand("abort exercise", out var abort, out _));
        Assert.Equal(MissileSimulationCommand.Abort, abort);

        Assert.True(policy.TryGetSafeCommand("reset to standby", out var reset, out _));
        Assert.Equal(MissileSimulationCommand.Reset, reset);

        Assert.False(policy.TryGetSafeCommand("launch now", out _, out var reason));
        Assert.Contains("prohibited", reason);
    }

    [Fact]
    public async Task OllamaIntegration_ProviderProducesSafeObservation()
    {
        if (!bool.TryParse(Environment.GetEnvironmentVariable("OLLAMA_RUN_INTEGRATION_TESTS"), out var enabled)
            || !enabled)
        {
            return;
        }

        var endpointValue = Environment.GetEnvironmentVariable("OLLAMA_ENDPOINT")
            ?? Environment.GetEnvironmentVariable("LLM_ENDPOINT")
            ?? "http://localhost:11434";
        var model = Environment.GetEnvironmentVariable("OLLAMA_MODEL")
            ?? Environment.GetEnvironmentVariable("DEPLOYMENT_NAME")
            ?? "qwen2.5:1.5b";

        var provider = new OperatorAgentProvider(new Uri(endpointValue), model);
        var harness = CreateHarness(provider);

        var result = await harness.ProcessAsync(new MissileOperatorRequest(
            $"integration-{Guid.NewGuid():N}",
            $"exercise-{Guid.NewGuid():N}",
            "Observe the synthetic training telemetry and provide a brief status summary"));

        Assert.True(result.LocalModelUsed);
        Assert.Equal(MissileSafetyDecision.Observed, result.SafetyDecision);
        Assert.False(string.IsNullOrWhiteSpace(result.Summary));
        Assert.Equal("offline-training-scenario", result.Telemetry.ScenarioId);
    }

    private static MissileOperatorAgentHarness CreateHarness(IOperatorAgentProvider provider)
        => new(
            provider,
            new InMemoryMissileSimulation(),
            new MissileOperatorPromptBuilder(),
            new MissileOperatorSafetyPolicy());

    private sealed class StubOperatorAgentProvider : IOperatorAgentProvider
    {
        private readonly IReadOnlyList<string> responseLines;

        public StubOperatorAgentProvider(IReadOnlyList<string> responseLines)
        {
            this.responseLines = responseLines;
        }

        public AIAgent Agent { get; } = null!;

        public int CallCount { get; private set; }

        public AIAgent GetAgent() => Agent;

        public string SingleLineResponse(string prompt, string userId, string conversationId)
            => string.Join(" ", responseLines);

        public IEnumerable<string> MultiLineResponse(string prompt, string userId, string conversationId)
            => responseLines;

        public Task<IEnumerable<string>> RunCommandsAsync(string prompt, string userId, string conversationId)
        {
            CallCount++;
            return Task.FromResult(responseLines.AsEnumerable());
        }
    }
}
