# SozinComet agentic team API plan

## Purpose and scope

Specify a local, offline-capable application boundary in SozinComet for an
agentic team service hosted by the ASP.NET Core `SparkySparky` project (called
“SparkySarky” in the request). This is a design document only: no interfaces,
runtime behavior, project references, endpoints, or tests are implemented by
this change.

“API” here means a typed .NET service contract, not an HTTP API. The future
SparkySparky application service will call the SozinComet contract. A public
controller/route, persistence, distributed execution, and browser integration
are out of scope until separately requested.

The team is for local, non-operational text tasks. It has no tool execution,
real-world actuation, live sensor/target access, or ability to execute commands.
It must not widen or bypass the existing synthetic-only boundary of the
SozinComet simulation harness.

## Proposed dependency direction

```mermaid
flowchart LR
    Controller["Optional future ASP.NET controller"]
    AppService["SparkySparky.Services.AgenticTeamService"]
    Contract["SozinComet.Services.IAgenticTeamRuntime"]
    Runtime["SozinComet team runtime"]
    Executor["Local agent executor"]
    Ollama["Ollama on loopback"]

    Controller -. "out of scope" .-> AppService
    AppService --> Contract
    Contract --> Runtime
    Runtime --> Executor
    Executor --> Ollama
```

- SozinComet defines provider-neutral request/result models and the
  `IAgenticTeamRuntime` contract.
- SozinComet provides the runtime implementation and a local-model adapter.
- SparkySparky references SozinComet and contains an
  `IAgenticTeamService` / `AgenticTeamService` application boundary. The service
  depends on `IAgenticTeamRuntime`, not OllamaSharp, Microsoft Agent Framework,
  or a concrete SozinComet implementation.
- Keep orchestration and model-specific packages in SozinComet. Do not put
  model SDK types in SparkySparky DTOs or controller signatures.
- Do not connect this runtime to `IMissileSimulation`, maps, sensors, or
  actuation. The existing operator harness remains its own isolated feature.

## Proposed contract and abstractions

Names below are proposed design names, not existing code. Place public
contracts and models in the existing `SozinComet.Services` and
`SozinComet.Models` namespaces, matching the current project organization,
nullable-reference settings, .NET 8 target, and async `CancellationToken`
conventions.

### Public SozinComet API

`IAgenticTeamRuntime` is the primary boundary consumed by
`SparkySparky.Services.AgenticTeamService`.

```csharp
public interface IAgenticTeamRuntime
{
    Task<AgentTeamResult> RunAsync(
        AgentTeamRequest request,
        CancellationToken cancellationToken = default);
}
```

`AgentTeamRequest` should be an immutable record containing:

- `RequestId`: caller-supplied correlation identifier.
- `CallerId`: trusted caller scope used for conversation isolation; it must be
  supplied by the application boundary, not accepted from an unauthenticated
  public request body.
- `ConversationId`: local conversation scope; must not be shared across
  unrelated callers.
- `Objective`: the bounded text task for the team.
- Optional bounded context only if a concrete host use case requires it; do
  not add arbitrary tool, URL, model, prompt-template, or endpoint controls to
  the caller-facing request.

`AgentTeamResult` should be an immutable record containing:

- `RequestId` and `ConversationId`, copied from the request.
- A terminal status (initially `Completed`; add other returned statuses only
  where the service can define useful, non-ambiguous behavior).
- The synthesized final response.
- Ordered, attributable `AgentContribution` values (role identifier and
  response) sufficient for auditing and deterministic tests.

Cancellation should throw `OperationCanceledException`; invalid requests
should follow the repository's .NET argument-validation conventions. Model,
transport, and orchestration errors must remain visible to the caller, either
as documented exceptions or a deliberately designed typed failure result.
Never turn a failed or empty run into a success-shaped answer.

### Runtime collaborators

Keep the first implementation small. Add a collaborator only where it gives a
test seam or isolates a real responsibility:

| Abstraction | Responsibility |
| --- | --- |
| `IAgenticTeamRuntime` / `AgenticTeamRuntime` | Public SozinComet use case: validate, coordinate configured roles, collect attributable output, synthesize the result. |
| `ILocalAgentExecutor` / `OllamaAgentExecutor` | Execute one role turn against a configured Ollama endpoint on loopback. Keep SDK-specific objects private to the adapter. |
| `IAgenticTeamPromptBuilder` / `AgenticTeamPromptBuilder` | Build role-scoped prompts from the fixed team policy and request; do not allow request text to override system policy. |
| `IAgenticTeamPolicy` / `AgenticTeamPolicy` | Deterministic validation and local/non-operational constraints, independent of model output. |
| `AgentRole` and `AgentTeamOptions` | Immutable role configuration and bounded limits, validated once at startup. |

Prefer a simple sequential coordinator in the initial version. Parallel role
execution, retries, persistence, memory stores, and generalized plugin/tool
systems are not prerequisites for this API and should not be added without
separate requirements.

The role configuration should be application-owned and fixed at startup (for
example, `Planner`, `Reviewer`, and `Synthesizer`), not supplied as arbitrary
instructions by a request. Each role receives only the information needed for
its turn. No role is granted tools or command execution.

The internal collaborator shapes should stay narrow. For example:

```csharp
public interface ILocalAgentExecutor
{
    Task<AgentTurnResponse> CompleteAsync(
        AgentTurnRequest request,
        CancellationToken cancellationToken = default);
}

public interface IAgenticTeamPromptBuilder
{
    string BuildRolePrompt(
        AgentTeamRequest request,
        AgentRole role,
        IReadOnlyList<AgentContribution> priorContributions);
}

public interface IAgenticTeamPolicy
{
    void ValidateRequest(AgentTeamRequest request);
    void ValidateOptions(AgentTeamOptions options);
}
```

`AgentTurnRequest` should carry the role identity and one bounded prompt;
`AgentTurnResponse` should contain plain text only. Keep both internal unless
another assembly needs them. `AgentRole` should hold a stable role ID and
application-owned instructions. `AgentTeamOptions` should hold the configured
ordered roles and explicit request/output limits. Keep Ollama endpoint/model
configuration in provider options, not in the caller's request. The host
application service should expose a similarly small asynchronous method, for
example `RunAsync(AgenticTeamServiceRequest, CancellationToken)`, and derive
trusted `CallerId` from its caller context.

### SparkySparky application boundary

`IAgenticTeamService` / `AgenticTeamService` belongs in
`SparkySparky.Services`. It should accept a SparkySparky request DTO, perform
host-level validation/authorization if those are added, map to
`AgentTeamRequest`, call `IAgenticTeamRuntime.RunAsync`, then map the response
to a host DTO. It should not duplicate team orchestration or local-model
configuration.

Do not add an HTTP controller in this phase. If a route is later approved,
define its DTO and status-code contract separately and test it through
`WebApplicationFactory<Program>` with the runtime replaced by a deterministic
fake.

## Behavioral contract and invariants

For request \(r\), runtime result \(o\), configured ordered role sequence
\(T=(t_1,\ldots,t_n)\), and observed contributions \(C\):

1. **Correlation:** \(o.RequestId=r.RequestId \land
   o.ConversationId=r.ConversationId\).
2. **Attribution/order:** if the configured pipeline completes, every
   contribution has a configured role and \(C\) follows the configured order.
   The initial sequential implementation has \(|C|=|T|\).
3. **No fabricated success:** `Completed` implies a non-empty final response
   and all required turns completed; an exception, failed turn, or cancellation
   cannot produce `Completed`.
4. **Cancellation:** once cancellation is observed, no later role turn starts;
   the original cancellation is propagated.
5. **Isolation:** histories are scoped by trusted caller/conversation identity;
   no prompt or conversation state crosses those identities.
6. **Local-only:** inference is sent only to a configured loopback Ollama
   endpoint. No cloud provider, remote fallback, model auto-download, or
   outbound tool call is permitted.
7. **Non-operational:** team output is text only. It cannot change simulation,
   map, sensor, database, or external system state.

Request validation must reject null/blank correlation identifiers and
objectives, and enforce documented size/role-count limits before model
invocation. Limits belong in validated options rather than magic values in the
coordinator. Failure should be explicit; do not silently truncate or ignore
invalid inputs.

### Lean 4 model of correlation and completion

The following is a small contract sketch for review, not a repository build
dependency or a claim that the production implementation is formally verified:

```lean
structure TeamRequest where
  requestId : String
  conversationId : String
  objective : String

structure TeamResult where
  requestId : String
  conversationId : String
  completed : Bool
  finalResponse : String
  contributionCount : Nat

def correlated (request : TeamRequest) (result : TeamResult) : Prop :=
  result.requestId = request.requestId ∧
  result.conversationId = request.conversationId

def validCompletion (result : TeamResult) : Prop :=
  result.completed = true →
    result.finalResponse.length > 0 ∧ result.contributionCount > 0

theorem correlation_is_reflexive (request : TeamRequest) :
    correlated request
      { requestId := request.requestId
        conversationId := request.conversationId
        completed := false
        finalResponse := ""
        contributionCount := 0 } := by
  constructor <;> rfl
```

The executable test suite remains the source of behavioral verification. A
later formalization should model the same public invariants rather than create
a second, divergent specification.

## Local and offline requirements

- Reuse the current Ollama environment variables and precedence:
  `OLLAMA_ENDPOINT`, then legacy `LLM_ENDPOINT`, defaulting to
  `http://localhost:11434`; `OLLAMA_MODEL`, then legacy `DEPLOYMENT_NAME`,
  defaulting to `qwen2.5:1.5b`.
- Validate the resolved endpoint as an absolute loopback URI before any model
  request. Do not accept a non-loopback endpoint for this feature.
- Require the model to already be installed. Never run `ollama pull`
  automatically or access a hosted API as a fallback.
- Default unit and host-service integration tests must use fakes and synthetic
  inputs, make no Ollama/network calls, and require no MongoDB or Docker.
- Optional Ollama integration tests may call only the configured loopback
  endpoint and must be explicitly opted in. They must fail with an actionable
  message when opted in but Ollama/model is unavailable; they must not silently
  pass or download dependencies/models.
- “Offline run” means runtime and ordinary test execution after .NET packages
  and the local model are installed. Initial NuGet restore/model installation
  may require a separate online setup step.

## Planned implementation locations

These are a future implementation outline; this documentation-only change does
not create these files.

```text
server/SparkySparky/SozinComet/
  Models/
    AgentTeamRequest.cs
    AgentTeamResult.cs
    AgentTeamOptions.cs
  Services/
    IAgenticTeamRuntime.cs
    ILocalAgentExecutor.cs
    IAgenticTeamPromptBuilder.cs
    IAgenticTeamPolicy.cs
    AgenticTeamRuntime.cs
    AgenticTeamPromptBuilder.cs
    AgenticTeamPolicy.cs
    OllamaAgentExecutor.cs
server/SparkySparky/SparkySparky/
  DTOs/
    RunAgenticTeamRequest.cs
    AgenticTeamResponse.cs
  Services/
    IAgenticTeamService.cs
    AgenticTeamService.cs
  Program.cs
server/SparkySparky/SozinComet.Tests/
  AgenticTeamRuntimeTests.cs
  AgenticTeamPolicyTests.cs
  AgenticTeamOllamaIntegrationTests.cs
server/SparkySparky/SparkySparky.Tests/
  AgenticTeamServiceTests.cs
  AgenticTeamServiceIntegrationTests.cs
```

Register the host-facing service and stateless collaborators through
`Program.cs`, following the existing service registration style. Decide
lifetimes from the actual implementation: no per-request state may be stored
on a singleton; any shared conversation state must be concurrency-safe and
keyed by caller plus conversation. Add a `SozinComet` project reference to the
host only when implementing this plan.

## Test plan and acceptance criteria

Use the existing xUnit projects and naming conventions. Fakes should capture
call count, role, prompt, and cancellation token so tests can prove behavior,
not merely inspect returned constants.

### SozinComet unit tests (always offline)

`AgenticTeamPolicyTests`:

- Reject null/blank request IDs, conversation IDs, and objectives.
- Reject configured limits outside valid ranges at startup.
- Reject remote/non-loopback endpoint configuration before any network client
  is created.
- Confirm request content cannot replace fixed role instructions or grant
  tools/capabilities.

`AgenticTeamRuntimeTests`:

- Runs configured roles in the declared order and returns their attributable
  contributions plus final synthesis.
- Preserves request/conversation correlation in the result.
- Does not begin the next role after cancellation; propagates
  `OperationCanceledException`.
- Surfaces executor failures and does not return a `Completed` result or a
  fabricated fallback.
- Rejects empty/invalid model output according to the documented result
  contract.
- Keeps calls for different caller/conversation pairs isolated, including
  concurrent calls.
- Makes zero executor calls for invalid requests and zero calls to any
  non-local service.

### SparkySparky service tests (always offline)

`AgenticTeamServiceTests`:

- Maps host request fields to the SozinComet request and maps the returned
  correlation/result fields back without loss.
- Passes the caller's cancellation token unchanged.
- Propagates runtime errors rather than converting them into a successful
  response.
- Uses a fake `IAgenticTeamRuntime`; no real Ollama, MongoDB, or HTTP listener
  is needed.

`AgenticTeamServiceIntegrationTests`:

- Build the host with `WebApplicationFactory<Program>` and replace
  `IAgenticTeamRuntime` with a deterministic fake.
- Verify dependency registration and that the application service reaches the
  fake runtime.
- If an HTTP endpoint is added in a later scope, additionally verify request
  validation, response JSON/correlation, cancellation/error mapping, and
  relevant status codes over in-memory HTTP.

### Optional local Ollama integration test

Use an opt-in test convention consistent with the existing
`OLLAMA_RUN_INTEGRATION_TESTS` flag. Before making a request, assert that the
configured endpoint is loopback; check `/api/tags` for the configured model;
then run a harmless synthetic text-only task and verify a non-empty response,
role attribution, and correlation. No real operational data, tools, live
systems, remote endpoint, or model download is involved.

### Commands after implementation

Run the SozinComet unit tests and SparkySparky service/integration tests:

```powershell
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj
dotnet test server\SparkySparky\SparkySparky.Tests\SparkySparky.Tests.csproj
```

Run the opt-in local-model test only when Ollama and the model are already
installed and running on loopback:

```powershell
$env:OLLAMA_RUN_INTEGRATION_TESTS = 'true'
$env:OLLAMA_ENDPOINT = 'http://localhost:11434'
$env:OLLAMA_MODEL = 'qwen2.5:1.5b'
dotnet test server\SparkySparky\SozinComet.Tests\SozinComet.Tests.csproj --filter FullyQualifiedName~AgenticTeamOllamaIntegrationTests
```

Acceptance requires all default tests to pass with no external service
available, the opt-in test to use loopback only, and the host to depend only on
the SozinComet contract rather than model-framework types.

## Implementation sequence

1. Agree on the request/result fields, fixed initial role sequence, output
   limits, and error semantics.
2. Add SozinComet models, policy, executor abstraction, prompt builder, and
   runtime with deterministic unit tests.
3. Add the Ollama adapter and explicitly opted-in local integration test.
4. Add the SozinComet project reference, host DTOs, application service, and
   offline service/DI integration tests in SparkySparky.
5. Update the main architecture/development/project notes for the implemented
   behavior and local configuration; keep this document as the design contract
   or replace it with an implementation specification.
