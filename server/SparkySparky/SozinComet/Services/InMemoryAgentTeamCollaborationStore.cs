using System.Collections.Concurrent;
using SozinComet.Models;

namespace SozinComet.Services;

public sealed class InMemoryAgentTeamCollaborationStore : IAgentTeamCollaborationStore
{
    private const int MaximumEntriesPerConversation = 200;
    private const int MaximumConversationCount = 1000;
    private readonly ConcurrentDictionary<ConversationKey, ConversationState> conversations = new();
    private readonly object conversationsGate = new();
    private readonly HashSet<string> configuredRoleIds;

    public InMemoryAgentTeamCollaborationStore(AgentTeamOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Roles is null)
        {
            throw new ArgumentException("Configured team roles are required.", nameof(options));
        }

        configuredRoleIds = options.Roles
            .Select(role => role.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public AgentTeamMessage SendMessage(
        AgentToolContext context,
        string recipientRoleId,
        string message)
    {
        ValidateContext(context);
        ValidateRole(recipientRoleId, nameof(recipientRoleId));
        ValidateText(message, nameof(message), 4000);
        var item = new AgentTeamMessage(
            Guid.NewGuid().ToString("N"),
            context.RoleId,
            recipientRoleId,
            message,
            DateTimeOffset.UtcNow);
        Add(context, state => AddBounded(state.Messages, item));
        return item;
    }

    public AgentDelegatedTask DelegateTask(
        AgentToolContext context,
        string recipientRoleId,
        string description)
    {
        ValidateContext(context);
        ValidateRole(recipientRoleId, nameof(recipientRoleId));
        ValidateText(description, nameof(description), 4000);
        var item = new AgentDelegatedTask(
            Guid.NewGuid().ToString("N"),
            context.RoleId,
            recipientRoleId,
            description,
            DateTimeOffset.UtcNow);
        Add(context, state => AddBounded(state.Tasks, item));
        return item;
    }

    public AgentTeamAlert RaiseAlert(
        AgentToolContext context,
        AgentAlertSeverity severity,
        string message)
    {
        ValidateContext(context);
        ValidateText(message, nameof(message), 4000);
        if (!Enum.IsDefined(severity))
        {
            throw new ArgumentOutOfRangeException(nameof(severity));
        }

        var item = new AgentTeamAlert(
            Guid.NewGuid().ToString("N"),
            context.RoleId,
            severity,
            message,
            DateTimeOffset.UtcNow);
        Add(context, state => AddBounded(state.Alerts, item));
        return item;
    }

    public IReadOnlyList<AgentTeamMessage> GetMessages(
        string callerId,
        string conversationId,
        string roleId)
    {
        ValidateScope(callerId, conversationId);
        ValidateRole(roleId, nameof(roleId));
        var state = GetState(callerId, conversationId);
        lock (state.Gate)
        {
            return state.Messages
                .Where(message => string.Equals(message.ToRoleId, roleId, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(message.FromRoleId, roleId, StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }
    }

    public IReadOnlyList<AgentDelegatedTask> GetTasks(
        string callerId,
        string conversationId,
        string roleId)
    {
        ValidateScope(callerId, conversationId);
        ValidateRole(roleId, nameof(roleId));
        var state = GetState(callerId, conversationId);
        lock (state.Gate)
        {
            return state.Tasks
                .Where(task => string.Equals(task.ToRoleId, roleId, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(task.FromRoleId, roleId, StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }
    }

    public IReadOnlyList<AgentTeamAlert> GetAlerts(string callerId, string conversationId)
    {
        ValidateScope(callerId, conversationId);
        var state = GetState(callerId, conversationId);
        lock (state.Gate)
        {
            return state.Alerts.ToArray();
        }
    }

    private void Add(AgentToolContext context, Action<ConversationState> action)
    {
        var state = GetState(context.CallerId, context.ConversationId);
        lock (state.Gate)
        {
            action(state);
        }
    }

    private ConversationState GetState(string callerId, string conversationId)
    {
        var key = new ConversationKey(callerId, conversationId);
        if (conversations.TryGetValue(key, out var existing))
        {
            return existing;
        }

        lock (conversationsGate)
        {
            if (conversations.TryGetValue(key, out existing))
            {
                return existing;
            }

            if (conversations.Count >= MaximumConversationCount)
            {
                throw new InvalidOperationException(
                    $"The collaboration store cannot retain more than {MaximumConversationCount} conversations.");
            }

            var state = new ConversationState();
            conversations.TryAdd(key, state);
            return state;
        }
    }

    private static void AddBounded<T>(List<T> items, T item)
    {
        if (items.Count == MaximumEntriesPerConversation)
        {
            items.RemoveAt(0);
        }

        items.Add(item);
    }

    private void ValidateContext(AgentToolContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ValidateScope(context.CallerId, context.ConversationId);
        ValidateRole(context.RoleId, nameof(context.RoleId));
    }

    private void ValidateRole(string roleId, string parameterName)
    {
        ValidateText(roleId, parameterName, 100);
        if (!configuredRoleIds.Contains(roleId))
        {
            throw new ArgumentException(
                $"Role '{roleId}' is not part of the configured team.",
                parameterName);
        }
    }

    private static void ValidateScope(string callerId, string conversationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(callerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(conversationId);
    }

    private static void ValidateText(string value, string parameterName, int maximumLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        if (value.Length > maximumLength)
        {
            throw new ArgumentException(
                $"The value cannot exceed {maximumLength} characters.",
                parameterName);
        }
    }

    private readonly record struct ConversationKey(string CallerId, string ConversationId);

    private sealed class ConversationState
    {
        public object Gate { get; } = new();

        public List<AgentTeamMessage> Messages { get; } = [];

        public List<AgentDelegatedTask> Tasks { get; } = [];

        public List<AgentTeamAlert> Alerts { get; } = [];
    }
}
