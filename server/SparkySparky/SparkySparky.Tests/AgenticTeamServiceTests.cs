using SparkySparky.DTOs;
using SparkySparky.Services;
using SozinComet.Models;
using SozinComet.Services;

namespace SparkySparky.Tests;

public sealed class AgenticTeamServiceTests
{
    [Fact]
    public async Task RunAsync_MapsRequestResultAndCancellationToken()
    {
        var runtime = new StubAgenticTeamRuntime();
        var service = new AgenticTeamService(runtime);
        using var cancellationTokenSource = new CancellationTokenSource();
        var request = new RunAgenticTeamRequest(
            "request-1",
            "conversation-1",
            "Summarize synthetic sample text");

        var response = await service.RunAsync(
            "caller-1",
            request,
            cancellationTokenSource.Token);

        Assert.Equal(request.RequestId, runtime.Request!.RequestId);
        Assert.Equal("caller-1", runtime.Request.CallerId);
        Assert.Equal(request.ConversationId, runtime.Request.ConversationId);
        Assert.Equal(cancellationTokenSource.Token, runtime.CancellationToken);
        Assert.Equal(request.RequestId, response.RequestId);
        Assert.Equal(request.ConversationId, response.ConversationId);
        Assert.Equal("completed", response.Status);
        Assert.Equal("final response", response.FinalResponse);
        Assert.Equal("synthesizer", Assert.Single(response.Contributions).RoleId);
    }

    [Fact]
    public async Task RunAsync_PropagatesRuntimeFailure()
    {
        var service = new AgenticTeamService(new StubAgenticTeamRuntime(
            new InvalidOperationException("Local model unavailable.")));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RunAsync(
                "caller-1",
                new RunAgenticTeamRequest("request-1", "conversation-1", "Summarize text")));

        Assert.Equal("Local model unavailable.", exception.Message);
    }

    [Fact]
    public async Task RunAsync_RejectsMissingTrustedCallerBeforeRuntime()
    {
        var runtime = new StubAgenticTeamRuntime();
        var service = new AgenticTeamService(runtime);

        await Assert.ThrowsAsync<ArgumentException>(() => service.RunAsync(
            " ",
            new RunAgenticTeamRequest("request-1", "conversation-1", "Summarize text")));

        Assert.Null(runtime.Request);
    }

    private sealed class StubAgenticTeamRuntime : IAgenticTeamRuntime
    {
        private readonly Exception? exception;

        public StubAgenticTeamRuntime(Exception? exception = null)
        {
            this.exception = exception;
        }

        public AgentTeamRequest? Request { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<AgentTeamResult> RunAsync(
            AgentTeamRequest request,
            CancellationToken cancellationToken = default)
        {
            Request = request;
            CancellationToken = cancellationToken;
            if (exception is not null)
            {
                throw exception;
            }

            return Task.FromResult(new AgentTeamResult(
                request.RequestId,
                request.ConversationId,
                AgentTeamStatus.Completed,
                "final response",
                [new AgentContribution("synthesizer", "final response")]));
        }
    }
}
