# Operator Agent specification

## Purpose

`OperatorAgentProvider` creates a Microsoft Agent Framework `AIAgent` backed by a local Ollama chat model. It must not require Azure or another hosted model provider.

## Configuration

| Setting | Environment variable | Default |
| --- | --- | --- |
| Ollama endpoint | `OLLAMA_ENDPOINT`, then legacy `LLM_ENDPOINT` | `http://localhost:11434` |
| Ollama model | `OLLAMA_MODEL`, then legacy `DEPLOYMENT_NAME` | `qwen2.5:1.5b` |

The model must be installed locally. Pull it with:

```powershell
ollama pull qwen2.5:1.5b
```

The endpoint and model can also be supplied directly with `new OperatorAgentProvider(endpoint, model)`.

## Behavior

- `GetAgent()` returns the configured provider agent.
- `SingleLineResponse(...)` validates all inputs, runs the prompt, and collapses line breaks into spaces.
- `MultiLineResponse(...)` validates all inputs and returns non-empty trimmed lines.
- `RunCommandsAsync(...)` runs the prompt asynchronously and returns non-empty trimmed lines.
- A `userId`/`conversationId` pair uses one persistent agent session for that pair.
- Ollama errors and unavailable endpoints are surfaced rather than converted into success-shaped responses.

## Tests

Unit tests verify construction, configuration validation, and argument validation:

```powershell
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj
```

The Ollama integration tests are opt-in. Ollama integration can pass through `OLLAMA_ENDPOINT` and `OLLAMA_MODEL`:

```powershell
$env:OLLAMA_RUN_INTEGRATION_TESTS = 'true'
$env:OLLAMA_ENDPOINT = 'http://localhost:11434'
$env:OLLAMA_MODEL = 'qwen2.5:1.5b'
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj --filter FullyQualifiedName~OperatorAgentProviderTests
```

The integration tests verify:

1. The Ollama HTTP API is reachable.
2. The configured model is installed.
3. The provider receives a model-generated response.
4. A conversation retains context across multiple provider calls.
