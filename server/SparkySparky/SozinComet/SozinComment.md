# SozinComet

SozinComet is a local agent and simulation project. Its current operator harness is an **offline training/demo simulation** using synthetic telemetry and a local Ollama model. It is not a live missile operator, weapons copilot, or operational control system; it has no connection to real weapons, sensors, targets, or actuation hardware.

## Current purpose and scope

The project explores an agentic assistant workflow in a controlled training scenario: read synthetic telemetry, provide a short natural-language summary, and apply one of three deterministic simulation actions: observe, reset, or abort. Prohibited operational requests are rejected before reaching the model. The language model is used for summaries and suggested safe training actions, not as the safety authority or command executor.

Everything in the harness runs locally. The `OperatorAgentProvider` connects to Ollama, normally at `http://localhost:11434`, using the configured local model. The simulation state is held in process by `InMemoryMissileSimulation`; it is sample data and is not connected to the rest of the application’s sensors or services.

## FireControl C# / F# boundary

SozinComet's `IFireControlService` / `FireControlService` adapts the
`MetalAbs.SharedServices.ISayService` contract to the C# caller. The shared
interface is implemented in F# by `FireControl.SayService`, which delegates to
the `FireControl.Say` module. `FireControlService.SayHello` returns a lazy
LanguageExt `Eff<Unit>`; it validates the name when creating the effect and
calls the shared service only when the effect is run. This example demonstrates
interoperability between the C# and F# libraries; it only writes a greeting and
is not connected to the simulation or to any real-world actuation.

## Agentic team product vision

Provide SparkySparky with a stable in-process API for bounded text tasks that
benefit from a small, attributable team of local agents. Keep ordinary tests
offline and keep model selection, connectivity, and failures explicit.

## Agentic team design

The SparkySparky application service calls SozinComet's
`IAgenticTeamRuntime`. The runtime runs the configured planner, reviewer, and
synthesizer roles sequentially through a loopback-only Ollama adapter and
returns ordered contributions with request correlation. A separate
`IAgenticTeamToolHarness` provides bounded internal messaging, task delegation,
and severity-tagged alerts for trusted host callers. Tool grants are empty by
default for external capabilities; the default roles receive only internal
collaboration tools. The approval verifier denies command execution and
external side effects. Granted non-approval-required tools are exposed to local
model turns, while approval-required tools remain host-only. There is no
public HTTP route, and no tool connects to the simulation harness.

## Technical implementation planning

The initial contract, local adapter, host DI wiring, deterministic unit tests,
and host integration test are implemented. The Ollama model integration test
is opt-in. Before considering a public route or persistent multi-user
deployment, plan authentication and caller identity, HTTP semantics, and
conversation-expiry limits. See the [agentic team API specification](../../../docs/agentic-team-api.md)
for the complete vision, design flow, contracts, implementation status, and
verification plan.

## Main components

- **`IOperatorAgentProvider` / `OperatorAgentProvider`** — common agent interface and Ollama-backed local model provider. Provider conversations keep in-memory history per operator and conversation ID.
- **`IMissileOperatorAgentHarness` / `MissileOperatorAgentHarness`** — orchestrates request validation, safety-policy check, telemetry retrieval, prompt creation, local model response, and simulation-only action.
- **`IMissileSimulation` / `InMemoryMissileSimulation`** — deterministic in-memory telemetry and `Observe`, `Reset`, and `Abort` state transitions.
- **`IMissileOperatorSafetyPolicy` / `MissileOperatorSafetyPolicy`** — model-independent pre-check that rejects configured operational terms and selects only a supported simulation command.
- **`IMissileOperatorPromptBuilder` / `MissileOperatorPromptBuilder`** — supplies synthetic telemetry and constrained response instructions to the model.
- **Request/result models** — `MissileOperatorRequest`, `MissileOperatorResult`, `MissileTelemetrySnapshot`, and command/decision enums define the harness boundary.
- **`IAgenticTeamRuntime` / `AgenticTeamRuntime`** — provider-neutral, sequential role orchestration for local text tasks. It returns correlated results and attributable role contributions and supplies only granted tools from the separate harness; it has no connection to the simulation harness.
- **`IAgenticTeamToolHarness` / `AgenticTeamToolHarness`** — separately callable tool dispatcher with startup role grants/ranks, bounded JSON input/output, and approval checks.
- **`IAgentTeamCollaborationStore` / `InMemoryAgentTeamCollaborationStore`** — caller/conversation-scoped internal messages, delegated tasks, and severity-tagged alerts, bounded to 200 entries per category.
- **`IAgentToolHandler` / `IAgentToolApprovalVerifier`** — trusted extension points for additional harness tools and approval verification; the default verifier denies approval-required tools.
- **`ILocalAgentExecutor` / `OllamaAgentExecutor`** — local Ollama adapter restricted to HTTP(S) loopback endpoints. Per-role conversation history is in memory, bounded to 20 turns, and isolated by caller, conversation, and role.
- **`IAgenticTeamService` / `AgenticTeamService`** — SparkySparky application boundary which maps host DTOs to the SozinComet runtime contract. No public HTTP route is registered.
- **`IChunkVectorStore`** — a separate persistence abstraction for vector chunks, implemented in the `SozinComet.Storage.Sqlite` project. It is not currently wired into the missile operator harness.
- **`IFireControlService` / `FireControlService`** — a LanguageExt `Eff<Unit>` adapter over the shared `MetalAbs.SharedServices.ISayService` contract, implemented by the F# `FireControl.SayService`.

## Local configuration

`OperatorAgentProvider` reads configuration in this order:

| Setting | Environment variables | Default |
| --- | --- | --- |
| Ollama endpoint | `OLLAMA_ENDPOINT`, then legacy `LLM_ENDPOINT` | `http://localhost:11434` |
| Model name | `OLLAMA_MODEL`, then legacy `DEPLOYMENT_NAME` | `qwen2.5:1.5b` |

The selected model must already be installed in Ollama. For example, `ollama pull qwen2.5:1.5b` requires network access if the model is not already present; after installation, inference can run offline. No cloud model service is required by this project.

## Tests

The xUnit project `SozinComet.Tests` includes deterministic unit tests for provider setup/input validation and harness behavior, including safe observe/reset/abort handling, rejection of prohibited instructions before model use, and plain-text fallback for invalid model JSON.

Agentic team unit tests use a fake local executor. The SparkySparky application-service integration test hosts the real dependency-injection graph and replaces the runtime with a deterministic fake. These tests require no Ollama, MongoDB, Docker, or network access.

Ollama integration tests are opt-in through `OLLAMA_RUN_INTEGRATION_TESTS=true`. The agentic team integration test verifies a synthetic text-only task through all configured roles. It uses only an HTTP(S) loopback endpoint and a model already installed in Ollama; it never pulls a model or falls back to a hosted provider. Ordinary tests are offline.

From the repository root, run the unit tests:

```powershell
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj
```

Run the missile-harness Ollama integration test:

```powershell
$env:OLLAMA_RUN_INTEGRATION_TESTS = 'true'
$env:OLLAMA_ENDPOINT = 'http://localhost:11434'
$env:OLLAMA_MODEL = 'qwen2.5:1.5b'
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj --filter FullyQualifiedName~MissileOperatorHarnessTests.OllamaIntegration
```

Run the agentic-team unit and host tests:

```powershell
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj --filter FullyQualifiedName~AgenticTeam
dotnet test server\SparkySparky\SparkySparky.Tests\SparkySparky.Tests.csproj --filter FullyQualifiedName~AgenticTeam
```

Run the opt-in local agentic-team integration test with Ollama and its model
already installed:

```powershell
$env:OLLAMA_RUN_INTEGRATION_TESTS = 'true'
$env:OLLAMA_ENDPOINT = 'http://localhost:11434'
$env:OLLAMA_MODEL = 'qwen2.5:1.5b'
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj --filter FullyQualifiedName~AgenticTeamOllamaIntegrationTests
```

## Project dependencies

The `SozinComet` library targets .NET 8 and uses OllamaSharp, Microsoft.Extensions.AI, and Microsoft.Agents.AI. The separate `SozinComet.Storage.Sqlite` library provides SQLite-backed vector storage; it is not needed to run the current in-memory operator harness.

## Related documentation

- [Missile operator harness specification and test instructions](../../../docs/missile-operator-harness.md)
- [Local Ollama operator-agent provider](../../../docs/operator-agent.md)
- [SozinComet SQLite vector store](../SozinComet.Storage.Sqlite/README.md)
- [Repository architecture](../../../docs/architecture.md)
- [Development guide](../../../docs/development.md)
- [Repository overview](../../../README.md)
