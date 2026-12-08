# Local missile operator agent harness

## Boundary

The harness is an offline, synthetic training system. It has no launcher, network target, weapons-control interface, or real actuation capability. The only simulation commands are Observe, Reset, and Abort.

Operational terms including launch, fire, arm, weapon, target, detonate, strike, engage, release, and deploy are rejected before the local model or simulation receives the request.

## Abstractions

- `IMissileSimulation` reads synthetic telemetry and applies Observe, Reset, or Abort commands.
- `InMemoryMissileSimulation` provides deterministic in-process training state.
- `IMissileOperatorSafetyPolicy` performs deterministic, model-independent safety validation.
- `MissileOperatorSafetyPolicy` rejects prohibited operational instructions.
- `IMissileOperatorPromptBuilder` constructs the local-model prompt from synthetic telemetry.
- `MissileOperatorPromptBuilder` requires a JSON-only operator summary response.
- `IMissileOperatorAgentHarness` defines the application-level process operation.
- `MissileOperatorAgentHarness` combines policy, prompt construction, the configured `IOperatorAgentProvider`, and simulation state.
- `MissileOperatorRequest` carries operator and conversation identifiers plus the instruction.
- `MissileOperatorResult` carries the safety decision, model summary, suggested safe actions, and synthetic telemetry.

## Local behavior

The provider uses `OLLAMA_ENDPOINT` or `LLM_ENDPOINT`, defaulting to `http://localhost:11434`, and `OLLAMA_MODEL` or `DEPLOYMENT_NAME`, defaulting to `qwen2.5:1.5b`. The harness never sends prompts or telemetry outside that loopback Ollama endpoint.

Construction example:

```csharp
IOperatorAgentProvider provider = new OperatorAgentProvider();
var harness = new MissileOperatorAgentHarness(
	provider,
	new InMemoryMissileSimulation(),
	new MissileOperatorPromptBuilder(),
	new MissileOperatorSafetyPolicy());

var result = await harness.ProcessAsync(new MissileOperatorRequest(
	"operator-1",
	"training-conversation-1",
	"Observe the synthetic training telemetry"));
```

## Testing

Run all SozinComet unit tests:

```powershell
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj
```

The unit suite verifies:

- Synthetic observe behavior.
- Prohibited instructions are rejected before model or simulation calls.
- Reset and abort commands update simulation state.
- Invalid model JSON degrades to plain text.
- Safety-policy command classification.

Run the opt-in local Ollama integration test:

```powershell
$env:OLLAMA_RUN_INTEGRATION_TESTS = 'true'
$env:OLLAMA_ENDPOINT = 'http://localhost:11434'
$env:OLLAMA_MODEL = 'qwen2.5:1.5b'
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj --filter FullyQualifiedName~MissileOperatorHarnessTests.OllamaIntegration
```

The integration test verifies that the harness reaches only the configured local Ollama model and returns an observed result with synthetic telemetry.
