using System.Text.Json;
using SozinComet.Models;
using SozinComet.Services;

namespace SozinComet.Tests;

public sealed class AgenticTeamOllamaIntegrationTests
{
    [OllamaIntegrationFact]
    public async Task OllamaIntegration_RunsSyntheticTeamTaskOnLoopback()
    {
        var endpoint = GetEndpoint();
        Assert.True(
            endpoint.IsLoopback
                && (endpoint.Scheme == Uri.UriSchemeHttp || endpoint.Scheme == Uri.UriSchemeHttps)
                && string.IsNullOrEmpty(endpoint.UserInfo),
            "Ollama integration requires an HTTP(S) loopback endpoint without user information.");

        using var httpClient = new HttpClient { BaseAddress = endpoint };
        HttpResponseMessage response;
        try
        {
            response = await httpClient.GetAsync("/api/tags");
        }
        catch (HttpRequestException exception)
        {
            throw new InvalidOperationException(
                $"Could not reach local Ollama at {endpoint}. Ensure Ollama is running before opting in.",
                exception);
        }

        using var ollamaResponse = response;
        Assert.True(
            ollamaResponse.IsSuccessStatusCode,
            $"Ollama returned {(int)ollamaResponse.StatusCode} at {endpoint}.");

        using var document = JsonDocument.Parse(await ollamaResponse.Content.ReadAsStringAsync());
        var model = GetModel();
        Assert.True(
            ModelIsAvailable(document.RootElement.GetProperty("models"), model),
            $"Ollama model '{model}' is not installed. Install it before running this opt-in test.");

        var options = AgentTeamOptions.CreateDefault();
        using var executor = new OllamaAgentExecutor(endpoint, model);
        var runtime = new AgenticTeamRuntime(
            executor,
            new AgenticTeamPromptBuilder(),
            new AgenticTeamPolicy(options),
            new AgenticTeamToolHarness(
                AgentToolHarnessOptions.Disabled,
                [],
                new DenyAgentToolApprovalVerifier()),
            options);
        var request = new AgentTeamRequest(
            $"integration-{Guid.NewGuid():N}",
            $"local-test-{Guid.NewGuid():N}",
            $"conversation-{Guid.NewGuid():N}",
            "Summarize this synthetic sentence: three imaginary blue circles are on a blank page.");

        var result = await runtime.RunAsync(request);

        Assert.Equal(AgentTeamStatus.Completed, result.Status);
        Assert.Equal(request.RequestId, result.RequestId);
        Assert.Equal(request.ConversationId, result.ConversationId);
        Assert.False(string.IsNullOrWhiteSpace(result.FinalResponse));
        Assert.Equal(
            options.Roles.Select(role => role.Id),
            result.Contributions.Select(contribution => contribution.RoleId));
    }

    private static Uri GetEndpoint()
    {
        var value = Environment.GetEnvironmentVariable("OLLAMA_ENDPOINT")
            ?? Environment.GetEnvironmentVariable("LLM_ENDPOINT")
            ?? "http://localhost:11434";

        return Uri.TryCreate(value, UriKind.Absolute, out var endpoint)
            ? endpoint
            : throw new InvalidOperationException("OLLAMA_ENDPOINT must be a valid absolute URI.");
    }

    private static string GetModel()
        => Environment.GetEnvironmentVariable("OLLAMA_MODEL")
            ?? Environment.GetEnvironmentVariable("DEPLOYMENT_NAME")
            ?? "qwen2.5:1.5b";

    private static bool ModelIsAvailable(JsonElement models, string model)
    {
        foreach (var availableModel in models.EnumerateArray())
        {
            if (availableModel.TryGetProperty("name", out var name)
                && name.GetString() is string availableName
                && (availableName == model
                    || availableName.StartsWith(model + ":", StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class OllamaIntegrationFactAttribute : FactAttribute
{
    public OllamaIntegrationFactAttribute()
    {
        if (!bool.TryParse(Environment.GetEnvironmentVariable("OLLAMA_RUN_INTEGRATION_TESTS"), out var enabled)
            || !enabled)
        {
            Skip = "Set OLLAMA_RUN_INTEGRATION_TESTS=true to run against an already-installed local Ollama model.";
        }
    }
}
