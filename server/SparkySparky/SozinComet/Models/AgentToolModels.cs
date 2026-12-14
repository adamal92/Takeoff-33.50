namespace SozinComet.Models;

public enum AgentToolRisk
{
    ReadOnly,
    InternalWrite,
    ExternalSideEffect,
    CommandExecution
}

public sealed record AgentToolDefinition(
    string Id,
    string Description,
    AgentToolRisk Risk = AgentToolRisk.ReadOnly,
    bool RequiresHumanApproval = false,
    int MinimumRank = 0);

public sealed record AgentToolRoleAccess(
    string RoleId,
    int Rank,
    IReadOnlyList<string> AllowedToolIds);

public sealed record AgentToolHarnessOptions(
    IReadOnlyList<AgentToolRoleAccess> RoleAccess,
    int MaxArgumentsLength = 16_000,
    int MaxResultLength = 32_000)
{
    public static AgentToolHarnessOptions Disabled { get; } = new([]);

    public static AgentToolHarnessOptions CreateDefault()
        => new(
        [
            new AgentToolRoleAccess(
                "planner",
                2,
                ["team.message", "team.delegate", "team.alert", "team.inbox"]),
            new AgentToolRoleAccess(
                "reviewer",
                1,
                ["team.message", "team.alert", "team.inbox"]),
            new AgentToolRoleAccess(
                "synthesizer",
                2,
                ["team.message", "team.delegate", "team.alert", "team.inbox"])
        ]);
}

public sealed record AgentToolRequest(
    string RequestId,
    string CallerId,
    string ConversationId,
    string RoleId,
    string ToolId,
    string ArgumentsJson,
    string? ApprovalId = null);

public sealed record AgentToolContext(
    string RequestId,
    string CallerId,
    string ConversationId,
    string RoleId);

public sealed record AgentToolResult(string Output);
