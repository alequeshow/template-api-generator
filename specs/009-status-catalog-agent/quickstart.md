# Quickstart: Validate Status Catalog Analytics

This guide describes validation after implementation; the endpoint does not exist at planning time. Run from the repository root with a .NET SDK capable of targeting .NET 10, Python 3, a MongoDB deployment supporting snapshot reads, and the repository's existing external MongoDB and JWT configuration. The repository's default Docker Compose MongoDB is standalone and does not provide the required snapshot deployment; use a separately configured replica set for this feature. Never put real credentials in commands, source, logs or captured evidence. Use the existing authentication flow to obtain a short-lived bearer token in a private environment variable.

## Automated checks

```sh
dotnet test --project tests/Template.Application.Tests/Template.Application.Tests.csproj
dotnet test --project tests/Template.Api.Tests/Template.Api.Tests.csproj
dotnet test --project tests/Template.Ai.Tests/Template.Ai.Tests.csproj
python3 -m unittest discover -s tests -p test_generate_base.py
```

Focused tests should seed an authorized set with mixed-case/whitespace values, missing descriptions, UTC day boundaries, identical timestamps and more records than both caps. Independently calculate totals, dates, duplicate groups and newest-first identifiers; compare the complete result, including empty and invalid cases. Assert access predicates compose tenant → role → owner before aggregation and that hidden rows never reach metrics or model input. Test unauthenticated access, read-only behavior, prompt role separation, zero/one calls, no fallback on failure, sanitized 503, timeout versus caller cancellation, and all guidance path/size/opt-in/reload boundaries. Run existing Status, authentication and agent-foundation regression tests as part of these projects.

## Manual deterministic scenario

Start the API using the documented local setup and seed statuses in a disposable MongoDB database. Leave narrative disabled. Send an authenticated request to the contract in [status-catalog-analysis.md](./contracts/status-catalog-analysis.md), for example with `includeRecords` true and `recordLimit` 2. Compare the returned exact totals and groups against the full authorized seed, not just the two returned records; verify ordered records, `recordsTruncated`, `DeterministicOnly`, null narrative and a safe notice. Repeat with keyword, missing-description and UTC date filters, an empty result, an invalid range, and without authentication. Expect respectively filtered exact results, zero metrics, 400 without reads, and 401 without data.

## Narrative and guidance

Use the automated controlled provider for repeatable call-count, isolation, error and cancellation checks. For an optional live check only, configure the existing provider credentials externally, enable this feature's narrative, and repeat with `includeNarrative: true`. Expect one grounded narrative, unchanged exact metrics and at most one model request. A simulated provider failure must produce sanitized 503, not a deterministic success. Record a live check as skipped if credentials or account access are unavailable.

Enable guidance for an approved feature scope with bounded sizes, then update an approved deployed `.md` file and repeat without rebuilding: the next controlled request must include the updated guidance. Disabled discovery must perform no file reads. Verify unapproved scopes, traversal, links and oversized files are rejected safely and do not expose paths.

## Generated-solution exclusion

Run the repository's generator checks, then generate a disposable backend solution using the documented `python -m scripts.generate_base --solution-name ... --no-frontend` invocation. Inspect generated files and registration/configuration for absence of the Status analytics example while the reusable agent foundation remains, then build the generated solution and run its applicable tests. Use a fresh non-existing output destination and remove only the explicitly created disposable output after inspection. Confirm generator behavior and existing CRUD/authentication remain unchanged.
