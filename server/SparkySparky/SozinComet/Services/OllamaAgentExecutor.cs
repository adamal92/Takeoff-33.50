using System.Collections.Concurrent;
using Microsoft.Extensions.AI;
using OllamaSharp;
using SozinComet.Models;

namespace SozinComet.Services;

public sealed class OllamaAgentExecutor : ILocalAgentExecutor, IDisposable
{
    private const int DefaultMaximumConversationTurns = 20;
    private const int MaximumToolIterationsPerTurn = 4;

    private readonly IChatClient chatClient;
    private readonly IChatClient toolCallingChatClient;
    private readonly IDisposable disposableClient;
    private readonly int maximumConversationTurns;
    private readonly ConcurrentDictionary<ConversationKey, ConversationHistory> conversations = new();

    public OllamaAgentExecutor()
        : this(GetConfiguredEndpoint(), GetConfiguredModel())
    {
    }

    public OllamaAgentExecutor(
        Uri endpoint,
        string model,
        int maximumConversationTurns = DefaultMaximumConversationTurns)
    {
        ValidateEndpoint(endpoint);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        if (maximumConversationTurns <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumConversationTurns),
                "The conversation history limit must be greater than zero.");
        }

        var client = new OllamaApiClient(endpoint, model);
        chatClient = client;
        toolCallingChatClient = chatClient
            .AsBuilder()
            .UseFunctionInvocation(configure: functionInvoker =>
            {
                functionInvoker.MaximumIterationsPerRequest = MaximumToolIterationsPerTurn;
                functionInvoker.MaximumConsecutiveErrorsPerRequest = 0;
                functionInvoker.AllowConcurrentInvocation = false;
            })
            .Build();
        disposableClient = toolCallingChatClient as IDisposable ?? client;
        this.maximumConversationTurns = maximumConversationTurns;
    }

    public async Task<AgentTurnResponse> CompleteAsync(
        AgentTurnRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.RequestId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.CallerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ConversationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.RoleId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Instructions);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Prompt);
        if (request.MaxResponseLength <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                "The maximum response length must be greater than zero.");
        }
        cancellationToken.ThrowIfCancellationRequested();

        var key = new ConversationKey(request.CallerId, request.ConversationId, request.RoleId);
        var history = conversations.GetOrAdd(key, _ => new ConversationHistory(request.Instructions));

        await history.Gate.WaitAsync(cancellationToken);
        try
        {
            if (!string.Equals(history.Instructions, request.Instructions, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Role instructions cannot change within an existing conversation.");
            }

            var userMessage = new ChatMessage(ChatRole.User, request.Prompt);
            var messages = new ChatMessage[history.Messages.Count + 1];
            history.Messages.CopyTo(messages, 0);
            messages[^1] = userMessage;

            var tools = request.Tools?
                .Select(tool => Microsoft.Extensions.AI.AIFunctionFactory.Create(
                    (string argumentsJson, CancellationToken token) =>
                        tool.InvokeAsync(argumentsJson, token),
                    tool.Id,
                    tool.Description))
                .Cast<AITool>()
                .ToArray();

            var response = await toolCallingChatClient.GetResponseAsync(
                messages,
                tools is { Length: > 0 } ? new ChatOptions { Tools = tools } : null,
                cancellationToken: cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var text = response.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidOperationException(
                    $"The local model returned an empty response for role '{request.RoleId}'.");
            }

            if (text.Length > request.MaxResponseLength)
            {
                throw new InvalidOperationException(
                    $"The local model response for role '{request.RoleId}' exceeded the configured output limit.");
            }

            history.Messages.Add(userMessage);
            history.Messages.Add(new ChatMessage(ChatRole.Assistant, text));
            TrimHistory(history.Messages);

            return new AgentTurnResponse(text);
        }
        finally
        {
            history.Gate.Release();
        }
    }

    public void Dispose()
    {
        disposableClient.Dispose();
    }

    private static void ValidateEndpoint(Uri endpoint)
    {
        if (endpoint is null
            || !endpoint.IsAbsoluteUri
            || !endpoint.IsLoopback
            || (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(endpoint.UserInfo))
        {
            throw new ArgumentException(
                "The Ollama endpoint must be an absolute HTTP(S) loopback URI without user information.",
                nameof(endpoint));
        }
    }

    private static Uri GetConfiguredEndpoint()
    {
        var endpointValue = Environment.GetEnvironmentVariable("OLLAMA_ENDPOINT")
            ?? Environment.GetEnvironmentVariable("LLM_ENDPOINT")
            ?? "http://localhost:11434";

        if (!Uri.TryCreate(endpointValue, UriKind.Absolute, out var endpoint))
        {
            throw new InvalidOperationException("OLLAMA_ENDPOINT must be a valid absolute loopback URI.");
        }

        ValidateEndpoint(endpoint);
        return endpoint;
    }

    private static string GetConfiguredModel()
    {
        var model = Environment.GetEnvironmentVariable("OLLAMA_MODEL")
            ?? Environment.GetEnvironmentVariable("DEPLOYMENT_NAME")
            ?? "qwen2.5:1.5b";

        if (string.IsNullOrWhiteSpace(model))
        {
            throw new InvalidOperationException("The Ollama model name cannot be empty.");
        }

        return model;
    }

    private void TrimHistory(List<ChatMessage> messages)
    {
        var maximumMessages = 1 + maximumConversationTurns * 2;
        if (messages.Count > maximumMessages)
        {
            messages.RemoveRange(1, messages.Count - maximumMessages);
        }
    }

    private readonly record struct ConversationKey(
        string CallerId,
        string ConversationId,
        string RoleId);

    private sealed class ConversationHistory
    {
        public ConversationHistory(string instructions)
        {
            Instructions = instructions;
            Messages = [new ChatMessage(ChatRole.System, instructions)];
        }

        public string Instructions { get; }

        public List<ChatMessage> Messages { get; }

        public SemaphoreSlim Gate { get; } = new(1, 1);
    }
}
