# Implementation Plan: Create Account

**Branch**: `005-create-account` | **Date**: 2026-12-11 | **Spec**: `specs/005-create-account/spec.md`

## Summary

Add an anonymous account-creation flow to the existing Next.js authentication experience. Validate and split the visitor's name in the React form, submit the existing registration DTO through a CSRF-protected Next.js BFF route, then return to login with a success toast without creating a session. Keep both auth pages visually consistent with the local MonsterAdmin login reference, including its right-side desktop panel and responsive behavior, while using the specified waves-and-stars background. The current backend rejects email-shaped `UserIdentifier` values; successful end-to-end registration remains gated on separate backend compatibility work and is not solved by this frontend plan.

## Technical Context

**Language/Version**: TypeScript 5, React 19

**Primary Dependencies**: Next.js 16 App Router, React Hook Form 7, Zod 4 with `@hookform/resolvers`, TanStack Query 5

**Storage**: None; account creation is submitted to the existing registration service. Do not retain credentials in browser storage.

**Testing**: Vitest, Testing Library, Playwright; frontend scripts include lint, typecheck, unit tests, e2e tests, build, and format checks. Cover registration success and failure with synthetic-credential storage/logging tests and a registration-path review; mocked journeys do not establish real-service compatibility.

**Target Platform**: Next.js web application and supported desktop/mobile browsers

**Project Type**: Frontend web application with a server-side BFF

**Performance Goals**: One registration request per submission; disable repeat submission while pending.

**Constraints**: Frontend-only scope; preserve the BFF, CSRF, HTTP-only auth-cookie, and no-auto-login boundaries. Backend currently rejects email as `UserIdentifier`, so the success journey cannot pass against the current API.

**Scale/Scope**: One anonymous create-account page, one login-page registration link, shared auth-layout presentation, one BFF endpoint, and focused auth tests.

## Constitution Check

**Scope**: `frontend`, resolved from `specs/005-create-account/.scope`; governing constitution: `.specify/memory/constitutions/frontend.md`.

| Gate | Result | Evidence / condition |
|---|---|---|
| Secure BFF and authentication boundaries | PASS | Registration uses the Next.js BFF and CSRF validation; it forwards no tokens and sets no authentication cookies. Preserve existing login mutation, validation, return-path validation, and auth guard behavior. |
| Existing API/DTO behavior | PASS, conditional integration | Keep the existing `UserRegistrationRequest` and `/auth/register` contract unchanged. The backend's `UserIdentifier` validator accepts only 1–100 ASCII alphanumeric characters, which conflicts with the required email identifier. A separate backend compatibility change is a release prerequisite; this plan does not authorize or include it. |
| Frontend organization and server state | PASS | Use the existing auth feature, shared BFF client/endpoints, and TanStack Query patterns. |
| Accessible auth-layout parity | PENDING visual evidence | Evolve the auth presentation to the local MonsterAdmin login reference's right-side desktop panel and responsive behavior; retain accessible interactions and the specified waves-and-stars image. Capture deterministic reference and React screenshots at all three required viewports, compare with Playwright or an approved image-diff tool, and retain versioned approved local baselines and a fixture or manifest. Record documented dynamic masks and per-viewport results; more than 2% differing comparable pixels fails. Do not mask the component being evaluated or claim compliance if the intentional background and registration-field differences cannot be compared within the gate. Accessibility takes precedence over pixel parity. |
| Evidence-based verification | PASS | Focused form/BFF tests plus the documented frontend quality checks and responsive visual tests are specified in `quickstart.md`. |

**Pre-design gate**: The backend incompatibility is a known external release dependency, not an implicit frontend workaround. The frontend can be implemented with mocked tests, but release and a success acceptance claim require a real-service registration and manual sign-in check against a compatible backend. The comparison method for the intentionally different background and registration fields must also be resolved without bypassing the visual gate. The backend owner or tracking reference is not yet identified and must be recorded when known.

**Post-design gate**: Pending visual evidence and the external backend release prerequisite. No constitution exception or backend modification is proposed.

## Project Structure

### Documentation (this feature)

```text
specs/005-create-account/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── auth-register.openapi.yaml
└── tasks.md
```

### Source Code (repository root)

```text
src/Template.Frontend/Template.Frontend.React/
├── app/
│   ├── login/page.tsx
│   ├── register/page.tsx
│   └── api/bff/auth/register/route.ts
├── src/
│   ├── features/auth/
│   │   ├── components/
│   │   ├── hooks/
│   │   └── registrationFormSchema.ts
│   └── shared/auth/
│       ├── client.ts
│       ├── contracts.ts
│       └── ...
└── tests/
    ├── unit/features/auth/
    ├── unit/app/api/
    └── e2e/
```

**Structure Decision**: Keep presentation and form state in `features/auth`, share typed request/client primitives through `shared/auth`, and proxy the anonymous POST through `app/api/bff/auth/register/route.ts`. Keep new tests under the frontend's configured `tests/` tree.

## Complexity Tracking

No additional architectural layers or constitution exceptions are proposed. Visual compliance remains unverified, and backend compatibility is tracked as a release gate.
