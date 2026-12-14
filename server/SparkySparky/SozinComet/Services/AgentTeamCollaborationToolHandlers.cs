using System.Text.Json;
using SozinComet.Models;

namespace SozinComet.Services;

public sealed class AgentTeamMessageToolHandler : IAgentToolHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IAgentTeamCollaborationStore store;

    public AgentTeamMessageToolHandler(IAgentTeamCollaborationStore store)
    {
        this.store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public AgentToolDefinition Definition { get; } = new(
        "team.message",
        "Send an internal message to another configured team role.",
        AgentToolRisk.InternalWrite);

    public Task<AgentToolResult> ExecuteAsync(
        AgentToolContext context,
        string argumentsJson,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var arguments = Parse<MessageArguments>(argumentsJson);
        var message = store.SendMessage(context, arguments.RecipientRoleId, arguments.Message);
        return Task.FromResult(new AgentToolResult(JsonSerializer.Serialize(message)));
    }

    private static T Parse<T>(string json)
        => JsonSerializer.Deserialize<T>(json, JsonOptions)
            ?? throw new ArgumentException("Tool arguments cannot be null.", nameof(json));

    private sealed record MessageArguments(string RecipientRoleId, string Message);
}

public sealed class AgentTeamDelegationToolHandler : IAgentToolHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IAgentTeamCollaborationStore store;

    public AgentTeamDelegationToolHandler(IAgentTeamCollaborationStore store)
    {
        this.store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public AgentToolDefinition Definition { get; } = new(
        "team.delegate",
        "Create an internal task for another configured team role.",
        AgentToolRisk.InternalWrite,
        MinimumRank: 2);

    public Task<AgentToolResult> ExecuteAsync(
        AgentToolContext context,
        string argumentsJson,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var arguments = JsonSerializer.Deserialize<DelegationArguments>(argumentsJson, JsonOptions)
            ?? throw new ArgumentException("Tool arguments cannot be null.", nameof(argumentsJson));
        var task = store.DelegateTask(context, arguments.RecipientRoleId, arguments.Description);
        return Task.FromResult(new AgentToolResult(JsonSerializer.Serialize(task)));
    }

    private sealed record DelegationArguments(string RecipientRoleId, string Description);
}

public sealed class AgentTeamInboxToolHandler : IAgentToolHandler
{
    private readonly IAgentTeamCollaborationStore store;

    public AgentTeamInboxToolHandler(IAgentTeamCollaborationStore store)
    {
        this.store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public AgentToolDefinition Definition { get; } = new(
        "team.inbox",
        "Read recent internal messages, delegated tasks, and alerts for this role.",
        AgentToolRisk.ReadOnly);

    public Task<AgentToolResult> ExecuteAsync(
        AgentToolContext context,
        string argumentsJson,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var _ = JsonDocument.Parse(argumentsJson);
        var inbox = new
        {
            Messages = store.GetMessages(context.CallerId, context.ConversationId, context.RoleId)
                .TakeLast(25),
            Tasks = store.GetTasks(context.CallerId, context.ConversationId, context.RoleId)
                .TakeLast(25),
            Alerts = store.GetAlerts(context.CallerId, context.ConversationId)
                .TakeLast(25)
        };
        return Task.FromResult(new AgentToolResult(JsonSerializer.Serialize(inbox)));
    }
}

public sealed class AgentTeamAlertToolHandler : IAgentToolHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IAgentTeamCollaborationStore store;

    public AgentTeamAlertToolHandler(IAgentTeamCollaborationStore store)
    {
        this.store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public AgentToolDefinition Definition { get; } = new(
        "team.alert",
        "Raise an internal team alert with a severity level.",
        AgentToolRisk.InternalWrite);

    public Task<AgentToolResult> ExecuteAsync(
        AgentToolContext context,
        string argumentsJson,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var arguments = JsonSerializer.Deserialize<AlertArguments>(argumentsJson, JsonOptions)
            ?? throw new ArgumentException("Tool arguments cannot be null.", nameof(argumentsJson));
        if (!Enum.TryParse<AgentAlertSeverity>(arguments.Severity, true, out var severity))
        {
            throw new ArgumentException("Alert severity is not recognized.", nameof(argumentsJson));
        }

        var alert = store.RaiseAlert(context, severity, arguments.Message);
        return Task.FromResult(new AgentToolResult(JsonSerializer.Serialize(alert)));
    }

    private sealed record AlertArguments(string Severity, string Message);
}
