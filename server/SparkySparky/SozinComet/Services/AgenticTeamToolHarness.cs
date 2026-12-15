using System.Text.Json;
using SozinComet.Models;

namespace SozinComet.Services;

public sealed class AgenticTeamToolHarness : IAgenticTeamToolHarness
{
    private readonly IReadOnlyDictionary<string, AgentToolRoleAccess> roleAccess;
    private readonly IReadOnlyDictionary<string, IAgentToolHandler> handlers;
    private readonly AgentToolHarnessOptions options;
    private readonly IAgentToolApprovalVerifier approvalVerifier;

    public AgenticTeamToolHarness(
        AgentToolHarnessOptions options,
        IEnumerable<IAgentToolHandler> handlers,
        IAgentToolApprovalVerifier approvalVerifier)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(handlers);
        this.approvalVerifier = approvalVerifier
            ?? throw new ArgumentNullException(nameof(approvalVerifier));
        ValidateOptions(options);
        this.options = options with
        {
            RoleAccess = Array.AsReadOnly(options.RoleAccess
                .Select(access => access with
                {
                    AllowedToolIds = Array.AsReadOnly(access.AllowedToolIds.ToArray())
                })
                .ToArray())
        };
        roleAccess = this.options.RoleAccess.ToDictionary(
            access => access.RoleId,
            StringComparer.OrdinalIgnoreCase);

        var registeredHandlers = handlers.ToArray();
        foreach (var handler in registeredHandlers)
        {
            ArgumentNullException.ThrowIfNull(handler);
            ValidateDefinition(handler.Definition);
        }

        this.handlers = registeredHandlers.ToDictionary(
            handler => handler.Definition.Id,
            StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<AgentToolFunction> GetAvailableTools(AgentToolContext context, int rank)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(context.RoleId);
        if (rank < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        if (!roleAccess.TryGetValue(context.RoleId, out var access) || access.Rank != rank)
        {
            return [];
        }

        return access.AllowedToolIds
            .Where(handlers.ContainsKey)
            .Select(toolId => handlers[toolId])
            .Where(handler => handler.Definition.MinimumRank <= rank
                && !RequiresApproval(handler.Definition))
            .Select(handler => new AgentToolFunction(
                handler.Definition.Id,
                handler.Definition.Description,
                async (argumentsJson, cancellationToken) =>
                {
                    var result = await ExecuteAsync(
                        new AgentToolRequest(
                            context.RequestId,
                            context.CallerId,
                            context.ConversationId,
                            context.RoleId,
                            handler.Definition.Id,
                            argumentsJson),
                        cancellationToken);
                    return result.Output;
                }))
            .ToArray();
    }

    public async Task<AgentToolResult> ExecuteAsync(
        AgentToolRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);
        cancellationToken.ThrowIfCancellationRequested();

        if (!roleAccess.TryGetValue(request.RoleId, out var access)
            || !access.AllowedToolIds.Contains(request.ToolId, StringComparer.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException(
                $"Role '{request.RoleId}' is not authorized to use tool '{request.ToolId}'.");
        }

        if (!handlers.TryGetValue(request.ToolId, out var handler))
        {
            throw new InvalidOperationException(
                $"Tool '{request.ToolId}' is authorized but no harness handler is registered.");
        }

        var definition = handler.Definition;
        if (access.Rank < definition.MinimumRank)
        {
            throw new UnauthorizedAccessException(
                $"Role '{request.RoleId}' does not meet the minimum rank for tool '{definition.Id}'.");
        }

        if (RequiresApproval(definition)
            && (string.IsNullOrWhiteSpace(request.ApprovalId)
                || !await approvalVerifier.IsApprovedAsync(request, cancellationToken)))
        {
            throw new UnauthorizedAccessException(
                $"Tool '{definition.Id}' requires verified human approval.");
        }

        var result = await handler.ExecuteAsync(
            new AgentToolContext(
                request.RequestId,
                request.CallerId,
                request.ConversationId,
                request.RoleId),
            request.ArgumentsJson,
            cancellationToken);

        if (result is null || string.IsNullOrWhiteSpace(result.Output))
        {
            throw new InvalidOperationException(
                $"Tool '{definition.Id}' returned an empty result.");
        }

        if (result.Output.Length > options.MaxResultLength)
        {
            throw new InvalidOperationException(
                $"Tool '{definition.Id}' exceeded the configured result limit.");
        }

        return result;
    }

    private void ValidateRequest(AgentToolRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.RequestId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.CallerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ConversationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.RoleId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ToolId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ArgumentsJson);

        if (request.RequestId.Length > 200
            || request.CallerId.Length > 200
            || request.ConversationId.Length > 200
            || request.RoleId.Length > 100
            || request.ToolId.Length > 100
            || request.ApprovalId is { Length: > 256 })
        {
            throw new ArgumentException(
                "Tool request identifiers exceed their configured limits.",
                nameof(request));
        }

        if (request.ArgumentsJson.Length > options.MaxArgumentsLength)
        {
            throw new ArgumentException(
                $"Tool arguments cannot exceed {options.MaxArgumentsLength} characters.",
                nameof(request));
        }

        try
        {
            using var _ = JsonDocument.Parse(request.ArgumentsJson);
        }
        catch (JsonException exception)
        {
            throw new ArgumentException(
                "Tool arguments must be valid JSON.",
                nameof(request),
                exception);
        }
    }

    private static bool RequiresApproval(AgentToolDefinition definition)
        => definition.RequiresHumanApproval
            || definition.Risk is AgentToolRisk.ExternalSideEffect
                or AgentToolRisk.CommandExecution;

    private static void ValidateOptions(AgentToolHarnessOptions options)
    {
        if (options.RoleAccess is null
            || options.MaxArgumentsLength <= 0
            || options.MaxResultLength <= 0)
        {
            throw new ArgumentException(
                "Tool access configuration and positive argument/result limits are required.",
                nameof(options));
        }

        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var access in options.RoleAccess)
        {
            if (access is null)
            {
                throw new ArgumentException(
                    "A role access entry cannot be null.",
                    nameof(options));
            }

            ArgumentException.ThrowIfNullOrWhiteSpace(access.RoleId);
            if (access.Rank < 0 || access.AllowedToolIds is null)
            {
                throw new ArgumentException(
                    "Role rank must be non-negative and tool grants must be configured.",
                    nameof(options));
            }

            if (!roles.Add(access.RoleId))
            {
                throw new ArgumentException(
                    $"Role access for '{access.RoleId}' is duplicated.",
                    nameof(options));
            }

            var toolIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var toolId in access.AllowedToolIds)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(toolId);
                if (!toolIds.Add(toolId))
                {
                    throw new ArgumentException(
                        $"Tool '{toolId}' is granted more than once to role '{access.RoleId}'.",
                        nameof(options));
                }
            }
        }
    }

    private static void ValidateDefinition(AgentToolDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentException.ThrowIfNullOrWhiteSpace(definition.Id);
        ArgumentException.ThrowIfNullOrWhiteSpace(definition.Description);

        if (definition.Id.Length > 100
            || definition.Description.Length > 1000
            || definition.MinimumRank < 0)
        {
            throw new ArgumentException(
                "Tool definition fields exceed their configured limits.",
                nameof(definition));
        }

        if (!Enum.IsDefined(definition.Risk))
        {
            throw new ArgumentException("Tool risk is not recognized.", nameof(definition));
        }
    }
}

public sealed class DenyAgentToolApprovalVerifier : IAgentToolApprovalVerifier
{
    public Task<bool> IsApprovedAsync(
        AgentToolRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(false);
    }
}
