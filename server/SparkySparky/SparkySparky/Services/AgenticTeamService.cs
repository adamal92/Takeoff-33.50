using SparkySparky.DTOs;
using SozinComet.Models;
using SozinComet.Services;

namespace SparkySparky.Services;

public sealed class AgenticTeamService : IAgenticTeamService
{
    private readonly IAgenticTeamRuntime runtime;

    public AgenticTeamService(IAgenticTeamRuntime runtime)
    {
        this.runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
    }

    public async Task<AgenticTeamResponse> RunAsync(
        string callerId,
        RunAgenticTeamRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(callerId);
        ArgumentNullException.ThrowIfNull(request);

        var result = await runtime.RunAsync(
            new AgentTeamRequest(
                request.RequestId,
                callerId,
                request.ConversationId,
                request.Objective),
            cancellationToken);

        return new AgenticTeamResponse(
            result.RequestId,
            result.ConversationId,
            result.Status.ToString().ToLowerInvariant(),
            result.FinalResponse,
            result.Contributions
                .Select(contribution => new AgenticTeamContribution(
                    contribution.RoleId,
                    contribution.Response))
                .ToArray());
    }
}
