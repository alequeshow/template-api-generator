# HTTP Contract: Status Catalog Analysis

`POST /status/analysis` requires the existing bearer authentication policy. The operation is read-only despite using POST for structured input. It never mutates records or retains reports. Existing `/status` operations are unchanged.

## Request

JSON body (property names use existing ASP.NET camel-case serialization):

```json
{
  "filters": {
    "keyword": "open",
    "missingDescription": null,
    "startUtc": "2026-01-01T00:00:00Z",
    "endUtc": "2026-12-31T23:59:59Z"
  },
  "includeRecords": true,
  "recordLimit": 50,
  "includeNarrative": false,
  "question": null
}
```

All properties are optional; missing filters are unrestricted, missing `includeRecords` and `includeNarrative` are false, and omitted `recordLimit` defaults to 50. Default configured maximum return is 100; default maximum AI sample is 25. Operators may set positive maxima at startup; default record limit must not exceed its maximum. A supplied `recordLimit` must be positive and no greater than the configured maximum even if records are not requested. Keyword and question are limited to 256 and 2000 characters respectively after trimming; blank values become null. Timestamps require an explicit offset, are normalized to UTC, and both endpoints are inclusive; start after end is invalid. `missingDescription` true selects missing descriptions, false selects described records, null selects both. Reject invalid body, limits, dates or text with a safe 400 before catalog or AI access.

## Success: 200

```json
{
  "mode": "DeterministicOnly",
  "appliedFilters": { "keyword": null, "missingDescription": null, "startUtc": null, "endUtc": null },
  "summary": {
    "total": 0, "described": 0, "missingDescription": 0,
    "earliestUtc": null, "latestUtc": null,
    "dailyBuckets": [], "duplicateGroups": []
  },
  "records": [],
  "recordsTruncated": false,
  "aiSampleTruncated": null,
  "narrative": null,
  "notice": "AI narrative generation was not requested."
}
```

This example assumes `includeRecords: true`. `records` is null when not requested; otherwise it is an array of `{id, value, description, timestamp}`. Each bucket has `{date, count}` with ISO UTC calendar date; each duplicate group has `{normalizedValue, count}`. For `AiEnriched`, `narrative` is non-null, `notice` is null, and `aiSampleTruncated` is a boolean. For `DeterministicOnly`, narrative is null and notice safely distinguishes disabled versus explicitly skipped narrative. Return truncation is true only when requested records exceed the return limit; sample truncation is true only when matching records exceed the configured AI sample limit.

Metrics, filters and records follow [data-model.md](../data-model.md), including exact all-match metrics, UTC ordering, and tie-breaking. An enabled AI request with no matches may make one call and must not invent data.

## Errors and cancellation

- **400**: invalid input with safe validation details, before reads or provider calls.
- **401**: unauthenticated, without catalog data.
- **503**: enabled/requested narrative cannot be configured, times out or fails; generic safe message, no partial report, no second model request.
- Caller cancellation propagates to all reads, guidance and provider operations; it is not mapped to 503 or a successful report.

Never expose provider diagnostics, prompts, credentials, exception text, stack traces or filesystem paths in response or logs. A globally invalid existing provider configuration can prevent the host from starting; no HTTP response is possible in that state.
