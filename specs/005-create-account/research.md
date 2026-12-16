# Research: Create Account

## Decisions

### Registration transport

- **Decision**: The browser submits registration through a new anonymous `POST /api/bff/auth/register` route, which forwards the existing registration DTO to backend `POST /auth/register`. Require the existing double-submit CSRF validation on the BFF route. Forward backend status/body and report transport or unreadable-response failures as an understandable error; do not set access or refresh cookies.
- **Rationale**: The frontend constitution requires retaining the BFF and CSRF boundaries. Existing `shared/auth/client.ts`, `shared/bff/endpoints.ts`, `app/api/bff/auth/*`, and `src/shared/bff/server/cookies.ts` provide the established client, endpoint, and server-side patterns.
- **Alternatives considered**: Calling the backend directly from the browser would bypass the established BFF boundary. Reusing the login endpoint would create an authenticated session, contrary to the requirements.

### Form validation and state

- **Decision**: Use React Hook Form with Zod, consistent with the existing login form. Trim the full name, split at the first whitespace boundary, join the remaining nonempty parts as last name, then validate each part against the existing `PersonName` constraints. Validate email format and the 254-character maximum; require an eight-character password and matching confirmation. Revalidate confirmation when either password changes.
- **Rationale**: The installed form dependencies support schema-based field feedback; repository `PersonName` rules permit letters, whitespace, apostrophes, and hyphens up to 100 characters per name part. Existing backend `Email` rules require a valid address no longer than 254 characters. Backend validation remains authoritative.
- **Alternatives considered**: A second independent validation system or additional password-strength rules would duplicate behavior or exceed the specification.

### Authentication presentation and notifications

- **Decision**: Add the create-account view within the existing auth feature and keep login and registration presentations consistent with the local MonsterAdmin reference. Align both pages to the referenced right-side desktop panel and responsive behavior; use the specified `public/backgrounds/waves-stars.jpeg` on both pages. Use the shared modal for registration failures and the shared top-right toast for success after navigation to login. Enqueue the toast before client-side navigation; preserve form values, including both passwords, when an error modal is dismissed.
- **Rationale**: The local MonsterAdmin reference `src/Template.Frontend/Template.MonsterAdmin/template/horizontal/pages-login-2.html` establishes the authentication-layout baseline. Existing React auth and shared `Modal`/`Toast` components supply accessible presentation primitives. The current React auth card is centered and uses a theme background, so the scoped layout and background need to be updated together to satisfy the constitution and FR-003. The global ToastProvider remains mounted across client-side navigation.
- **Alternatives considered**: A competing modal/toast implementation or changing the specified background to the MonsterAdmin reference asset would conflict with shared UI or explicit feature requirements. Updating only registration while leaving login's auth presentation different would violate consistency and reference parity.
- **Visual validation**: Capture and compare at 1440×900, 1024×768, and 390×844; document only legitimate dynamic masks and meet the local 2% comparable-pixel threshold. No visual parity result is claimed by this planning artifact.

### Backend compatibility release dependency

- **Decision**: Keep `UserIdentifier` equal to the submitted email, as required, and do not alter the backend in this frontend-scoped feature. Treat backend acceptance of email-shaped identifiers as a prerequisite to claiming successful end-to-end registration.
- **Rationale**: `Template.Model.ValueObjects.UserIdentifier` validates with `^[a-zA-Z0-9]{1,100}$`, so a valid email containing `@` is rejected. The spec expressly prohibits backend changes and identifies the incompatibility. `POST /auth/register` otherwise accepts the required `UserRegistrationRequest` fields.
- **Alternatives considered**: Sending a different username would violate the specified request contract; changing backend validation or the DTO is outside this scope. Therefore no compliant frontend-only workaround exists.

## Repository Evidence

- Frontend stack and available scripts: `src/Template.Frontend/Template.Frontend.React/package.json`; test and screenshot guidance: `src/Template.Frontend/Template.Frontend.React/README.md`.
- Existing login form/schema and auth mutation: `src/Template.Frontend/Template.Frontend.React/src/features/auth/components/LoginForm.tsx`, `src/features/auth/loginFormSchema.ts`, and `src/features/auth/hooks/useSession.ts`.
- Existing auth layout, ToastProvider, and shared UI: `src/Template.Frontend/Template.Frontend.React/src/modules/smartadmin/smartadmin.css`, `app/providers.tsx`, `src/shared/ui/Modal.tsx`, and `src/shared/ui/Toast.tsx`.
- Existing BFF and CSRF patterns: `src/Template.Frontend/Template.Frontend.React/app/api/bff/auth/login/route.ts`, `app/api/bff/auth/logout/route.ts`, and `src/shared/bff/server/cookies.ts`.
- Request DTO and endpoint outcomes: `src/Template.Contract/Authentication/UserRegistrationRequest.cs` and `src/Template.Api/Extensions/EndpointMappers/AuthenticationMapper.cs`.
- Validation incompatibility: `src/Template.Model/ValueObjects/UserIdentifier.cs`, `PersonName.cs`, and `Email.cs`.
