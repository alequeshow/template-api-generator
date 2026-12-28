# Phase 0: Research

## Decision: Upgrade checkout to `actions/checkout@v7`

- **Rationale**: The v7 action manifest declares `using: node24`, removing the Node.js 20 runtime from every checkout invocation.
- **Alternatives considered**:
  - Keep `@v4`: rejected because it uses Node.js 20 and the runner warns that it is deprecated.
  - Pin `@v5` or `@v6`: rejected for this plan because v7 is the current release line and is Node.js 24-compatible.
- **Compatibility**: Checkout inputs used by this workflow are not explicit; the default checkout behavior remains unchanged.

## Decision: Upgrade setup-node to `actions/setup-node@v7`

- **Rationale**: The v7 action manifest declares `using: node24`, and the workflow's existing `node-version`, `cache`, and `cache-dependency-path` inputs remain supported.
- **Alternatives considered**:
  - Keep `@v4`: rejected because it uses Node.js 20.
  - Pin `@v5` or `@v6`: rejected because v7 is the current Node.js 24 release line.
- **Compatibility**: The workflow continues to install Node.js 22 for the application build; action runtime and application runtime are separate.

## Decision: Upgrade setup-dotnet to `actions/setup-dotnet@v6`

- **Rationale**: The v6 action manifest declares `using: node24`, and the existing `dotnet-version: 10.0.x` input remains supported.
- **Alternatives considered**:
  - Keep `@v4`: rejected because it uses Node.js 20.
  - Pin `@v5`: rejected because v6 is the current Node.js 24 release line.
- **Compatibility**: Existing restore, build, test, coverage, and tool-install behavior remains unchanged.

## Decision: Upgrade upload-artifact to `actions/upload-artifact@v7`

- **Rationale**: The v7 action manifest declares `using: node24`, and existing `name`, `path`, and `if-no-files-found` inputs remain supported.
- **Alternatives considered**:
  - Keep `@v4`: rejected because it uses Node.js 20.
  - Pin `@v5` or `@v6`: rejected because v7 is the current Node.js 24 release line.
- **Compatibility**: Frontend and backend artifact names and paths remain unchanged.

## Decision: Upgrade paths-filter to `dorny/paths-filter@v4`

- **Rationale**: The [v3 manifest](https://raw.githubusercontent.com/dorny/paths-filter/v3/action.yml) declares `node20`; the [v4 manifest](https://raw.githubusercontent.com/dorny/paths-filter/v4/action.yml) declares `node24`. The [v4.0.0 release](https://github.com/dorny/paths-filter/releases/tag/v4.0.0) identifies the runtime update.
- **Compatibility**: The v4 manifest retains the `filters` input and the `some` predicate default. The [upstream documentation](https://github.com/dorny/paths-filter) describes filter-name outputs and pull-request API-based classification with `pull-requests: read`. Preserve the existing filters, permissions, and output references.
- **Verification**: Exercise an actual pull request; the workflow skips this action on pushes to `main`.

## Validation Approach

The implementation should update all matching action references in `.github/workflows/ci.yml`, then prove the result by:

- Searching the workflow for every occurrence of the named actions and confirming no deprecated Node.js 20 major reference remains.
- Running repository CI gate validation scripts and local build/test commands where available.
- Running the changes, backend, and frontend jobs on a pull request in GitHub Actions and inspecting job annotations and logs for zero deprecation warnings for the five named action types.
