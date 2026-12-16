---
description: "Task list for the create-account feature"
---

# Tasks: Create Account

**Input**: Design documents from `specs/005-create-account/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/auth-register.openapi.yaml`, `quickstart.md`

**Tests**: Focused automated tests are included because the feature plan and quickstart specify frontend form, BFF, and end-to-end validation.

**Organization**: Tasks are grouped by user story so each story can be implemented and verified as an incremental delivery.

## Phase 1: Setup

**Purpose**: Project initialization and basic structure.

The existing Next.js frontend, test tooling, shared auth infrastructure, and required background asset are already present; no project initialization task is needed.

---

## Phase 2: Foundational

**Purpose**: Blocking prerequisites shared by all user stories.

The existing CSRF validation, BFF utilities, `ToastProvider`, error modal, and auth feature structure are reused. No new shared infrastructure is required before story work begins.

---

## Phase 3: User Story 1 - Create an account and sign in manually (Priority: P1) - MVP

**Goal**: Let a visitor submit valid account details through the CSRF-protected BFF, return to login with a success toast, and remain unauthenticated.

**Independent Test**: From login, follow the registration link, submit valid details against a compatible registration service, verify the request contract and login success toast, then confirm the visitor must sign in manually.

### Tests for User Story 1

- [X] T001 [P] [US1] Add BFF contract tests for CSRF rejection, registration forwarding, backend status/body handling, unavailable and unreadable responses, and absence of auth cookies in `src/Template.Frontend/Template.Frontend.React/tests/unit/app/api/auth-register.test.ts`
- [X] T002 [P] [US1] Add the mocked-service success journey, login link, single-request, login redirect, and unauthenticated-state assertions in `src/Template.Frontend/Template.Frontend.React/tests/e2e/create-account.spec.ts`

### Implementation for User Story 1

- [X] T003 [P] [US1] Define typed registration request and response contracts, including the required `userIdentifier`, `firstName`, `lastName`, `email`, and `password` fields, in `src/Template.Frontend/Template.Frontend.React/src/shared/auth/contracts.ts`
- [X] T004 [P] [US1] Add the `/api/bff/auth/register` endpoint constant in `src/Template.Frontend/Template.Frontend.React/src/shared/bff/endpoints.ts`
- [X] T005 [US1] Add the registration operation using the shared BFF client in `src/Template.Frontend/Template.Frontend.React/src/shared/auth/client.ts`
- [X] T006 [US1] Implement the anonymous CSRF-protected `POST /api/bff/auth/register` proxy, forwarding the existing DTO and backend status/body without setting authentication cookies, in `src/Template.Frontend/Template.Frontend.React/app/api/bff/auth/register/route.ts`
- [X] T007 [US1] Implement the registration mutation using the shared auth client and prevent concurrent submissions in `src/Template.Frontend/Template.Frontend.React/src/features/auth/hooks/useRegistration.ts`
- [X] T008 [P] [US1] Define the registration schema with these exact constraints: “Trim surrounding whitespace; require at least two nonempty words. First word becomes firstName; remaining words become lastName. Validate each part against the existing person-name rule: 1–100 characters, letters/whitespace/apostrophes/hyphens, and neither part blank.”; “Required valid email address, maximum 254 characters.”; “Required, minimum eight characters. No additional strength policy.”; and “Required and equal to password; revalidate when either password value changes.” in `src/Template.Frontend/Template.Frontend.React/src/features/auth/registrationFormSchema.ts`
- [X] T009 [US1] Build the registration form to submit the validated firstName, lastName, email, password, and email as userIdentifier (never confirmation), disable repeat submission, enqueue the shared success toast, and navigate to login without authenticating in `src/Template.Frontend/Template.Frontend.React/src/features/auth/components/CreateAccountForm.tsx`
- [X] T010 [US1] Add the create-account route rendering the registration form at `src/Template.Frontend/Template.Frontend.React/app/register/page.tsx`
- [X] T011 [P] [US1] Add “Don't have an account?” and the “Register here” link to the create-account route in `src/Template.Frontend/Template.Frontend.React/app/login/page.tsx`

**Checkpoint**: A visitor can reach the form from login and complete the success flow against a compatible service without receiving an authenticated session.

---

## Phase 4: User Story 2 - Correct invalid input (Priority: P1)

**Goal**: Show accessible field-level validation on blur, clear corrected errors immediately, and keep password confirmation synchronized with both password fields.

**Independent Test**: Exercise every field with invalid and valid values, blur invalid values, correct them without another blur, change either password, and submit invalid details; verify no registration request is sent for invalid input.

### Tests for User Story 2

- [X] T012 [P] [US2] Add field blur, immediate error clearing, name/email/password constraints, password-pair revalidation, and invalid-submit assertions in `src/Template.Frontend/Template.Frontend.React/tests/unit/features/auth/CreateAccountForm.test.tsx`

### Implementation for User Story 2

- [X] T013 [US2] Configure React Hook Form to report errors on blur, revalidate corrected fields on change, and revalidate confirmation when either password changes in `src/Template.Frontend/Template.Frontend.React/src/features/auth/components/CreateAccountForm.tsx`

**Checkpoint**: Invalid values are explained accessibly and corrected values become valid immediately without an unnecessary second blur.

---

## Phase 5: User Story 3 - Understand registration failures (Priority: P2)

**Goal**: Present registration failures in the existing error modal, keep the visitor on the form, and preserve all entered values when the modal is dismissed.

**Independent Test**: Simulate an existing-account conflict, another service rejection, an unavailable service, and an unreadable error response; dismiss the modal and verify the form values remain available and no success is reported.

### Tests for User Story 3

- [X] T014 [P] [US3] Add rejection, unavailable-service, unreadable-response, modal dismissal, and retained-field assertions in `src/Template.Frontend/Template.Frontend.React/tests/unit/features/auth/CreateAccountFailure.test.tsx`; verify safe fallback guidance explains the failure and suggests retrying later without exposing technical details, while meaningful safe backend messages remain available.

### Implementation for User Story 3

- [X] T015 [US3] Map service and transport failures to the existing error modal, preserve meaningful, safely presented backend rejection messages, keep the form mounted with all values including both passwords, and suppress success navigation/toasts on failure in `src/Template.Frontend/Template.Frontend.React/src/features/auth/components/CreateAccountForm.tsx`
- [X] T016 [US3] Return a safe, understandable 502 message explaining that registration could not be completed and suggesting a later retry for unavailable or unreadable registration responses; preserve readable backend error status/body in `src/Template.Frontend/Template.Frontend.React/app/api/bff/auth/register/route.ts`

**Checkpoint**: Each failure is visible, the visitor remains on the form, and dismissing the modal does not discard entered details.

---

## Phase 6: User Story 4 - Recognize the authentication experience (Priority: P2)

**Goal**: Make login and registration visually consistent, responsive, and accessible while using the specified waves-and-stars background on both pages.

**Independent Test**: Compare both pages at 1440×900, 1024×768, and 390×844, and operate form controls, errors, and notifications using a keyboard.

### Tests for User Story 4

- [X] T017 [P] [US4] Add responsive viewport, keyboard-navigation, and reference-to-React visual comparison coverage for login and registration in `src/Template.Frontend/Template.Frontend.React/tests/e2e/auth-layout.spec.ts`; create a versioned visual fixture or manifest under `src/Template.Frontend/Template.Frontend.React/tests/e2e/fixtures/` identifying the local reference, viewports, interaction states, approved baselines, and documented dynamic masks.

### Implementation for User Story 4

- [X] T018 [P] [US4] Create a reusable authentication layout with the MonsterAdmin reference's right-side desktop panel and accessible responsive structure in `src/Template.Frontend/Template.Frontend.React/src/features/auth/components/AuthLayout.tsx`
- [X] T019 [P] [US4] Style the shared authentication layout and apply `/backgrounds/waves-stars.jpeg` to both authentication pages in `src/Template.Frontend/Template.Frontend.React/src/modules/smartadmin/smartadmin.css`
- [X] T020 [US4] Use the shared authentication layout for the login page in `src/Template.Frontend/Template.Frontend.React/app/login/page.tsx`
- [X] T021 [US4] Use the shared authentication layout for the registration page and retain all four labeled fields in `src/Template.Frontend/Template.Frontend.React/app/register/page.tsx`

**Checkpoint**: Login and registration share the required presentation and background, remain usable at narrow widths, and preserve accessible interactions.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Complete visual and quality evidence across the feature without changing the frontend-only scope.

- [ ] T022 Capture deterministic local reference and React screenshots for both auth views at 1440×900, 1024×768, and 390×844; compare them using Playwright or an approved image-diff tool, retain approved local baselines versioned with the fixture, and record each differing-pixel percentage, pass/fail result, and documented dynamic mask in `specs/005-create-account/quickstart.md`. Fail above 2% differing comparable pixels at any viewport; never mask the component under evaluation or claim compliance if the specified background and registration fields cannot be compared within the gate.
- [X] T023 After the focused tests including T024 exist, run the focused form, BFF, security, and end-to-end commands plus lint, typecheck, full tests, e2e, and build; record exact commands, outcomes, unavailable checks, and the backend compatibility release prerequisite in `specs/005-create-account/quickstart.md`
- [X] T024 Add focused success and failure tests using synthetic credentials for browser storage and client logging in `src/Template.Frontend/Template.Frontend.React/tests/e2e/create-account-security.spec.ts`; review the registration path for password/token persistence or logging and record the evidence without credentials in `specs/005-create-account/quickstart.md`
- [ ] T025 Once the separately owned service accepts email-shaped identifiers, exercise real-service registration, verify the login redirect and unauthenticated state, and manually sign in with the created account; record the result and the external dependency owner or tracking reference when known in `specs/005-create-account/quickstart.md`. This is a release gate, not a prerequisite for mocked frontend implementation.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: Existing project setup is sufficient; no setup tasks block implementation.
- **Foundational (Phase 2)**: Existing shared infrastructure is sufficient; no new foundation tasks block implementation.
- **User Stories (Phases 3-6)**: User Story 1 establishes the route and form. User Story 2 refines field interaction on that form; User Story 3 adds and verifies failure retention; User Story 4 applies the shared presentation to both pages.
- **Polish (Phase 7)**: Depends on the desired user stories being complete.
- **Release**: T025 depends on external backend compatibility and must pass before release or claiming the real-service success journey passes; T023 runs after T024. The dependency owner or tracking reference must be recorded when known.

### User Story Dependencies

- **User Story 1 (P1)**: Starts immediately; no dependencies on other stories.
- **User Story 2 (P1)**: Depends on the registration form created by US1.
- **User Story 3 (P2)**: Depends on the registration mutation and form from US1 and the form behavior from US2.
- **User Story 4 (P2)**: Depends on the login and registration pages from US1.

### Within Each User Story

- Write focused tests before implementing the behavior they cover.
- Define shared contracts/endpoints before client and route integrations.
- Complete the mutation before wiring the registration form and route.
- Complete core form submission before adding detailed validation and failure interactions.
- Apply the shared layout before verifying responsive and keyboard behavior.

### Parallel Opportunities

- **US1**: T001, T002, T003, T004, and T008 touch separate files and can begin independently; T005 can proceed with these once its types and endpoint are available.
- **US2**: T012 can be prepared independently from implementation refinements in T013.
- **US3**: T014 can be authored independently from the form failure-handling change in T015.
- **US4**: T017, T018, and T019 use separate test/component/style files and can begin independently; page integration tasks T020 and T021 follow the layout work.
- Different stories are not fully parallel because US2–US4 extend pages or form behavior introduced by US1.

## Parallel Example: User Story 1

```text
Task: "Add BFF contract tests in tests/unit/app/api/auth-register.test.ts"
Task: "Add the mocked-service journey in tests/e2e/create-account.spec.ts"
Task: "Define request/response types in src/shared/auth/contracts.ts"
Task: "Add the endpoint constant in src/shared/bff/endpoints.ts"
Task: "Define registration validation in src/features/auth/registrationFormSchema.ts"
```

## Implementation Strategy

### MVP First (User Story 1)

1. Reuse the existing frontend project and auth infrastructure; no setup or foundation changes are required.
2. Complete User Story 1 and verify the registration request, CSRF-protected BFF proxy, login return, and unauthenticated outcome.
3. **Release gate**: The separately maintained backend must accept email-shaped `UserIdentifier` values and T025 must verify real-service registration and manual sign-in before release or claiming successful end-to-end registration. Mocked success is not sufficient.

### Incremental Delivery

1. Complete US1 to deliver the registration journey.
2. Complete US2 to deliver immediate, accessible correction of invalid inputs.
3. Complete US3 to deliver understandable failure handling with retained values.
4. Complete US4 to deliver consistent, responsive auth presentation.
5. Run the focused and project quality checks and record the evidence in `quickstart.md`.

## Notes

- Every task uses the required checklist format, a sequential ID, a repository-relative file path, and a story label only for user-story tasks.
- `[P]` marks work in separate files that can start without waiting for unfinished prerequisites; tasks modifying the same form or route remain sequential.
- The feature remains frontend-only. Backend support for email-shaped `UserIdentifier` values is an external release prerequisite, not an implementation task in this feature.
