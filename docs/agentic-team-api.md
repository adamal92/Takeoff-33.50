# SozinComet agentic team API plan

## Purpose and scope

Specify a local, offline-capable application boundary in SozinComet for an
agentic team service hosted by the ASP.NET Core `SparkySparky` project (called
“SparkySarky” in the request). The initial implementation of this design is
now present; this document remains its design and behavioral contract.

“API” here means a typed .NET service contract, not an HTTP API. The
SparkySparky application service calls the SozinComet contract. A public
controller/route, persistence, distributed execution, and browser integration
are out of scope until separately requested.

The team is for bounded, non-operational tasks. Tool execution is provided by
a typed harness contract; the default configuration permits only internal
collaboration tools and has no external connectors. No tool can widen or bypass
the existing synthetic-only boundary of the SozinComet simulation harness.

## Product vision

Give SparkySparky an internal, typed service boundary for asking a small team
of specialized local agents to collaborate on bounded text tasks. The service
should be usable without cloud credentials or connectivity, return an
attributable result to its caller, and fail visibly when local inference cannot
complete.

### Intended users and value

- **SparkySparky service developers** need a stable contract that hides model
  SDK details and can be tested without running a model.
- **Local operators/developers** need to run the same workflow with a
  pre-installed Ollama model and synthetic or otherwise non-sensitive text.
- **Maintainers** need clear role-by-role contributions, request correlation,
  explicit limits, and deterministic tests for application behavior.

### Product principles

1. **Local-first:** inference is restricted to a loopback Ollama endpoint;
   there is no remote fallback or automatic model download.
2. **Bounded and attributable:** configured roles run in a fixed order, each
   contribution is identified, and completion means all required roles ran.
3. **Host/provider separation:** SparkySparky consumes a SozinComet contract
   and does not depend on Ollama or agent-framework types.
4. **Fail-closed tools:** tools must be explicitly granted to configured roles;
   command execution and external side effects require verified human approval.
   The default configuration grants only internal collaboration tools; no
   external adapters or approval source is enabled by default.
5. **Explicit failure:** cancellation, validation failures, empty output, and
   local-provider errors are not disguised as successful responses.

Success means the agentic-team tests run without Ollama, MongoDB, Docker, or
network access; a host service can consume the SozinComet interface through
dependency injection; and the opt-in Ollama test uses only an already-running
local model.

## Product design

### User-to-result flow

```mermaid
sequenceDiagram
    participant Caller as SparkySparky caller
    participant Service as AgenticTeamService
    participant Runtime as IAgenticTeamRuntime
    participant Policy as AgenticTeamPolicy
    participant Executor as OllamaAgentExecutor
    participant Model as Local Ollama
    participant Tools as AgenticTeamToolHarness

    Caller->>Service: trusted caller ID + bounded request
    Service->>Runtime: AgentTeamRequest
    Runtime->>Policy: validate request and configured limits
    loop Fixed ordered roles
        Runtime->>Executor: role prompt + scoped conversation identity
        Executor->>Model: local chat completion + granted functions
        opt model requests an available tool
            Model->>Executor: function request
            Executor->>Tools: authorized, scoped tool call
            Tools-->>Executor: bounded tool result
            Executor->>Model: continue with tool result
        end
        Model-->>Executor: plain-text response
        Executor-->>Runtime: role response
    end
    Runtime-->>Service: correlated result + ordered contributions
    Service-->>Caller: host response DTO
```

The current role sequence is configured at startup (`planner`, `reviewer`,
`synthesizer`). Each role receives its own trusted system instructions plus a
JSON-encoded objective and prior contributions treated as untrusted text data.
The local executor exposes only granted, non-approval-required tools as model
functions during a role turn. The final role's non-empty response is the
result's final response. Role execution remains sequential.

### Interaction contract

- The application boundary supplies a trusted `CallerId`; it is not part of a
  public request DTO. The service caller supplies `RequestId` and
  `ConversationId` for correlation and local conversation scoping.
- The runtime validates identifiers, objective size, configured roles, and
  outputs before returning a completed result.
- Results echo request and conversation identifiers and preserve contribution
  order. The host service maps these to its own DTOs.
- Cancellation propagates as `OperationCanceledException`. Provider errors
  remain errors; incomplete work is not returned as completed.
- The executor keeps role-specific history in memory, keyed by caller,
  conversation, and role, and trims it to the most recent 20 turns. The
  runtime itself retains no per-request state.
- The tool harness exposes internal `team.message`, `team.delegate`, and
  `team.alert` handlers.   collaboration state is in-memory, role-validated, and scoped by caller
  and conversation; each category is bounded to 200 entries and the store
  retains at most 1,000 conversations. `team.inbox` reads recent messages,
  tasks, and alerts for that role. The default role grants expose only these
  internal tools; delegation requires rank 2 or higher.
- The local executor exposes only granted, non-approval-required tools as
  model functions and limits each turn to four tool iterations. Tool errors
  stop the turn and propagate; command execution and external effects are
  available only through the host's approval-checked API, never as autonomous
  model functions.
- No HTTP controller is currently registered. Any later route requires a
  separate authentication, request/response, and status-code design; the
  existing host has no authentication layer.

## Technical implementation planning

The initial implementation is complete. This section records its component
plan and the follow-on work required before expanding the product boundary.

| Phase | Deliverable | State / verification |
| --- | --- | --- |
| Core contract | Immutable request/result/role models, policy, prompt builder, sequential runtime, cancellation and output limits. | Implemented; covered by offline SozinComet unit tests. |
| Tool harness | Typed tool registry, role grants/ranks, bounded JSON inputs/results, approval checks, and adapter contract. | Implemented; default grants are limited to internal collaboration and risky tools fail closed. |
| Local inference | Ollama executor, environment-based endpoint/model selection, loopback-only validation, bounded role history. | Implemented; the opt-in integration test checks the local API/model and runs a synthetic task. |
| Host integration | SparkySparky DTOs, `IAgenticTeamService`, mapping, DI registration, SozinComet project reference. | Implemented; `WebApplicationFactory<Program>` test replaces the runtime with a fake. |
| Default verification | Deterministic unit and host tests, without a model or external service. | Implemented and run with the test commands below. |
| Public HTTP exposure | Controller, authentication/authorization, HTTP contract, status mapping, rate/size limits. | Not implemented; requires a separate product decision and design. |

### Follow-on technical decisions

- Before adding a public route, define authenticated caller identity and ensure
  the trusted `CallerId` cannot be supplied or overridden by a request body.
- If the service becomes a long-running or multi-user host, add an explicit
  total conversation-count/expiry policy. The current executor limits turns
  per conversation but retains conversation entries in process memory.
- Keep persistence, streaming, retries, and parallel execution behind
  separately reviewed contracts. `IAgenticTeamToolHarness` owns tool
  registration and role authorization; external adapters must not be granted
  to the runtime without an explicit review.
- Register tool handlers only in a trusted harness. A handler for web research,
  sandboxed commands, messaging, or other integrations must enforce its own
  destination, resource, timeout, and data-boundary restrictions. Command
  execution and external side effects additionally require an approval verifier
  that checks an approval against the complete request; a non-empty approval
  ID alone is not sufficient.
- The default host registers internal collaboration handlers and a deny-all
  approval verifier. External adapters for web research, sandboxed commands,
  or direct messaging must be
  explicitly registered and individually reviewed. The contract is
  programmatic/in-process, not an unauthenticated HTTP endpoint.
- The Ollama model must be installed locally before opt-in integration tests
  or inference can run; package restore/model installation are setup tasks,
  not runtime behavior.

## Dependency direction

```mermaid
flowchart LR
    Controller["Optional future ASP.NET controller"]
    AppService["SparkySparky.Services.AgenticTeamService"]
    Contract["SozinComet.Services.IAgenticTeamRuntime"]
    Runtime["SozinComet team runtime"]
    ToolHarness["IAgenticTeamToolHarness"]
    Executor["Local agent executor"]
    Ollama["Ollama on loopback"]
    ToolAdapters["Explicitly registered harness adapters"]

    Controller -. "out of scope" .-> AppService
    AppService --> Contract
    AppService -. "trusted host use only" .-> ToolHarness
    ToolHarness --> ToolAdapters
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

## Contract and abstractions

The core contracts and models below are implemented in the existing
`SozinComet.Services` and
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

`AgentTeamRequest` is an immutable record containing:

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

`AgentTeamResult` is an immutable record containing:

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

Keep the implementation small. Each collaborator provides a test seam or
isolates a distinct responsibility:

| Abstraction | Responsibility |
| --- | --- |
| `IAgenticTeamRuntime` / `AgenticTeamRuntime` | Public SozinComet use case: validate, coordinate configured roles, collect attributable output, synthesize the result. |
| `ILocalAgentExecutor` / `OllamaAgentExecutor` | Execute one role turn against a configured Ollama endpoint on loopback. Keep SDK-specific objects private to the adapter. |
| `IAgenticTeamPromptBuilder` / `AgenticTeamPromptBuilder` | Build role-scoped prompts from the fixed team policy and request; do not allow request text to override system policy. |
| `IAgenticTeamPolicy` / `AgenticTeamPolicy` | Deterministic validation and local/non-operational constraints, independent of model output. |
| `AgentRole` and `AgentTeamOptions` | Immutable role configuration and bounded limits, validated once at startup. |
| `IAgenticTeamToolHarness` / `AgenticTeamToolHarness` | Programmatic tool catalog and dispatcher; enforces configured role grants/ranks, input/output limits, and verified approvals. Safe granted tools are passed to model function calling. |
| `IAgentToolHandler` | Trusted, separately registered harness adapter for a specific tool; receives scoped caller/conversation context and JSON arguments. |
| `IAgentToolApprovalVerifier` | Verifies approval for command execution or external side effects. The default implementation denies every request. |
| `IAgentTeamCollaborationStore` / `InMemoryAgentTeamCollaborationStore` | Bounded, caller/conversation-scoped internal messages, delegated tasks, and severity-tagged alerts. |

Prefer the simple sequential coordinator. Parallel role
execution, retries, persistence, memory stores, and generalized plugin/tool
systems are not prerequisites for this API and should not be added without
separate requirements.

The role configuration should be application-owned and fixed at startup (for
example, `Planner`, `Reviewer`, and `Synthesizer`), not supplied as arbitrary
instructions by a request. Each role receives only the information needed for
its turn. Default startup configuration grants only internal collaboration tools.
Only explicitly granted, non-approval-required handlers are exposed as model
functions to that role. Approval-required tools are callable only by a trusted
host through the typed harness API with a verified approval.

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

`IAgenticTeamService` / `AgenticTeamService` is in
`SparkySparky.Services`. It accepts a SparkySparky request DTO, performs
host-level validation/authorization if those are added, maps to
`AgentTeamRequest`, calls `IAgenticTeamRuntime.RunAsync`, then maps the response
to a host DTO. It does not duplicate team orchestration or local-model
configuration.

No HTTP controller is currently registered. If a route is later approved,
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
   endpoint. No cloud provider, remote fallback, or model auto-download is
   permitted. Any network-capable tool is a separately registered adapter and
   is governed by its own configuration and grants.
7. **Non-operational:** the team runtime cannot change simulation, map, sensor,
   database, or external system state. Internal collaboration data is isolated
   from those systems.
8. **Tool authorization:** a tool call requires a registered handler, an
   explicit role grant, and the configured minimum rank. Command execution and
   external side effects require a successful approval-verifier result.
9. **Bounded tool I/O:** malformed/oversized JSON arguments and empty/oversized
   handler results fail explicitly; cancellation propagates to the handler.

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

## Implementation locations

The initial implementation is organized as follows:

```text
server/SparkySparky/SozinComet/
  Models/
    AgentTeamModels.cs
  Services/
    IAgenticTeamRuntime.cs
    AgenticTeamRuntime.cs
    AgenticTeamPromptBuilder.cs
    AgenticTeamPolicy.cs
    OllamaAgentExecutor.cs
server/SparkySparky/SparkySparky/
  DTOs/
    RunAgenticTeamRequest.cs
  Services/
    IAgenticTeamService.cs
    AgenticTeamService.cs
  Program.cs
server/SparkySparky/SozinComet.Tests/
  AgenticTeamPolicyTests.cs
  AgenticTeamRuntimeTests.cs
  AgenticTeamOllamaIntegrationTests.cs
server/SparkySparky/SparkySparky.Tests/
  AgenticTeamServiceTests.cs
  AgenticTeamServiceIntegrationTests.cs
```

`Program.cs` registers the SozinComet collaborators and runtime as singletons
and `IAgenticTeamService` as scoped, following the host's existing DI style.
The runtime is stateless; the singleton `OllamaAgentExecutor` keys bounded
conversation history by caller, conversation, and role, and serializes turns
within each key. The host and host-test projects reference SozinComet.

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
`OLLAMA_RUN_INTEGRATION_TESTS` flag. The test is reported as skipped unless
explicitly enabled. Before making a request, assert that the configured
endpoint is loopback; check `/api/tags` for the configured model; then run a
harmless synthetic text-only task and verify a non-empty response, role
attribution, and correlation. If enabled but Ollama/model is unavailable, the
test fails with an actionable message. No real operational data, tools, live
systems, remote endpoint, or model download is involved.

### Validation commands

Run the SozinComet tests and SparkySparky service/integration tests. Without
the opt-in variable, the Ollama integration test is skipped and no Ollama
request is made:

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

## Deliberate scope limits

The implementation adds no HTTP route, durable persistence, distributed
execution, parallel agent calls, or retries. Internal collaboration is
in-memory only. The local model and model packages must be installed before
offline use; the service never downloads a model or falls back to a hosted
provider. The host does not include network, command-sandbox, or external-messaging
adapters; these must be separately implemented and registered with their own
resource limits and safety policies. The generic handler contract supports
web search/scraping and messaging connectors without putting provider SDKs in
the team runtime.
