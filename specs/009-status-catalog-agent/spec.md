# Feature Specification: Status Catalog Analytics Agent

**Feature Branch**: `[009-status-catalog-agent]`

**Created**: 2026-12-29

**Status**: Draft

**Input**: User description: "Read-only Status catalog agent that retrieves, filters, and performs deterministic analytics reports over Status records with at most one cost-optimized AI narrative call, unified response for AI-disabled deterministic mode vs. safe error on live AI failure, centralized rebuild-free opt-in skill guidance files controlled per agent feature, future-ready access-control boundaries ordered Tenant > Role > Owner (scope only), preserving existing behavior under the Open-Closed Principle, and kept strictly as a reference-application example outside automated schema-driven project generation."

## Clarifications

### Session 2026-12-30

- Q: When matching records exceed the retrieval limit, what should the report's totals and other metrics cover? → A: All authorized matching records; cap only returned records and AI samples.
- Q: If the selected AI provider fails, may the agent try another provider for the same analysis request? → A: Do not make a second model request; return a safe service-unavailable error if the first request fails.
- Q: How should the report group records into time buckets? → A: Daily UTC buckets, omitting days without matching records.
- Q: When the matching records exceed a return or AI sample limit, which records should be selected? → A: Newest first, with identifier as a tie-breaker.
- Q: Which status fields should the keyword filter search? → A: Search values and descriptions using case-insensitive substring matching, ignoring leading and trailing whitespace in the keyword.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Retrieve, Filter, and Analyze Status Records Deterministically (Priority: P1)

An authenticated user requests a read-only analysis of the status catalog—optionally applying structured filters (such as a keyword search, entries missing descriptions, or a date range)—and receives exact catalog metrics along with the matching status records (when requested), even when AI capabilities are turned off.

**Why this priority**: Accurate retrieval, filtering, and exact metrics deliver immediate standalone value, work reliably regardless of AI availability or budget, and form the trustworthy data foundation required before any AI-generated summary can run.

**Independent Test**: With AI narrative generation disabled (or narrative explicitly skipped), submit a catalog analysis request as an authenticated user against seeded status records and confirm the returned report contains exact metrics, matching filtered records, no narrative text, and a clear notice explaining why only deterministic results were returned.

**Acceptance Scenarios**:

1. **Given** an authenticated user and existing status records, **When** the user submits an unfiltered analysis request while AI is disabled, **Then** the system returns a successful unified report containing exact metrics for all accessible status records, no AI narrative, an execution indicator showing deterministic-only mode, and a safe notice stating that AI narrative generation is disabled.
2. **Given** an authenticated user and status records spanning multiple dates with some missing descriptions and duplicate values, **When** the user applies structured filters (keyword, missing-description filter, and/or date range), **Then** both the returned records and every computed metric reflect only the records matching those filters.
3. **Given** an authenticated user requests analysis while specifying that no narrative is needed, **When** AI is enabled, **Then** the system skips AI processing completely (zero AI requests) and returns the deterministic-only report.
4. **Given** an authenticated user requests analysis over an empty matching set, **When** the request completes, **Then** the system returns zero counts, no duplicate entries, empty record results, and no invented values.
5. **Given** an unauthenticated caller, **When** the caller requests status catalog analysis, **Then** access is denied without exposing any catalog records or metrics.
6. **Given** status values and descriptions containing mixed-case text across multiple UTC dates, **When** the user supplies a keyword with surrounding whitespace, **Then** matching uses the trimmed keyword against both fields without case sensitivity and the daily UTC buckets include only dates with matches.
7. **Given** matching records exceed the return limit and some have identical timestamps, **When** records are requested, **Then** the returned records are the newest first with timestamp ties ordered by ascending identifier, record truncation is indicated, and metrics still cover every authorized match.

---

### User Story 2 - Generate a Cost-Optimized Plain-Language Summary (Priority: P2)

When AI narrative generation is enabled and requested, an authenticated user receives the same unified report enriched with a concise, plain-language summary (and answer to an optional question) generated from the verified catalog metrics and bounded filtered records in at most a single AI request.

**Why this priority**: Adding a grounded narrative on top of exact metrics showcases practical, read-only agentic assistance while keeping token/credit consumption tightly bounded and predictable.

**Independent Test**: With AI narrative generation enabled and a controlled AI responder, submit an analysis request with an optional natural-language question; verify that exact metrics match the underlying records, the narrative reflects those metrics, and no more than one AI request is sent.

**Acceptance Scenarios**:

1. **Given** an authenticated user, AI enabled, and matching status records, **When** the user submits an analysis request with narrative enabled and an optional question, **Then** the system returns the unified report marked as AI-enriched containing exact metrics, requested records, and a plain-language narrative grounded strictly in the provided data using at most one AI request.
2. **Given** a large catalog exceeding configured response or prompt record limits, **When** the user requests an AI-enriched analysis, **Then** metrics cover all accessible matching records, the bounded sample contains the newest records with timestamp ties ordered by ascending identifier, and the report indicates when requested records or the AI sample were truncated.
3. **Given** an authenticated user submits a request containing instructions inside a status value, status description, or question attempting to alter records or override agent rules, **When** the system processes the request, **Then** no data is modified and stored catalog text and user questions remain isolated from agent guidance instructions.
4. **Given** AI is enabled, **When** the live AI provider fails or times out, or provider configuration cannot be completed, **Then** the system returns an explicit service-unavailable error with a safe, non-sensitive message and does not make a second model request or disguise the failure as a deterministic-only success.

---

### User Story 3 - Apply Opt-In, Centrally Managed Feature Guidance Files (Priority: P3)

An operator or developer places reusable guidance files ("skills") in a centralized feature-organized location so they can be updated without rebuilding the application, while each agent feature explicitly controls whether discovery is enabled, which scopes or guidance files it accepts, and the maximum amount of guidance content allowed.

**Why this priority**: Separates domain guidance from core logic and enables cost-safe, maintainable tuning of agent behavior without risking accidental prompt bloat or unintended cross-feature guidance leakage.

**Independent Test**: Confirm that guidance loading is off by default; enable it for the status catalog agent with approved scopes and size limits; update an approved guidance file without rebuilding and verify the updated guidance takes effect, while unapproved scopes, oversized files, and invalid paths are excluded or rejected safely.

**Acceptance Scenarios**:

1. **Given** a feature agent with guidance discovery disabled (the default), **When** an AI-enriched request runs, **Then** no external guidance files are loaded and no extra prompt budget is consumed.
2. **Given** guidance discovery is enabled for the status catalog feature with approved scopes, **When** an approved guidance file is updated in place without rebuilding the application, **Then** the next AI-enriched request incorporates the updated guidance without exposing guidance from unapproved features.
3. **Given** a guidance file exceeds the configured size limit or attempts to reference a location outside the approved guidance root, **When** discovery runs, **Then** the file is safely rejected or bounded without exposing internal paths or crashing unrelated features.

---

### User Story 4 - Preserve Access-Control Boundaries & Existing Behavior (Priority: P4)

Platform maintainers rely on the status catalog agent leaving existing status operations, authentication flows, and automated project generation untouched, while enforcing an access-filtering boundary ready to support future restrictions in strict priority order: tenant-based first, role-based second, and owner-based third.

**Why this priority**: Protects existing consumers and the template's role as a reliable starter while ensuring future multi-tenant or permission rules cannot leak restricted data through analytics or AI summaries.

**Independent Test**: Verify existing status management and authentication journeys behave unchanged; confirm unauthenticated callers are denied; confirm simulated restricted access policies filter records strictly before metrics calculation and before AI summarization.

**Acceptance Scenarios**:

1. **Given** a restricted access policy is applied for a requesting user, **When** the user requests status catalog analysis, **Then** filtering occurs before any metrics (totals, missing descriptions, date ranges, duplicates) are computed and before any data is included in the AI request, preventing inference about hidden records.
2. **Given** existing status and authentication operations are in use, **When** the status catalog agent is added, **Then** existing public behavior for status management and authentication remains unchanged.
3. **Given** a user uses automated schema-driven project generation, **When** generating a new domain solution, **Then** the status catalog agent is not automatically generated or inferred from arbitrary schemas; it remains documented solely as a reference-application example.

---

### Edge Cases

- **No matching records**: Metrics report zero counts, no earliest/latest dates, empty bucket breakdowns, and no duplicates; if AI is enabled, the summary clearly states no matching records were found rather than guessing.
- **Invalid filter ranges or oversized requests**: A start date later than an end date, overly long search text or question, or a requested record limit above configured maximums is rejected with a clear, safe validation error and triggers zero AI requests.
- **Duplicate detection sensitivity**: Values differing only by casing or surrounding whitespace are handled consistently according to defined matching rules so duplicate reporting is predictable.
- **Missing or whitespace-only descriptions**: Empty or whitespace-only descriptions are counted as missing descriptions.
- **Caller cancellation**: If the requesting user cancels mid-request, cancellation propagates immediately and is never converted into a synthetic deterministic-only success report.
- **AI enabled but unavailable vs. AI disabled**: AI disabled (intentionally turned off) yields a successful deterministic-only report; AI enabled with a runtime failure yields an explicit safe error.
- **Skills root misconfiguration or missing files**: When guidance discovery is disabled, missing guidance directories cause no error. When discovery is enabled and an invalid or escaping path is encountered, access outside the approved root is strictly refused.
- **Cross-user / cross-tenant safety**: Reports and AI summaries are never shared across different users or tenants.
- **Read-only guarantee**: Requests phrased as commands to create, update, or delete status records produce no data mutations.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST provide a read-only status catalog analysis capability that never creates, updates, or deletes status records or any other stored data.
- **FR-002**: The system MUST require an authenticated caller to access status catalog analysis and deny unauthenticated requests without disclosing catalog data or metrics.
- **FR-003**: The system MUST support structured filtering of status records—including optional keyword matching, filtering for missing descriptions, and optional start/end timestamp bounds—and reject invalid filter inputs before executing catalog reads or AI requests. Keyword matching MUST trim leading and trailing whitespace from the keyword and search status values and descriptions using case-insensitive substring matching.
- **FR-004**: The system MUST enforce configured upper bounds on records returned in the report and records supplied to AI. When either limit is exceeded, the system MUST select the newest matching records first, breaking timestamp ties by identifier in ascending order, and indicate in the report whether requested records or the AI sample were truncated. These limits MUST NOT reduce the set used to compute metrics.
- **FR-005**: The system MUST compute exact catalog metrics deterministically over all authorized matching records—including total matching records, records with descriptions, records missing descriptions, earliest and latest timestamps (when records exist), daily UTC time-bucket counts, and duplicate status value groups—without relying on AI for arithmetic. Time buckets MUST omit days with no matching records.
- **FR-006**: The system MUST return a single unified report structure for both AI-disabled and AI-enabled outcomes, containing an explicit execution mode indicator (`DeterministicOnly` or `AiEnriched`), the applied filter criteria, exact computed metrics, optional matching records, optional narrative text, and an optional safe notice.
- **FR-007**: When AI narrative generation is disabled or explicitly skipped by the caller, the system MUST return a successful deterministic-only report with zero AI requests, no narrative text, and a clear, non-sensitive notice.
- **FR-008**: When AI narrative generation is enabled and requested, the system MUST invoke the AI provider **at most once** per user request, MUST NOT enable autonomous multi-step tool calling, and MUST ground the prompt solely in the authorized pre-computed metrics, bounded record subset, approved guidance, and optional user question.
- **FR-009**: When AI narrative generation is enabled and requested but fails due to configuration failure, provider outage, or timeout, the system MUST return an explicit service-unavailable error with a sanitized, non-sensitive message and MUST NOT silently return a deterministic-only report or make a second model request.
- **FR-010**: The system MUST propagate caller cancellation without masking cancellation as a deterministic-only result or a provider outage.
- **FR-011**: The system MUST enforce prompt-safety boundaries by treating stored status values, descriptions, and user questions as untrusted data separated from system and guidance instructions.
- **FR-012**: The system MUST prevent sensitive internal details—including provider secrets, raw exception messages, stack traces, and internal file paths—from appearing in responses, notices, or diagnostic logs.
- **FR-013**: The system MUST support centrally organized, feature-scoped guidance files ("skills") that can be updated without rebuilding the application, with per-agent opt-in control defaulted to disabled.
- **FR-014**: When guidance discovery is enabled for an agent feature, the system MUST restrict loading strictly to approved scopes and optional named allowlists, enforce maximum guidance size limits to control prompt costs, accept only approved documentation file types, and prevent any access outside the approved guidance root directory.
- **FR-015**: The system MUST enforce an extensible access-filtering boundary *before* catalog analytics calculation and *before* AI prompt construction so hidden records cannot leak through counts, date ranges, duplicate lists, or narratives. The boundary MUST accommodate future restrictions in strict priority order: (1) tenant-based isolation as the mandatory outer boundary, (2) role-based permissions within the tenant, and (3) owner-based visibility within the tenant and role—while keeping current authenticated access behavior unchanged until those restriction models are introduced.
- **FR-016**: The system MUST preserve all existing status management and authentication behavior without altering existing public contracts or previously established workflows.
- **FR-017**: The status catalog agent MUST be scoped strictly as a documented reference-application example and MUST remain excluded from automated schema-driven project generation.

### Key Entities

- **Status Record**: An existing catalog entry representing a status item, characterized by an identifier, status value, optional description, and timestamp.
- **Status Filter Criteria**: Whitelisted, validated read-only filtering parameters supplied by the caller (optional keyword, missing-description flag, optional start/end timestamp bounds).
- **Status Analytics Summary**: Deterministic, exact metrics computed over all authorized filtered status records (total count, described vs. missing-description counts, earliest/latest timestamps, daily UTC time-bucket distribution, and duplicate value groups).
- **Status Catalog Report**: Unified result returned to the caller containing execution mode (`DeterministicOnly` or `AiEnriched`), applied filters, exact metrics, optional filtered records, optional AI narrative, separate truncation indicators for requested records and the AI sample, and optional safe notice.
- **Request User Context**: Caller identity envelope carrying authentication state and reserving future extensibility for tenant identifier, roles, and user identifier.
- **Guidance File ("Skill")**: Centrally stored, feature-scoped instructional document used only when explicitly opted into by an agent feature within configured scope, allowlist, and size boundaries.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of analysis requests execute zero data mutations against the status catalog or other stored records.
- **SC-002**: 100% of reported metric values (totals, missing descriptions, timestamp bounds, buckets, duplicates) match direct deterministic calculation over all authorized matching records, regardless of record return or AI sample limits.
- **SC-003**: 100% of AI-enriched requests make **at most 1** AI model request; 100% of AI-disabled or narrative-skipped requests make **0** AI model requests.
- **SC-004**: 100% of unauthenticated analysis requests are denied with zero disclosure of catalog records or metrics.
- **SC-005**: 100% of AI-disabled and AI-enabled success outcomes conform to the single unified report structure, while 100% of live AI provider failures (when AI is enabled) return an explicit sanitized error containing zero secrets or raw provider diagnostics.
- **SC-006**: 100% of requests with guidance discovery disabled load zero guidance files; when enabled, 100% of unauthorized scope, oversized, or out-of-root guidance file attempts are rejected without exposing internal paths.
- **SC-007**: An operator can modify an approved guidance file in the deployed output directory and see the change reflected on the next AI-enriched request without rebuilding the application.
- **SC-008**: 100% of existing status, authentication, and agent-foundation behaviors and security guarantees remain passing and unchanged.

## Assumptions

- Existing authentication remains the sole access gate in this version; tenant, role, and owner fields/claims are **not** introduced by this feature and remain future work constrained only by the access-policy boundary defined in FR-015.
- Duplicate status values are detected case-insensitively with leading/trailing whitespace trimmed; descriptions that are empty or whitespace-only count as missing.
- Free-text questions are optional and never translated into dynamic database queries or a separate AI call; all structured filtering is explicitly supplied by the caller.
- Default behavior for guidance discovery is **off** until explicitly enabled for a specific agent feature via external configuration.
- Time comparisons and daily timestamp bucketing use UTC consistently.
- Frontend user interface changes are out of scope for this backend specification; any UI work belongs in a separate frontend specification.
- Automated schema-driven project generation explicitly excludes this feature; it serves as a documented reference example demonstrating how domain-specific read-only agents integrate with the existing foundation.
- Provider selection remains governed by the existing agent foundation where compatible with the one-model-request limit; a failed model request MUST NOT trigger another model request.
