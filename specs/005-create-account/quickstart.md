# Quickstart: Create Account

## Prerequisites

- Node.js and npm supported by the frontend project.
- Frontend dependencies restored in `src/Template.Frontend/Template.Frontend.React`.
- A running registration API configured using the frontend `.env.example` settings.
- **Release prerequisite:** the backend must accept the email address as `UserIdentifier`. The current `UserIdentifier` validator only permits alphanumeric characters, so the existing backend cannot currently pass the successful registration scenario. Resolve compatibility separately and complete the real-service check below before release or claiming the success journey passes. Owner or tracking reference: not yet identified; record it when known.

## Start the frontend

From the repository root in PowerShell:

```powershell
Set-Location 'src\Template.Frontend\Template.Frontend.React'
Copy-Item .env.example .env.local
# Set NEXT_PUBLIC_API_BASE_URL in .env.local to the intended API base URL.
npm ci
npm run dev
```

Open the login page, follow **Register here**, and use the register page at desktop and narrow viewport widths.

## Focused automated validation

Run from the frontend directory after implementing the focused tests:

```powershell
npm run test -- tests/unit/features/auth/CreateAccountForm.test.tsx
npm run test -- tests/unit/app/api/auth-register.test.ts
npm run test:e2e -- tests/e2e/create-account.spec.ts
npm run test:e2e -- tests/e2e/create-account-security.spec.ts
```

Expected outcomes: field validation and correction, password-confirmation revalidation, submission de-duplication, CSRF enforcement and BFF status forwarding pass; failure cases retain form values. Security tests use synthetic credentials and check browser storage and client logs on success and failure without recording credentials. Review the registration path for password/token persistence or logging and record the review outcome without credentials. A mocked success verifies frontend behavior, not real-service compatibility.

## Manual acceptance scenarios

1. Submit an invalid name, email, short password, and mismatched confirmation; each invalid field reports an associated error after blur, correction clears it immediately, and invalid submission sends no request.
2. With a compatible real backend, submit valid details and verify the forwarded request uses email for both `userIdentifier` and `email`, includes split names and password, and omits confirmation. A successful response enqueues one top-right toast before client-side navigation to login. Verify the visitor is still unauthenticated and no access/refresh token cookies were created, then manually sign in with the created account. Record the outcome without credentials. This check is required before release or claiming end-to-end success.
3. Simulate a conflict, other backend rejection, unavailable API, and unreadable error response. Each shows the existing error modal, remains on the form, reports no success, and retains the name, email, password, and confirmation after dismissal. Meaningful, safely presented backend messages remain available; the unavailable/unreadable fallback explains the failure and suggests a later retry without exposing technical details.
4. While a request is pending, attempt repeated submission and verify only one request is sent.
5. Operate the fields, submit control, modal, and toast with keyboard and assistive technology; verify focus, labels, error associations, dismissal, and narrow-screen usability.

## Visual and project checks

Use the local MonsterAdmin reference `src/Template.Frontend/Template.MonsterAdmin/template/horizontal/pages-login-2.html` and capture deterministic reference and React screenshots for both auth views at **1440×900**, **1024×768**, and **390×844**. Keep approved local baselines versioned with a fixture or manifest that records the reference, viewports, interaction states, and dynamic masks. Compare reference and React with Playwright or an approved image-diff tool; a React-only regression snapshot is not a reference comparison. Record the differing-pixel percentage and pass/fail outcome for each viewport and view. More than 2% differing comparable pixels fails.

Mask only documented dynamic regions, never the component being evaluated. Preserve the required background and registration fields; if their intentional differences cannot be compared within the gate, report the blocker and do not claim compliance. No comparison is performed by this planning guide.

Run the documented frontend quality gates from the frontend directory:

```powershell
npm run lint
npm run typecheck
npm run test
npm run test:e2e
npm run build
```

Expected outcome: all applicable checks pass. Record any unavailable checks and the backend compatibility prerequisite in the implementation/review evidence.

## Implementation evidence (2026-12-11)

### Frontend quality gates

- `npm run lint`: PASS
- `npm run typecheck`: PASS
- `npm run test`: PASS, 27 test files and 152 tests
- Focused create-account unit suite: PASS, 6 files and 32 tests
- Serial focused Playwright create-account suite: PASS, 5 tests across create-account, auth-layout, and security coverage
- `npm run test:e2e -- --workers=1`: 17/19 PASS; the two failures are existing dashboard chart visual screenshots at desktop and tablet whose element heights changed between stable captures (2800/2827 px and 2865/2919 px). The create-account and all other E2E coverage passed.
- `npm run build`: PASS

### Visual evidence status

The local MonsterAdmin reference page was inspected. No approved React-versus-reference auth baselines or reference screenshots were available, so no 2% differing-pixel result can be reported and MonsterAdmin auth compliance is not claimed. T017 and T022 remain incomplete until the reference comparison and approved baselines are available. A versioned manifest exists at `tests/e2e/fixtures/auth-layout.visual.json`; it records the reference, viewports, interaction states, threshold, and unavailable baselines.

### Security and backend compatibility

The browser security test used synthetic credentials and reviewed browser storage and client console output. No synthetic password was found in local storage, session storage, or console messages.

Real-service registration and manual sign-in remain unavailable in this frontend-only run. The current backend validator is known to reject email-shaped `UserIdentifier` values, and no external backend owner or tracking reference was provided. T025 remains a release gate.

### PR review follow-up verification

From `src/Template.Frontend/Template.Frontend.React`:

- `npm run test -- tests/unit/app/api/auth-register.test.ts tests/unit/features/auth/CreateAccountForm.test.tsx tests/unit/features/auth/registrationFormSchema.test.ts`: PASS, 3 files and 10 tests.
- `npm run test:e2e -- tests/e2e/create-account.spec.ts tests/e2e/auth-layout.spec.ts --workers=1`: PASS, 7 tests. The create-account flow passed without a pre-seeded CSRF cookie; the test observed the page-issued cookie and CSRF header.
- `npm run lint`: PASS.
- `npm run typecheck`: PASS.

These checks do not complete T017/T022: approved reference screenshots and a reference-to-React image comparison are still unavailable.
