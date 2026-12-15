using SozinComet.Models;
using SozinComet.Services;

namespace SozinComet.Tests;

public sealed class AgentTeamCollaborationToolTests
{
    [Fact]
    public async Task ExecuteAsync_SupportsScopedMessagingDelegationAndSeverityAlerts()
    {
        var store = new InMemoryAgentTeamCollaborationStore(new AgentTeamOptions(
        [
            new AgentRole("lead", "Lead the team.", Rank: 2),
            new AgentRole("reviewer", "Review text.")
        ]));
        var harness = new AgenticTeamToolHarness(
            new AgentToolHarnessOptions(
            [
                new AgentToolRoleAccess(
                    "lead",
                    2,
                    ["team.message", "team.delegate", "team.alert"]),
                new AgentToolRoleAccess("reviewer", 0, [])
            ]),
            [
                new AgentTeamMessageToolHandler(store),
                new AgentTeamDelegationToolHandler(store),
                new AgentTeamAlertToolHandler(store)
            ],
            new DenyAgentToolApprovalVerifier());
        var context = new AgentToolContext("request-1", "caller-1", "conversation-1", "lead");

        await harness.ExecuteAsync(CreateRequest(
            "team.message",
            """{"recipientRoleId":"reviewer","message":"Please review the draft."}"""));
        await harness.ExecuteAsync(CreateRequest(
            "team.delegate",
            """{"recipientRoleId":"reviewer","description":"Check the summary for consistency."}"""));
        await harness.ExecuteAsync(CreateRequest(
            "team.alert",
            """{"severity":"warning","message":"Review is taking longer than expected."}"""));

        Assert.Single(store.GetMessages("caller-1", "conversation-1", "reviewer"));
        Assert.Single(store.GetTasks("caller-1", "conversation-1", "reviewer"));
        Assert.Equal(
            AgentAlertSeverity.Warning,
            Assert.Single(store.GetAlerts("caller-1", "conversation-1")).Severity);
        Assert.Empty(store.GetMessages("caller-2", "conversation-1", "reviewer"));

        AgentToolRequest CreateRequest(string toolId, string argumentsJson)
            => new(
                "request-1",
                context.CallerId,
                context.ConversationId,
                context.RoleId,
                toolId,
                argumentsJson);
    }
}
