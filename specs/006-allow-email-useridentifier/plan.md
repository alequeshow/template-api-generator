# Implementation Plan: Allow Email Addresses as User Identifiers

**Branch**: `006-allow-email-useridentifier` | **Date**: 2026-12-16 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/006-allow-email-useridentifier/spec.md`

## Summary

Extend `Template.Model.ValueObjects.UserIdentifier` so it accepts either the existing 1–100-character ASCII alphanumeric form or a value accepted by the existing `Email` value-object rules and 254-character limit. Preserve lowercase normalization and all existing registration, uniqueness, update, database, and API contract behavior. Focus verification on domain validation boundaries and registration workflow handling.

## Technical Context

**Language/Version**: C# / .NET 10.0

**Primary Dependencies**: .NET SDK 10.0, xUnit, Moq, ASP.NET Core shared framework

**Storage**: No changes; MongoDB-backed user storage remains unchanged

**Testing**: xUnit tests in `tests/Template.Application.Tests`, with focused value-object coverage

**Target Platform**: Backend API server

**Project Type**: ASP.NET Core backend / .NET domain library

**Performance Goals**: Validation is synchronous and proportional to identifier string length; no new performance target

**Constraints**: Preserve the existing registration DTO and MongoDB document shape; preserve alphanumeric and case-normalization behavior; reuse the existing email acceptance implementation

**Scale/Scope**: Small validation change in `Template.Model`, focused tests, and generated planning artifacts

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

**Scope**: `backend`

- **I. Layered Architecture and Contracts**: PASS. The change remains in the domain value object consumed by model validation and application registration; no DTO or persistence representation changes.
- **II. Generator Integrity**: PASS. Existing template structure and generated-solution boundaries remain unchanged.
- **III. Authentication and Security**: PASS. Input validation is broadened only for account identifiers; password hashing and token behavior are unaffected.
- **IV. External Integration Boundaries**: PASS. No external integration or configuration changes.
- **V. Evidence-Based Verification**: PASS. Focused acceptance and boundary tests are part of the design.

**Post-Phase 1 re-check**: PASS. The design reuses the existing domain email rules, leaves API and persistence contracts unchanged, and defines focused tests for both allowed identifier forms and rejected boundary cases.

## Project Structure

### Documentation (this feature)

```text
specs/006-allow-email-useridentifier/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── registration.md
└── spec.md
```

### Source Code (repository root)

```text
src/
├── Template.Model/
│   └── ValueObjects/
│       ├── Email.cs
│       └── UserIdentifier.cs
├── Template.Model/Interfaces/Validators/
│   └── UserModelValidator.cs
└── Template.Application/Security/
    └── UserRegistrationService.cs

tests/
└── Template.Application.Tests/
    └── Validators/
        └── UserValidatorTests.cs
```

**Structure Decision**: Keep the change in `Template.Model.ValueObjects.UserIdentifier`; reuse `Email.IsValid` and existing model/application validation. No source project or API contract structure changes are required.

## Complexity Tracking

No constitution violations or added architectural complexity.
