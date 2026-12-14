namespace SozinComet.Models;

public sealed record AgentTeamRequest(
    string RequestId,
    string CallerId,
    string ConversationId,
    string Objective);

public enum AgentTeamStatus
{
    Completed
}

public sealed record AgentContribution(string RoleId, string Response);

public sealed record AgentTeamResult(
    string RequestId,
    string ConversationId,
    AgentTeamStatus Status,
    string FinalResponse,
    IReadOnlyList<AgentContribution> Contributions);

public sealed record AgentRole(string Id, string Instructions, int Rank = 0);

public sealed record AgentTeamOptions(
    IReadOnlyList<AgentRole> Roles,
    int MaxRoleCount = 5,
    int MaxObjectiveLength = 4000,
    int MaxRoleOutputLength = 4000,
    int MaxRoleInstructionLength = 2000)
{
    public static AgentTeamOptions CreateDefault()
        => new(
        [
            new AgentRole(
                "planner",
                "Identify the main aspects of the supplied text task and make a concise plan.",
                Rank: 2),
            new AgentRole(
                "reviewer",
                "Review the previous analysis for clarity and consistency using only the supplied text.",
                Rank: 1),
            new AgentRole(
                "synthesizer",
                "Provide a concise final response based only on the supplied task and prior team contributions.",
                Rank: 2)
        ]);
}

public sealed record AgentTurnRequest(
    string RequestId,
    string CallerId,
    string ConversationId,
    string RoleId,
    string Instructions,
    string Prompt,
    int MaxResponseLength,
    IReadOnlyList<AgentToolFunction>? Tools = null);

public sealed record AgentTurnResponse(string Text);

public sealed record AgentToolFunction(
    string Id,
    string Description,
    Func<string, CancellationToken, Task<string>> InvokeAsync);
