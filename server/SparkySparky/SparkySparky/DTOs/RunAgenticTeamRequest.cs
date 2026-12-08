namespace SparkySparky.DTOs;

public sealed record RunAgenticTeamRequest(
    string RequestId,
    string ConversationId,
    string Objective);

public sealed record AgenticTeamContribution(string RoleId, string Response);

public sealed record AgenticTeamResponse(
    string RequestId,
    string ConversationId,
    string Status,
    string FinalResponse,
    IReadOnlyList<AgenticTeamContribution> Contributions);
