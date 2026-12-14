using SozinComet.Models;

namespace SozinComet.Services;

public sealed class AgenticTeamRuntime : IAgenticTeamRuntime
{
    private readonly ILocalAgentExecutor executor;
    private readonly IAgenticTeamPromptBuilder promptBuilder;
    private readonly IAgenticTeamPolicy policy;
    private readonly IAgenticTeamToolHarness toolHarness;
    private readonly AgentTeamOptions options;

    public AgenticTeamRuntime(
        ILocalAgentExecutor executor,
        IAgenticTeamPromptBuilder promptBuilder,
        IAgenticTeamPolicy policy,
        IAgenticTeamToolHarness toolHarness,
        AgentTeamOptions options)
    {
        this.executor = executor ?? throw new ArgumentNullException(nameof(executor));
        this.promptBuilder = promptBuilder ?? throw new ArgumentNullException(nameof(promptBuilder));
        this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
        this.toolHarness = toolHarness ?? throw new ArgumentNullException(nameof(toolHarness));
        ArgumentNullException.ThrowIfNull(options);
        this.policy.ValidateOptions(options);
        this.options = options with { Roles = Array.AsReadOnly(options.Roles.ToArray()) };
    }

    public async Task<AgentTeamResult> RunAsync(
        AgentTeamRequest request,
        CancellationToken cancellationToken = default)
    {
        policy.ValidateRequest(request);

        var contributions = new List<AgentContribution>(options.Roles.Count);
        foreach (var role in options.Roles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var prompt = promptBuilder.BuildRolePrompt(request, role, contributions);
            var turnRequest = new AgentTurnRequest(
                request.RequestId,
                request.CallerId,
                request.ConversationId,
                role.Id,
                role.Instructions,
                prompt,
                options.MaxRoleOutputLength,
                toolHarness.GetAvailableTools(
                    new AgentToolContext(
                        request.RequestId,
                        request.CallerId,
                        request.ConversationId,
                        role.Id),
                    role.Rank));

            var response = await executor.CompleteAsync(turnRequest, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var text = response?.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidOperationException(
                    $"Agent role '{role.Id}' returned an empty response.");
            }

            if (text.Length > options.MaxRoleOutputLength)
            {
                throw new InvalidOperationException(
                    $"Agent role '{role.Id}' exceeded the configured output limit.");
            }

            contributions.Add(new AgentContribution(role.Id, text));
        }

        var finalResponse = contributions[^1].Response;
        return new AgentTeamResult(
            request.RequestId,
            request.ConversationId,
            AgentTeamStatus.Completed,
            finalResponse,
            contributions.AsReadOnly());
    }
}
