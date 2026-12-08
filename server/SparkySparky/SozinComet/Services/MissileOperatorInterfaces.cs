using SozinComet.Models;

namespace SozinComet.Services;

public interface IMissileSimulation
{
    Task<MissileTelemetrySnapshot> GetTelemetryAsync(CancellationToken cancellationToken = default);

    Task<MissileTelemetrySnapshot> ExecuteAsync(
        MissileSimulationCommand command,
        CancellationToken cancellationToken = default);
}

public interface IMissileOperatorPromptBuilder
{
    string Build(MissileOperatorRequest request, MissileTelemetrySnapshot telemetry);
}

public interface IMissileOperatorSafetyPolicy
{
    bool TryGetSafeCommand(
        string instruction,
        out MissileSimulationCommand command,
        out string rejectionReason);
}

public interface IMissileOperatorAgentHarness
{
    Task<MissileOperatorResult> ProcessAsync(
        MissileOperatorRequest request,
        CancellationToken cancellationToken = default);
}
