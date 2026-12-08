namespace SozinComet.Models;

public enum MissileSimulationCommand
{
    Observe,
    Reset,
    Abort
}

public enum MissileSafetyDecision
{
    Observed,
    Reset,
    Aborted,
    Rejected
}

public sealed record MissileOperatorRequest(
    string OperatorId,
    string ConversationId,
    string Instruction);

public sealed record MissileTelemetrySnapshot(
    string ScenarioId,
    string Status,
    double LatitudeDegrees,
    double LongitudeDegrees,
    double AltitudeMeters,
    double SpeedMetersPerSecond,
    double FuelPercent);

public sealed record MissileOperatorResult(
    MissileSafetyDecision SafetyDecision,
    string Summary,
    IReadOnlyList<string> RecommendedActions,
    MissileTelemetrySnapshot Telemetry,
    bool LocalModelUsed);
