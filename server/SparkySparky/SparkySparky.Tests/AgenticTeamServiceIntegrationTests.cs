using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SparkySparky.DTOs;
using SparkySparky.Services;
using SozinComet.Models;
using SozinComet.Services;

namespace SparkySparky.Tests;

public sealed class AgenticTeamServiceIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> factory;

    public AgenticTeamServiceIntegrationTests(WebApplicationFactory<Program> factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task HostResolvesApplicationServiceAndDelegatesToRegisteredRuntime()
    {
        var runtime = new StubAgenticTeamRuntime();
        using var testFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAgenticTeamRuntime>();
                services.AddSingleton<IAgenticTeamRuntime>(runtime);
            }));
        using var scope = testFactory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAgenticTeamService>();

        var response = await service.RunAsync(
            "trusted-caller",
            new RunAgenticTeamRequest(
                "request-1",
                "conversation-1",
                "Summarize synthetic sample text"));

        Assert.Equal("trusted-caller", runtime.Request!.CallerId);
        Assert.Equal("request-1", response.RequestId);
        Assert.Equal("test response", response.FinalResponse);
    }

    private sealed class StubAgenticTeamRuntime : IAgenticTeamRuntime
    {
        public AgentTeamRequest? Request { get; private set; }

        public Task<AgentTeamResult> RunAsync(
            AgentTeamRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Request = request;
            return Task.FromResult(new AgentTeamResult(
                request.RequestId,
                request.ConversationId,
                AgentTeamStatus.Completed,
                "test response",
                [new AgentContribution("synthesizer", "test response")]));
        }
    }
}
