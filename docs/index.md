# Documentation index

This page is the central index for maintained documentation in Takeoff-33.50. When adding, removing, moving, or materially changing a project specification or documentation page, update this index in the same change so links and summaries stay current.

## Project overview

- [Main README](../README.md) — project purpose, features, quick start, and technology overview.
- [Product Vision](./planning/product%20vision/vision.md) — aim of the project and its' main purpose.
- [Architecture and data flow](architecture.md) — application boundaries, client/server flow, geospatial data, and persistence.
- [Development guide](development.md) — prerequisites, local setup, configuration, tests, and troubleshooting.
- [HTTP API reference](api.md) — API endpoints and request/response contracts.
- [Continuous integration workflow](../.github/workflows/ci.yml) — automated client, server, and integration test jobs.

## SozinComet and local agent harness

- [SozinComet project notes](../server/SparkySparky/SozinComet/SozinComment.md) — current project scope, components, C# / F# FireControl boundary, Ollama configuration, and tests.
- [Missile operator harness specification](missile-operator-harness.md) — offline synthetic training harness, interfaces, safety boundary, and test instructions.
- [Operator agent provider specification](operator-agent.md) — local Ollama provider settings, behavior, and integration tests.
- [SozinComet agentic team API plan](agentic-team-api.md) — local runtime contract, fail-closed tool harness, role grants, approval gates, application boundary, and test coverage.
- [SQLite vector store README](../server/SparkySparky/SozinComet.Storage.Sqlite/README.md) — vector persistence setup and usage.

## Product and domain specifications

- [Blue Flame specification](planning/product%20vision/blue-flame.spec.md) — featured missile implementations and planned missile details.
- [BlueFlame API specification](blue-flame-api.md) — the read-only C# catalog API and its DTO contract.
- [Air Combat domain](planning/buisness%20domain/Air%20Combat.md) — air-combat domain hierarchy for aircraft and unmanned systems.
- [Rockets catalog](planning/buisness%20domain/rockets.md) — IAI rocket and loitering-munition catalog with links to detailed specs.
- [Gabriel missile spec](planning/buisness%20domain/missiles-spec-details/gabriel-spec.md) — Gabriel missile specification details.
- [Green Dragon missile spec](planning/buisness%20domain/missiles-spec-details/green-dragon-spec.md) — Green Dragon missile specification details.
- [Harop missile spec](planning/buisness%20domain/missiles-spec-details/harop-spec.md) — Harop missile specification details.
- [Nimrod missile spec](planning/buisness%20domain/missiles-spec-details/nimrod-spec.md) — Nimrod missile specification details.

## Design references

- [SOLID brief](SOLID%20brief.md) — concise SOLID design-principle reference.
- [Full SOLID brief](full%20SOLID%20brief.md) — expanded SOLID design-principle reference.
