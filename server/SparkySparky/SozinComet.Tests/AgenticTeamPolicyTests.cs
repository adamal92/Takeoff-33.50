using SozinComet.Models;
using SozinComet.Services;

namespace SozinComet.Tests;

public sealed class AgenticTeamPolicyTests
{
    [Theory]
    [InlineData("", "caller-1", "conversation-1", "Summarize this text")]
    [InlineData("request-1", " ", "conversation-1", "Summarize this text")]
    [InlineData("request-1", "caller-1", "\t", "Summarize this text")]
    [InlineData("request-1", "caller-1", "conversation-1", "  ")]
    public void ValidateRequest_RejectsMissingRequiredFields(
        string requestId,
        string callerId,
        string conversationId,
        string objective)
    {
        var options = CreateOptions();
        var policy = new AgenticTeamPolicy(options);

        Assert.Throws<ArgumentException>(() => policy.ValidateRequest(
            new AgentTeamRequest(requestId, callerId, conversationId, objective)));
    }

    [Fact]
    public void ValidateRequest_RejectsObjectiveOverConfiguredLimit()
    {
        var options = CreateOptions(8, new AgentRole("planner", "Plan the task."));
        var policy = new AgenticTeamPolicy(options);

        Assert.Throws<ArgumentException>(() => policy.ValidateRequest(
            new AgentTeamRequest("request-1", "caller-1", "conversation-1", "objective too long")));
    }

    [Fact]
    public void ValidateOptions_RejectsDuplicateRoleIds()
    {
        var policy = new AgenticTeamPolicy(CreateOptions(new AgentRole("existing", "Review text.")));
        var options = new AgentTeamOptions(
        [
            new AgentRole("planner", "Plan the task."),
            new AgentRole("planner", "Review the task.")
        ]);

        Assert.Throws<ArgumentException>(() => policy.ValidateOptions(options));
    }

    [Fact]
    public void ValidateOptions_RejectsTeamLargerThanConfiguredLimit()
    {
        var policy = new AgenticTeamPolicy(CreateOptions(new AgentRole("initial", "Review text.")));
        var options = new AgentTeamOptions(
        [
            new AgentRole("planner", "Plan."),
            new AgentRole("reviewer", "Review.")
        ],
        MaxRoleCount: 1);

        Assert.Throws<ArgumentException>(() => policy.ValidateOptions(options));
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://192.0.2.1:11434")]
    public void OllamaAgentExecutor_RejectsNonLoopbackEndpoint(string endpoint)
    {
        Assert.Throws<ArgumentException>(() =>
            new OllamaAgentExecutor(new Uri(endpoint), "local-model"));
    }

    private static AgentTeamOptions CreateOptions(params AgentRole[] roles)
        => new(
            roles.Length == 0 ? [new AgentRole("planner", "Plan the task.")] : roles,
            MaxRoleCount: 4,
            MaxObjectiveLength: 100,
            MaxRoleOutputLength: 100);

    private static AgentTeamOptions CreateOptions(int maxObjectiveLength, params AgentRole[] roles)
        => new(
            roles,
            MaxRoleCount: 4,
            MaxObjectiveLength: maxObjectiveLength,
            MaxRoleOutputLength: 100);
}
