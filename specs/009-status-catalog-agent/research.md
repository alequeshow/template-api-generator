# Research: Status Catalog Analytics Agent

## Deterministic scope and reads

**Decision**: Compose ordered access predicates before validated catalog filters and read the authorized matches once using a cancellation-aware stable snapshot; calculate exact metrics while retaining bounded newest-first samples.

**Rationale**: The generic `IRepository` and Mongo `ListAsync` expose neither cancellation nor a stable multi-read view and materialize the result. A dedicated reader avoids changes to existing CRUD and prevents totals, duplicates or samples from leaking restricted records or disagreeing during concurrent writes. The repository's `docker-compose.yml` runs a standalone MongoDB, so this snapshot design requires a compatible replica-set deployment; the existing local setup alone is not sufficient. Validation must exercise the actual deployment and fail safely if unavailable.

**Alternatives considered**: Reusing `StatusQueryHandler` loads everything without cancellation; separate count and sample queries risk inconsistent reports; applying authorization after aggregation leaks data.

## Filtering, metrics and bounds

**Decision**: Use UTC timestamps, inclusive bounds, ordinal case-insensitive substring matching on value and description, and ordinal case-insensitive trimmed value grouping. Keep all matching data in the aggregation, but bound returned records and AI samples independently. Defaults and validation are specified in the [contract](./contracts/status-catalog-analysis.md).

**Rationale**: Explicit comparison, ordering and boundary semantics make results reproducible; ordered samples satisfy the spec without turning the response cap into a metrics cap. Apply equivalent filtering semantics wherever executed, with Mongo integration tests for Unicode and whitespace behavior.

**Alternatives considered**: Database collation or regex alone may not match .NET ordinal semantics; capping the query before aggregation violates exactness. Filter in the reader or application as needed, but never before authorization.

## Narrative and isolation

**Decision**: Add a provider-neutral capability for distinct trusted instructions and untrusted data, implemented in the provider adapter with actual separate message roles where supported. Serialize values, descriptions and question as data; do not interpolate them into instruction content. If the provider cannot preserve this separation, fail the narrative safely rather than claiming isolation. Configure no tools and allow at most one model request, with no retry or provider fallback.

**Rationale**: `GitHubCopilotAgent` currently formats one string and `GitHubCopilotBackend` passes it to `RunAsync`; delimiters in a single string alone do not establish the specified instruction/data boundary. Installed Copilot SDK 1.0.34 documentation exposes `SystemMessageConfig`, providing a candidate for trusted session instructions separate from the user payload; verify actual runtime behavior with adapter tests and a live check where available. The existing factory supports optional pre-dispatch fallback, so the feature needs a no-fallback selection path. Model output remains untrusted and must not drive writes or queries. Prompt separation reduces injection exposure, but cannot guarantee model obedience.

**Alternatives considered**: Use the existing single-string formatter unchanged (insufficient role separation); let the model fetch records or calculate metrics (violates read-only/exactness); retry another provider (violates one-request rule).

## Configuration and failure behavior

**Decision**: Default feature narrative and guidance discovery off; validate new feature settings at startup. Disabled or skipped narrative never constructs an agent. When narrative is requested but unavailable, map a feature-specific safe failure to 503 and propagate request cancellation separately. Preserve the existing globally enabled provider's startup validation; a host that fails startup cannot serve HTTP responses.

**Rationale**: `Template.Ai` validates enabled provider options at startup and sanitizes provider exceptions, whereas `ApiHandler` otherwise returns raw exception messages for generic failures. Feature-specific handling must not regress existing configuration or expose internal details.

**Alternatives considered**: Treat provider failure as deterministic success (prohibited); alter global validation to make an invalid existing deployment start (compatibility regression).

## Guidance file discovery

**Decision**: Central root with per-feature opt-in, explicit approved scopes and optional file allowlist; accept only `.md` UTF-8 files within canonical root and approved scopes. Enforce per-file and total byte limits while reading, reject links/reparse points and traversal, re-check file handles against escape/race risks, reload each narrative request, and use safe diagnostics.

**Rationale**: Scope and size boundaries prevent cross-feature leakage and prompt bloat; reloading provides rebuild-free updates. Disabled discovery must do no file I/O. Use platform-supported safe handle-relative traversal or equivalent race-resistant checks; a plain string-prefix check is insufficient.

**Alternatives considered**: Recursive discovery of all files (leakage and cost); caching at startup (requires restart); trusting path normalization alone (symlink/race escape).

## Reference-only generator boundary

**Decision**: Isolate example files and narrowly remove example-only wiring/settings in `scripts/generate_base.py`; assert expected transformation anchors and fail generation if absent or ambiguous. Verify generated artifacts and build a generated solution, preserving reusable foundation code.

**Rationale**: The generator currently copies permitted `.cs` files from all backend project trees, so location or documentation alone does not exclude this example. Existing behavior and unrelated files must remain unchanged.

**Alternatives considered**: Rely on schema mapper cleanup or developer memory (not automatic exclusion); exclude all AI code (breaks the existing agent foundation).
