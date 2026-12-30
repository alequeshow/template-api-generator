# Data Model: Status Catalog Analytics

No persistent entities or migrations are added. Existing `Template.Model.Status` supplies string `Id`, required `Value`, nullable `Description`, and `TimeStamp`. Normalize timestamps to UTC before filtering, ordering and bucketing; interpret legacy unspecified timestamps as UTC, convert local timestamps to UTC, and test this consistently with Mongo UTC storage.

## Analysis request and filters

`StatusAnalysisRequest` contains `filters`, `includeRecords`, `recordLimit`, `includeNarrative`, and optional `question`; see the [HTTP contract](./contracts/status-catalog-analysis.md) for types, defaults and validation. Filters are a trimmed optional keyword, optional missing-description predicate, and inclusive UTC start/end. Empty or whitespace-only descriptions are missing. Keyword searches value and description using ordinal case-insensitive substring matching.

## Access context and policy

The authenticated principal is the request context. An ordered access-policy abstraction composes tenant, role, then owner predicates, intersecting rather than replacing earlier restrictions. Current predicates are pass-through and add no new claims. The reader receives the composed boundary before user filters; hidden records never enter aggregation or prompt data.

## Analytics and records

`StatusAnalyticsSummary` has total, described and missing counts; nullable earliest/latest UTC timestamps; nonempty daily UTC buckets `(date, count)` in ascending date order; and duplicate groups `(normalizedValue, count)` for counts greater than one, sorted ordinally by normalized value. Normalize group keys with trim and invariant uppercase, then ordinal equality; preserve even an empty normalized value if present in legacy records. Counts use 64-bit integers.

Returned records contain `id`, `value`, nullable `description` and UTC `timestamp`; they are sorted descending by timestamp, then ascending by ordinal identifier. Both requested records and the AI sample use the same ordering independently. Metrics always include every authorized match. Empty input yields zero counts, null bounds and empty collections.

## Report and transient narrative input

`StatusCatalogReport` contains mode, applied filters, summary, optional records, narrative, notice, and separate record/sample truncation indicators. An omitted records request has `records: null` and `recordsTruncated: false`; a non-narrative request has `aiSampleTruncated: null` because no sample was used. Narrative data is an ephemeral, separately serialized untrusted payload of metrics, bounded records and optional question. Approved guidance is trusted instruction material, never mixed with catalog text.

States: validation failure → 400; authorized deterministic success → `DeterministicOnly`; authorized narrative success → `AiEnriched`; provider/configuration/timeout failure → 503; caller cancellation → cancellation, not a report. No state persists across requests.

## Guidance configuration

Per-agent options identify an approved root, allowed scopes, optional relative file names, allowed `.md` type, maximum bytes per file and total bytes, and opt-in flag. Discovery defaults off. Reject invalid paths, symlinks, unapproved scopes and oversized files without reporting path content; avoid partial or silently truncated guidance. Read fresh for each AI request, in deterministic path order.
