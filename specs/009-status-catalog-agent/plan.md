# Implementation Plan: Status Catalog Analytics Agent

**Branch**: `feature/spec-009-status-catalog-agent` | **Date**: 2026-12-30 | **Spec**: [spec.md](./spec.md)

**Input**: `specs/009-status-catalog-agent/spec.md`

## Summary

Add an authenticated, read-only reference API for exact, access-scoped Status analytics. A dedicated application query applies the access boundary and validated structured filters before a single consistent read, computes all metrics independently of capped result and prompt samples, and optionally requests one provider-independent narrative. Disabled or skipped AI returns the same report shape; provider failure returns a safe 503. Feature-scoped, bounded guidance is opt-in and reloaded on each narrative request. Explicitly exclude this example and its wiring from generated solutions.

## Technical Context

**Language/Version**: C# / .NET 10; Python 3 for the existing generator and its checks.

**Primary Dependencies**: Existing ASP.NET Core Minimal APIs, MongoDB driver, Microsoft.Extensions options/DI and `Template.Ai`; no new package selected.

**Storage**: Existing MongoDB Status collection, read only; operator-managed UTF-8 guidance files outside the database. No report persistence or cache.

**Testing**: Existing xUnit v3 API, application and AI projects; generator tests/checks and a generated-solution build. See [quickstart.md](./quickstart.md).

**Target Platform**: Existing .NET backend on Linux or Windows; optional configured Copilot runtime for a live narrative.

**Project Type**: Backend API reference example; no frontend change.

**Performance Goals**: No latency or throughput target specified. Zero model calls when disabled/skipped and at most one otherwise; record and guidance payloads are bounded.

**Constraints**: Exact metrics over all authorized matches; no mutations, hidden-data inference, autonomous tools, retry/fallback, report sharing, secrets in responses or logs, or automatic schema generation. Propagate cancellation. Provider SDK types stay inside `Template.Ai`.

**Scale/Scope**: One reference Status catalog; no assumed maximum catalog size. Stream a consistent authorized result set rather than materializing an unbounded catalog; exact duplicate groups may require memory proportional to distinct values, and output metrics can grow with distinct dates and duplicates.

## Constitution Check

**Scope**: backend; governed by [backend constitution](../../.specify/memory/constitutions/backend.md).

| Gate | Before research | Post-design evidence |
|---|---|---|
| I. Layered architecture and contracts | Pass | Authenticated API and public DTOs delegate to a read-only application query; persistence and provider adapters remain behind abstractions. Existing endpoints remain unchanged. |
| II. Generator integrity | Pass with verification | Explicit generator exclusion and generated-output build/test checks are required; no schema mapping of this example. |
| III. Authentication and security | Pass | Existing authorization remains; validate before reads; no secrets, raw exceptions, or paths in errors/logs; no write capability exposed to the model. |
| IV. Integration boundaries | Pass | Provider-specific structured-message support stays in `Template.Ai`; provider-neutral capability and validated options serve the application. Existing foundation configuration behavior is preserved. |
| V. Evidence-based verification | Pass | [quickstart.md](./quickstart.md) defines focused tests for every boundary, full-set metrics, failure and cancellation, and generator output. Live AI is conditional, not assumed verified. |

No constitution exception is proposed. Guidance is documentation consumed by the backend, not frontend accessibility work; no UI behavior changes.

## Project Structure

### Documentation

```text
specs/009-status-catalog-agent/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── contracts/status-catalog-analysis.md
└── quickstart.md
```

`tasks.md` belongs to the later task-generation phase.

### Source Code

```text
src/
├── Template.Api/                 # authenticated example endpoint, binding and sanitized errors
├── Template.Application/         # query orchestration, access policy, analytics and abstractions
├── Template.Contract/            # request and report DTOs
├── Template.DatabaseFactory/     # cancellation-aware read adapter and access-filter composition
├── Template.Ai/                  # provider-neutral segmented prompt capability and provider adapter
└── Template.Model/               # existing Status model, unchanged
scripts/generate_base.py          # explicit exclusion of reference-only files and wiring
tests/
├── Template.Api.Tests/
├── Template.Application.Tests/
└── Template.Ai.Tests/
```

**Structure Decision**: Keep Status-specific code in clearly identified feature directories/files in the existing layers. Introduce a dedicated read abstraction rather than changing the semantics of generic CRUD; provide the provider-specific database implementation in the infrastructure layer. Keep reusable AI and guidance mechanisms separate from the example. Exclude example-only files, settings, registration and endpoint wiring from generated output with narrowly scoped, verified generator rules; keep the reusable agent foundation. Document the example and operational guidance outside automated schema mapping.

## Design and Execution Order

1. Validate request and feature options before reads. Resolve the authenticated identity and compose tenant, then role, then owner access constraints, all currently pass-through; apply structured filters within that boundary. Add no claims or authorization models.
2. Read one stable snapshot of projected authorized matching fields through a cancellation-aware async cursor. Calculate exact counts, dates, daily UTC buckets and normalized duplicate groups while maintaining bounded newest-first return and AI samples. Use one read view for a report so concurrent changes cannot make its metrics and samples disagree; do not silently substitute separate inconsistent queries.
3. If narrative is off, return immediately without guidance I/O or agent creation. Otherwise load approved guidance safely, build separately typed trusted instructions and untrusted serialized data, and call the selected provider at most once without fallback or tools. Map configuration/provider/timeout failure to a sanitized 503; preserve caller cancellation.
4. Bind and validate feature limits and guidance configuration at startup, without changing existing global provider startup rules. A live host with the feature narrative enabled but an unavailable or unconfigured provider returns 503 for narrative requests, while deterministic requests remain available. Existing invalid globally enabled provider configuration still fails startup as before.
5. Add reference documentation and precise generator exclusions including any registration/configuration edits. Verify generated output contains no example and builds without dangling references.

The existing generic repository lacks cancellation and snapshot APIs, and its `ListAsync` materializes all results; the feature-specific reader must not pretend those guarantees already exist. For MongoDB, implement a supported stable snapshot/session read and verify deployment prerequisites; if snapshot reads are unavailable, fail safely rather than reporting inconsistent exact results.

## Complexity Tracking

No constitutional violations. A feature-specific read adapter, segmented prompt capability and generator exclusion are necessary to satisfy cancellation/consistency, instruction isolation and reference-only boundaries without changing existing CRUD behavior.
