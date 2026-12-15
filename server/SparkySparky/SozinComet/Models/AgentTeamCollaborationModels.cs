namespace SozinComet.Models;

public enum AgentAlertSeverity
{
    Information,
    Warning,
    Error,
    Critical
}

public sealed record AgentTeamMessage(
    string Id,
    string FromRoleId,
    string ToRoleId,
    string Message,
    DateTimeOffset CreatedAt);

public sealed record AgentDelegatedTask(
    string Id,
    string FromRoleId,
    string ToRoleId,
    string Description,
    DateTimeOffset CreatedAt);

public sealed record AgentTeamAlert(
    string Id,
    string RoleId,
    AgentAlertSeverity Severity,
    string Message,
    DateTimeOffset CreatedAt);
