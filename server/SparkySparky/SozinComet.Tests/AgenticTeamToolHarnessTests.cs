using SozinComet.Models;
using SozinComet.Services;

namespace SozinComet.Tests;

public sealed class AgenticTeamToolHarnessTests
{
    [Fact]
    public void GetAvailableTools_ExposesDefaultCollaborationToolsAccordingToRoleRank()
    {
        var store = new InMemoryAgentTeamCollaborationStore(AgentTeamOptions.CreateDefault());
        var harness = new AgenticTeamToolHarness(
            AgentToolHarnessOptions.CreateDefault(),
            [
                new AgentTeamMessageToolHandler(store),
                new AgentTeamDelegationToolHandler(store),
                new AgentTeamAlertToolHandler(store),
                new AgentTeamInboxToolHandler(store)
            ],
            new DenyAgentToolApprovalVerifier());

        var plannerTools = harness.GetAvailableTools(
            new AgentToolContext("request-1", "caller-1", "conversation-1", "planner"),
            2);
        var reviewerTools = harness.GetAvailableTools(
            new AgentToolContext("request-1", "caller-1", "conversation-1", "reviewer"),
            1);

        Assert.Contains(plannerTools, tool => tool.Id == "team.delegate");
        Assert.DoesNotContain(reviewerTools, tool => tool.Id == "team.delegate");
        Assert.Contains(reviewerTools, tool => tool.Id == "team.inbox");
    }

    [Fact]
    public async Task ExecuteAsync_ExecutesOnlyToolsGrantedToTheConfiguredRole()
    {
        var handler = new StubToolHandler(new AgentToolDefinition("web.search", "Search public sources."));
        var harness = CreateHarness(
            [new AgentToolRoleAccess("researcher", 1, ["web.search"])],
            [handler]);

        var result = await harness.ExecuteAsync(CreateRequest("researcher", "web.search"));

        Assert.Equal("tool output", result.Output);
        Assert.Equal("researcher", handler.Context?.RoleId);
        Assert.Equal(
            ["web.search"],
            harness.GetAvailableTools(
                new AgentToolContext("request-1", "caller-1", "conversation-1", "researcher"),
                1).Select(tool => tool.Id));
        Assert.Empty(harness.GetAvailableTools(
            new AgentToolContext("request-1", "caller-1", "conversation-1", "planner"),
            0));
    }

    [Fact]
    public async Task ExecuteAsync_RejectsUnGrantedToolBeforeCallingHandler()
    {
        var handler = new StubToolHandler(new AgentToolDefinition("command.run", "Run a sandbox command."));
        var harness = CreateHarness(
            [new AgentToolRoleAccess("researcher", 1, [])],
            [handler]);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            harness.ExecuteAsync(CreateRequest("researcher", "command.run")));

        Assert.Null(handler.Context);
    }

    [Fact]
    public async Task ExecuteAsync_RequiresMinimumRoleRank()
    {
        var handler = new StubToolHandler(
            new AgentToolDefinition("team.delegate", "Delegate work.", MinimumRank: 2));
        var harness = CreateHarness(
            [new AgentToolRoleAccess("member", 1, ["team.delegate"])],
            [handler]);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            harness.ExecuteAsync(CreateRequest("member", "team.delegate")));

        Assert.Null(handler.Context);
    }

    [Theory]
    [InlineData(AgentToolRisk.ExternalSideEffect)]
    [InlineData(AgentToolRisk.CommandExecution)]
    public async Task ExecuteAsync_RequiresVerifiedApprovalForRiskyTools(AgentToolRisk risk)
    {
        var handler = new StubToolHandler(new AgentToolDefinition("external.action", "Execute action.", risk));
        var harness = CreateHarness(
            [new AgentToolRoleAccess("operator", 3, ["external.action"])],
            [handler]);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            harness.ExecuteAsync(CreateRequest("operator", "external.action", "approval-1")));

        Assert.Null(handler.Context);
    }

    [Fact]
    public async Task ExecuteAsync_ExecutesRiskyToolOnlyAfterApprovalVerifierConfirmsIt()
    {
        var handler = new StubToolHandler(
            new AgentToolDefinition("command.run", "Run a sandbox command.", AgentToolRisk.CommandExecution));
        var harness = new AgenticTeamToolHarness(
            new AgentToolHarnessOptions(
                [new AgentToolRoleAccess("operator", 3, ["command.run"])]),
            [handler],
            new ApprovingVerifier());

        var result = await harness.ExecuteAsync(
            CreateRequest("operator", "command.run", "approval-1"));

        Assert.Equal("tool output", result.Output);
        Assert.Equal("operator", handler.Context?.RoleId);
    }

    [Fact]
    public async Task ExecuteAsync_RejectsInvalidJsonBeforeCallingHandler()
    {
        var handler = new StubToolHandler(new AgentToolDefinition("web.search", "Search public sources."));
        var harness = CreateHarness(
            [new AgentToolRoleAccess("researcher", 1, ["web.search"])],
            [handler]);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            harness.ExecuteAsync(CreateRequest("researcher", "web.search", argumentsJson: "{")));

        Assert.Null(handler.Context);
    }

    private static AgenticTeamToolHarness CreateHarness(
        IReadOnlyList<AgentToolRoleAccess> access,
        IReadOnlyList<IAgentToolHandler> handlers)
        => new(
            new AgentToolHarnessOptions(access),
            handlers,
            new DenyAgentToolApprovalVerifier());

    private static AgentToolRequest CreateRequest(
        string roleId,
        string toolId,
        string? approvalId = null,
        string argumentsJson = """{"query":"safe sample"}""")
        => new("request-1", "caller-1", "conversation-1", roleId, toolId, argumentsJson, approvalId);

    private sealed class StubToolHandler(AgentToolDefinition definition) : IAgentToolHandler
    {
        public AgentToolDefinition Definition { get; } = definition;

        public AgentToolContext? Context { get; private set; }

        public Task<AgentToolResult> ExecuteAsync(
            AgentToolContext context,
            string argumentsJson,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Context = context;
            return Task.FromResult(new AgentToolResult("tool output"));
        }
    }

    private sealed class ApprovingVerifier : IAgentToolApprovalVerifier
    {
        public Task<bool> IsApprovedAsync(
            AgentToolRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(request.ApprovalId == "approval-1");
        }
    }
}
