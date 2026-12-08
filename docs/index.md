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

- [SozinComet project notes](../server/SparkySparky/SozinComet/SozinComment.md) — current project scope, components, Ollama configuration, and tests.
- [Missile operator harness specification](missile-operator-harness.md) — offline synthetic training harness, interfaces, safety boundary, and test instructions.
- [Operator agent provider specification](operator-agent.md) — local Ollama provider settings, behavior, and integration tests.
- [SozinComet agentic team API plan](agentic-team-api.md) — planned local-only runtime contract, SparkySparky application boundary, abstractions, invariants, and test coverage.
- [SQLite vector store README](../server/SparkySparky/SozinComet.Storage.Sqlite/README.md) — vector persistence setup and usage.

## Design references

- [SOLID brief](SOLID%20brief.md) — concise SOLID design-principle reference.
- [Full SOLID brief](full%20SOLID%20brief.md) — expanded SOLID design-principle reference.
