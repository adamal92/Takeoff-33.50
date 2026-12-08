using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;
using System.Collections.Concurrent;

namespace SozinComet.Services
{
    public class OperatorAgentProvider : IOperatorAgentProvider
    {
        private readonly ConcurrentDictionary<string, ConversationHistory> conversations = new();

        public AIAgent Agent { protected set; get; } = null!;

        public OperatorAgentProvider()
            : this(GetConfiguredEndpoint(), GetConfiguredModel())
        {
        }

        public OperatorAgentProvider(Uri endpoint, string model)
        {
            if (endpoint is null || !endpoint.IsAbsoluteUri)
            {
                throw new ArgumentException("The Ollama endpoint must be a valid absolute URI.", nameof(endpoint));
            }

            if (string.IsNullOrWhiteSpace(model))
            {
                throw new ArgumentException("The Ollama model name cannot be empty.", nameof(model));
            }

            IChatClient chatClient = new OllamaApiClient(endpoint, model);
            Agent = chatClient.AsAIAgent(
                instructions: "You are a concise, helpful operator assistant. "
                    + "Answer directly and keep responses brief unless the user asks for detail.",
                name: "OperatorAgent");
        }

        public AIAgent GetAgent()
        {
            return Agent;
        }

        private static Uri GetConfiguredEndpoint()
        {
            var endpointValue = Environment.GetEnvironmentVariable("OLLAMA_ENDPOINT")
                ?? Environment.GetEnvironmentVariable("LLM_ENDPOINT")
                ?? "http://localhost:11434";

            if (!Uri.TryCreate(endpointValue, UriKind.Absolute, out var endpoint) || !endpoint.IsAbsoluteUri)
            {
                throw new InvalidOperationException("OLLAMA_ENDPOINT must be a valid absolute URI.");
            }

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

        public IEnumerable<string> MultiLineResponse(string prompt, string userId, string conversationId)
        {
            var response = Run(prompt, userId, conversationId);
            return SplitLines(response);
        }

        public async Task<IEnumerable<string>> RunCommandsAsync(string prompt, string userId, string conversationId)
        {
            var response = await RunAsync(prompt, userId, conversationId);
            return SplitLines(response);
        }

        public string SingleLineResponse(string prompt, string userId, string conversationId)
        {
            var response = Run(prompt, userId, conversationId);
            return response.Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        private string Run(string prompt, string userId, string conversationId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(prompt);
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            ArgumentException.ThrowIfNullOrWhiteSpace(conversationId);

            var history = GetConversation(userId, conversationId);
            history.Gate.Wait();
            try
            {
                var messages = history.GetMessages(prompt);
                var response = Agent.RunAsync(messages, null).GetAwaiter().GetResult();
                var text = response.Text?.Trim() ?? string.Empty;
                history.AddAssistantResponse(text);
                return text;
            }
            finally
            {
                history.Gate.Release();
            }
        }

        private async Task<string> RunAsync(string prompt, string userId, string conversationId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(prompt);
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            ArgumentException.ThrowIfNullOrWhiteSpace(conversationId);

            var history = GetConversation(userId, conversationId);
            await history.Gate.WaitAsync();
            try
            {
                var messages = history.GetMessages(prompt);
                var response = await Agent.RunAsync(messages, null);
                var text = response.Text?.Trim() ?? string.Empty;
                history.AddAssistantResponse(text);
                return text;
            }
            finally
            {
                history.Gate.Release();
            }
        }

        private ConversationHistory GetConversation(string userId, string conversationId)
        {
            var key = $"{userId}\u001f{conversationId}";
            return conversations.GetOrAdd(key, static _ => new ConversationHistory());
        }

        private sealed class ConversationHistory
        {
            private readonly List<ChatMessage> messages = [];

            public SemaphoreSlim Gate { get; } = new(1, 1);

            public IReadOnlyList<ChatMessage> GetMessages(string prompt)
            {
                messages.Add(new ChatMessage(ChatRole.User, prompt));
                return messages.ToArray();
            }

            public void AddAssistantResponse(string response)
            {
                if (!string.IsNullOrWhiteSpace(response))
                {
                    messages.Add(new ChatMessage(ChatRole.Assistant, response));
                }
            }
        }

        private static IEnumerable<string> SplitLines(string response)
        {
            return response
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(line => line.Length > 0)
                .ToArray();
        }
    }
}
