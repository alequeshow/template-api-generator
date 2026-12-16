# Tasks: Allow Email Addresses as User Identifiers

**Input**: Design documents from `/specs/006-allow-email-useridentifier/`

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Test tasks are included because FR-006 and SC-001 through SC-003 require validation outcomes to be verified.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1)
- Include exact file paths in descriptions

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the baseline for the focused backend change

- [X] T001 Restore dependencies and establish a passing baseline with `dotnet test ApiGenerator.sln` at the repository root
- [X] T002 Review the existing domain and registration boundaries in `src/Template.Model/ValueObjects/UserIdentifier.cs`, `src/Template.Model/ValueObjects/Email.cs`, `src/Template.Model/Interfaces/Validators/UserModelValidator.cs`, and `specs/006-allow-email-useridentifier/contracts/registration.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Confirm existing behavior that every implementation task must preserve

**CRITICAL**: No user story work should change validation behavior until this phase is complete

- [X] T003 Run the existing focused validator suite with `dotnet test tests/Template.Application.Tests/Template.Application.Tests.csproj --filter "FullyQualifiedName~UserValidatorTests"` and confirm the baseline behavior passes

**Checkpoint**: Existing alphanumeric validation, normalization, uniqueness, and registration behavior is established

---

## Phase 3: User Story 1 - Register with an email identifier (Priority: P1) MVP

**Goal**: Accept valid email identifiers while preserving existing alphanumeric identifiers, lowercase normalization, uniqueness, update, and registration contracts

**Independent Test**: Run focused UserIdentifier and UserValidator coverage, then verify valid alphanumeric values, valid emails, malformed values, 254-character boundaries, lowercase normalization, and unchanged registration validation

### Tests for User Story 1

> **NOTE: Write these tests first and confirm they fail before implementation**

- [X] T004 [P] [US1] Add value-object boundary tests in `tests/Template.Application.Tests/Validators/UserIdentifierTests.cs` for 1-character and 100-character alphanumeric identifiers, valid email identifiers, whitespace-only values, unsupported punctuation, 254-character email boundaries, 101-character alphanumeric values, and lowercase normalization
- [X] T005 [P] [US1] Add add-registration coverage for a valid email `UserIdentifier` in `tests/Template.Application.Tests/Validators/UserValidatorTests.cs`
- [X] T006 [US1] Add update-registration coverage confirming an email identifier retains the existing unchanged-ID and duplicate-handling behavior in `tests/Template.Application.Tests/Validators/UserValidatorTests.cs`

### Implementation for User Story 1

- [X] T007 [US1] Update `UserIdentifier.IsValid` in `src/Template.Model/ValueObjects/UserIdentifier.cs` to accept a value when it matches the existing 1–100 ASCII alphanumeric regex or when `Email.IsValid(new Email(userId.Identifier))` succeeds
- [X] T008 [US1] Update `UserIdentifier.ValidationMessage` in `src/Template.Model/ValueObjects/UserIdentifier.cs` to state that an identifier must be 1–100 ASCII letters/digits or a valid email address no longer than 254 characters
- [X] T009 [US1] Preserve unchanged add/update model-validation behavior in `src/Template.Model/Interfaces/Validators/UserModelValidator.cs` by relying on the updated `UserIdentifier.IsValid` result and existing uniqueness/error paths
- [X] T010 [US1] Run `dotnet test tests/Template.Application.Tests/Template.Application.Tests.csproj --filter "FullyQualifiedName~UserIdentifierTests|FullyQualifiedName~UserValidatorTests"` and confirm the focused acceptance and boundary tests pass

**Checkpoint**: User Story 1 is fully functional and testable independently with no registration contract or persistence changes

---

## Phase N: Polish & Cross-Cutting Concerns

**Purpose**: Complete focused verification and confirm compatibility

- [X] T011 [P] Verify the registration contract remains unchanged in `specs/006-allow-email-useridentifier/contracts/registration.md` and no MongoDB/document shape changes are present
- [X] T012 Run the quickstart validation from `specs/006-allow-email-useridentifier/quickstart.md`
- [X] T013 Run `dotnet test ApiGenerator.sln` and confirm the complete backend solution passes

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user story work
- **User Story 1 (Phase 3)**: Depends on Foundational completion
- **Polish (Final Phase)**: Depends on User Story 1 completion

### User Story Dependencies

- **User Story 1 (P1)**: Can start after Foundational completion; no dependencies on other stories

### Within Each User Story

- Tests must be written and confirmed failing before implementation
- Value-object implementation and validation-message updates precede focused test verification
- Existing validator orchestration remains intact; uniqueness and update checks must not change
- Story complete before moving to the polish phase

---

## Parallel Opportunities

- `T004` and `T005` can run in parallel because they edit separate test files
- `T007` and `T008` touch the same source file and must execute sequentially
- `T011` can run alongside the quickstart verification after the implementation is complete

## Parallel Example: User Story 1

```text
Task: "Add value-object boundary tests in tests/Template.Application.Tests/Validators/UserIdentifierTests.cs"
Task: "Add add-registration coverage for a valid email UserIdentifier in tests/Template.Application.Tests/Validators/UserValidatorTests.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational
3. Complete Phase 3: User Story 1
4. **STOP and VALIDATE**: Run focused UserIdentifier and UserValidator tests independently
5. Complete the contract and full-solution verification in the polish phase

### Incremental Delivery

1. Establish the baseline and confirm existing behavior
2. Add failing acceptance and boundary tests
3. Reuse `Email.IsValid` in `UserIdentifier.IsValid`
4. Verify add/update registration behavior remains unchanged
5. Run the focused and full backend suites

---

## Notes

- [P] tasks = different files, no dependencies
- [US1] maps to the only feature user story
- Each task uses an exact repository-relative file path
- Tests follow FR-006 and SC-001 through SC-003
- No database migration or registration request/response contract changes are permitted
- Stop at each checkpoint to validate the story independently
