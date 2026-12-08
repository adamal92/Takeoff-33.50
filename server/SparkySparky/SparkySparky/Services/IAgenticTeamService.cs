using SparkySparky.DTOs;

namespace SparkySparky.Services;

public interface IAgenticTeamService
{
    Task<AgenticTeamResponse> RunAsync(
        string callerId,
        RunAgenticTeamRequest request,
        CancellationToken cancellationToken = default);
}
