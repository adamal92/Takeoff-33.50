using SozinComet.Models;

namespace SozinComet.Services;

public interface IAgenticTeamRuntime
{
    Task<AgentTeamResult> RunAsync(
        AgentTeamRequest request,
        CancellationToken cancellationToken = default);
}

public interface ILocalAgentExecutor
{
    Task<AgentTurnResponse> CompleteAsync(
        AgentTurnRequest request,
        CancellationToken cancellationToken = default);
}

public interface IAgenticTeamPromptBuilder
{
    string BuildRolePrompt(
        AgentTeamRequest request,
        AgentRole role,
        IReadOnlyList<AgentContribution> priorContributions);
}

public interface IAgenticTeamPolicy
{
    void ValidateRequest(AgentTeamRequest request);

    void ValidateOptions(AgentTeamOptions options);
}
