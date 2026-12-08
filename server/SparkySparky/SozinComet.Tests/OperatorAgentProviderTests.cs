using System.Net.Http.Json;
using System.Text.Json;
using SozinComet.Services;

namespace SozinComet.Tests;

public sealed class OperatorAgentProviderTests
{
    [Fact]
    public void Constructor_CreatesConfiguredAgent()
    {
        var provider = new OperatorAgentProvider(
            new Uri("http://localhost:11434"),
            "qwen2.5:1.5b");

        Assert.NotNull(provider.Agent);
        Assert.Same(provider.Agent, provider.GetAgent());
        Assert.Equal("OperatorAgent", provider.Agent.Name);
    }

    [Fact]
    public void Constructor_RejectsRelativeEndpoint()
    {
        Assert.Throws<ArgumentException>(() =>
            new OperatorAgentProvider(new Uri("/ollama", UriKind.Relative), "qwen2.5:1.5b"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsEmptyModel(string model)
    {
        Assert.Throws<ArgumentException>(() =>
            new OperatorAgentProvider(new Uri("http://localhost:11434"), model));
    }

    [Fact]
    public void SingleLineResponse_RejectsMissingPrompt()
    {
        var provider = CreateProvider();

        Assert.Throws<ArgumentException>(() =>
            provider.SingleLineResponse("", "user-1", "conversation-1"));
    }

    [Fact]
    public async Task RunCommandsAsync_RejectsMissingConversationId()
    {
        var provider = CreateProvider();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            provider.RunCommandsAsync("List commands", "user-1", " "));
    }

    [Fact]
    public async Task OllamaIntegration_ApiAndConfiguredModelAreAvailable()
    {
        if (!IntegrationRequested())
        {
            return;
        }

        var endpoint = GetEndpoint();
        using var http = new HttpClient { BaseAddress = endpoint };

        using var response = await http.GetAsync("/api/tags");
        Assert.True(response.IsSuccessStatusCode, $"Ollama returned {(int)response.StatusCode} at {endpoint}");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var models = document.RootElement.GetProperty("models");
        var modelName = GetModel();
        var modelAvailable = false;

        foreach (var model in models.EnumerateArray())
        {
            if (model.TryGetProperty("name", out var name)
                && name.GetString() is string availableName
                && (availableName == modelName || availableName.StartsWith(modelName + ":", StringComparison.Ordinal)))
            {
                modelAvailable = true;
                break;
            }
        }

        Assert.True(modelAvailable, $"Ollama model '{modelName}' is not installed. Run 'ollama pull {modelName}'.");
    }

    [Fact]
    public async Task OllamaIntegration_ProviderReturnsModelResponseAndPreservesConversation()
    {
        if (!IntegrationRequested())
        {
            return;
        }

        var provider = new OperatorAgentProvider(GetEndpoint(), GetModel());
        var userId = $"test-user-{Guid.NewGuid():N}";
        var conversationId = $"test-conversation-{Guid.NewGuid():N}";

        var commands = await provider.RunCommandsAsync(
            "Reply with exactly: OLLAMA_CONNECTION_OK",
            userId,
            conversationId);

        Assert.NotEmpty(commands);
        Assert.Contains(commands, line => !string.IsNullOrWhiteSpace(line));

        await provider.RunCommandsAsync(
            "Remember this exact token: SOZIN-TEST-TOKEN",
            userId,
            conversationId);
        var followUp = await provider.RunCommandsAsync(
            "What exact token did I ask you to remember? Reply with the token only.",
            userId,
            conversationId);

        Assert.Contains(followUp, line => line.Contains("SOZIN-TEST-TOKEN", StringComparison.OrdinalIgnoreCase));
    }

    private static OperatorAgentProvider CreateProvider()
        => new(new Uri("http://localhost:11434"), "qwen2.5:1.5b");

    private static bool IntegrationRequested()
        => bool.TryParse(Environment.GetEnvironmentVariable("OLLAMA_RUN_INTEGRATION_TESTS"), out var enabled)
            && enabled;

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
}
