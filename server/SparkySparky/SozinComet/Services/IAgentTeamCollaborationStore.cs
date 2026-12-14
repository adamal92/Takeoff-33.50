using SozinComet.Models;

namespace SozinComet.Services;

public interface IAgentTeamCollaborationStore
{
    AgentTeamMessage SendMessage(
        AgentToolContext context,
        string recipientRoleId,
        string message);

    AgentDelegatedTask DelegateTask(
        AgentToolContext context,
        string recipientRoleId,
        string description);

    AgentTeamAlert RaiseAlert(
        AgentToolContext context,
        AgentAlertSeverity severity,
        string message);

    IReadOnlyList<AgentTeamMessage> GetMessages(string callerId, string conversationId, string roleId);

    IReadOnlyList<AgentDelegatedTask> GetTasks(string callerId, string conversationId, string roleId);

    IReadOnlyList<AgentTeamAlert> GetAlerts(string callerId, string conversationId);
}
