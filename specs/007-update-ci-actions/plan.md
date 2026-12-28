# Implementation Plan: Remove CI Node.js Deprecation Warnings

**Branch**: `007-update-ci-actions` | **Date**: 2026-12-28 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/007-update-ci-actions/spec.md`

## Summary

Update only the GitHub Actions references implicated by the CI Node.js 20 deprecation warnings in `.github/workflows/ci.yml`. The action invocations use releases whose `action.yml` manifests declare Node.js 24: `actions/checkout` v7, `actions/setup-node` v7, `actions/setup-dotnet` v6, `actions/upload-artifact` v7, and `dorny/paths-filter` v4. Existing inputs and workflow logic remain unchanged so path selection, backend and frontend build, test, coverage, and artifact behavior are preserved.

## Technical Context

**Language/Version**: YAML workflows; Node.js 22 configured for frontend application builds; .NET 10 configured for backend builds

**Primary Dependencies**: GitHub Actions: checkout, setup-node, setup-dotnet, upload-artifact, paths-filter

**Storage**: N/A (workflow artifacts remain in GitHub Actions)

**Testing**: Existing frontend `npm run test:coverage` and backend `dotnet test` with coverage validation

**Target Platform**: GitHub-hosted `ubuntu-latest` runners

**Project Type**: Repository CI configuration

**Performance Goals**: No material increase; preserve existing workflow time and artifact outputs

**Constraints**: Update only the named action references; preserve triggers, permissions, filter patterns, job selection and dependencies, inputs, coverage thresholds, and artifact names. Validate paths-filter on a pull request because the step is skipped on pushes.

**Scale/Scope**: One `.github/workflows/ci.yml` file affecting the changes, frontend, and backend jobs

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Repository scope is active (`.specify/memory/constitutions/repository.md`).

- **Generator Integrity**: Pass. The change modifies repository CI only and does not alter generated-solution structure or generator behavior.
- **Architecture and Contracts**: Pass. No application architecture, public API, or DTO contracts are changed.
- **Authentication and Security Boundaries**: Pass. No authentication or secret-handling behavior is changed.
- **Accessible, Consistent UI**: Pass/not applicable. The change does not affect UI.
- **Evidence-Based Verification**: Pass. The plan adds workflow-level acceptance evidence and retains existing focused CI checks.

No constitution exceptions are required.

### Post-Design Re-evaluation

Pass. Phase 1 confirms that the design remains limited to workflow action references, introduces no application or data-model changes, preserves existing CI inputs and artifact paths, and relies on the existing build/test verification surfaces.

## Project Structure

### Documentation (this feature)

```text
specs/007-update-ci-actions/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── tasks.md
```

`tasks.md` is not created by `/speckit-plan`.

### Source Code (repository root)

```text
.github/
└── workflows/
    └── ci.yml
```

**Structure Decision**: Keep the implementation as a repository CI configuration change. No source or test project structure changes are required.

## Complexity Tracking

No constitution violations or complexity exceptions.
