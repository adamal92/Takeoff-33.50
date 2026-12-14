using SozinComet.Models;

namespace SozinComet.Services;

public interface IAgenticTeamToolHarness
{
    IReadOnlyList<AgentToolFunction> GetAvailableTools(AgentToolContext context, int rank);

    Task<AgentToolResult> ExecuteAsync(
        AgentToolRequest request,
        CancellationToken cancellationToken = default);
}

public interface IAgentToolHandler
{
    AgentToolDefinition Definition { get; }

    Task<AgentToolResult> ExecuteAsync(
        AgentToolContext context,
        string argumentsJson,
        CancellationToken cancellationToken = default);
}

public interface IAgentToolApprovalVerifier
{
    Task<bool> IsApprovedAsync(
        AgentToolRequest request,
        CancellationToken cancellationToken = default);
}
