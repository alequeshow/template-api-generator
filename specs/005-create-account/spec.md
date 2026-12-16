# Feature Specification: Create Account

**Feature Branch**: Not specified

**Created**: 2026-12-10

**Status**: Draft — blocked on registration identifier compatibility

**Input**: Frontend self-service registration using the existing registration service and authentication layout.

## Clarifications

### Session 2026-12-11

- Q: After a registration error, should the password fields remain filled when the error message is dismissed? → A: Keep both password fields filled while the form remains open.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Create an account and sign in manually (Priority: P1)

An unauthenticated visitor follows the registration link on the login page, enters their name, email and matching passwords, and creates an account. They return to the login page with confirmation and sign in separately.

**Why this priority**: Account creation is the main outcome of the feature.

**Independent Test**: From the login page, register with valid details against a compatible registration service; verify the success notification and manually sign in with the new credentials.

**Acceptance Scenarios**:

1. **Given** the login page, **When** a visitor selects “Register here” after “Don't have an account?”, **Then** the create-account page opens.
2. **Given** a valid full name, email and matching passwords of at least eight characters, **When** the visitor submits, **Then** the registration request includes the first name, last name, email, password and email as the user identifier.
3. **Given** successful registration, **When** the response is received, **Then** the login page opens and a success toast appears at its top-right corner.
4. **Given** successful registration, **When** the visitor arrives at login, **Then** no authenticated session has been created and the visitor must sign in manually.

---

### User Story 2 - Correct invalid input (Priority: P1)

A visitor receives understandable field-level feedback when leaving an invalid field and can correct it before submission.

**Why this priority**: Clear validation prevents avoidable registration failures.

**Independent Test**: Enter invalid and valid values in each field, move focus away, and correct the values; verify feedback and submission behavior.

**Acceptance Scenarios**:

1. **Given** an invalid or empty field, **When** the visitor moves focus out of it, **Then** the field shows an error state and an associated explanation.
2. **Given** a field showing an error, **When** its value changes to a valid value, **Then** its error state and explanation are removed without another blur.
3. **Given** mismatched passwords, **When** either password changes, **Then** confirmation validity reflects the current pair and a resolved mismatch is cleared.
4. **Given** invalid fields, **When** the visitor submits, **Then** registration is not sent and the invalid fields show their errors.

---

### User Story 3 - Understand registration failures (Priority: P2)

A visitor whose registration fails sees the existing error modal and can correct the details or try again.

**Why this priority**: Backend failures must be visible without being confused with success.

**Independent Test**: Simulate an existing-account conflict and another registration failure; verify the modal appears and the visitor remains on the form.

**Acceptance Scenarios**:

1. **Given** a valid submission rejected by the registration service, **When** the response is received, **Then** the existing error modal shows the error and the visitor remains on the create-account page.
2. **Given** an unavailable service or an unreadable error response, **When** submission fails, **Then** the error modal explains that registration could not be completed, suggests trying again later without exposing technical details, and does not report success.
3. **Given** the error modal, **When** the visitor dismisses it, **Then** previously entered details, including both password fields, remain available for correction while the form remains open.

---

### User Story 4 - Recognize the authentication experience (Priority: P2)

A visitor sees a create-account page consistent with the login page, including the same background image and accessible interactions.

**Why this priority**: A consistent authentication experience helps users navigate confidently.

**Independent Test**: Compare both pages on desktop and a narrow viewport and navigate their controls using a keyboard.

**Acceptance Scenarios**:

1. **Given** either authentication page, **When** it is displayed, **Then** it uses the supplied waves-and-stars background image.
2. **Given** the create-account page, **When** compared with login, **Then** it follows the same authentication layout and disposition while presenting the four registration fields.
3. **Given** keyboard or assistive-technology use, **When** the visitor operates the form and notifications, **Then** controls, errors and modal interactions remain accessible.

### Edge Cases

- A name with fewer than two nonempty parts is invalid; surrounding whitespace is ignored and the first word becomes first name while the remaining words become last name.
- Each name part must contain no more than 100 characters and may use only letters, spaces, apostrophes and hyphens; names containing unsupported characters are invalid.
- An email must use a valid email format and must not exceed 254 characters. Email ownership verification is not performed.
- An eight-character password is accepted when confirmation matches; shorter or mismatched values are invalid. No additional password-strength rule is introduced.
- Editing the password after confirmation may introduce or resolve a mismatch; confirmation must be revalidated accordingly.
- Duplicate-account and other backend errors do not navigate to login or display a success toast.
- During an outstanding request, repeated submission must not create duplicate requests.
- The current backend rejects email-shaped user identifiers, so the success journey cannot work until the compatibility dependency below is resolved.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The login page MUST display “Don't have an account?” followed by a “Register here” link to the create-account page.
- **FR-002**: The create-account page MUST follow the login page's layout and disposition and provide labeled Name, E-mail, Password and Confirm Password fields.
- **FR-003**: Both pages MUST use the supplied waves-and-stars background image.
- **FR-004**: The system MUST split a trimmed name at the first word boundary, using the first word as first name and the remaining nonempty words as last name. Both name parts MUST contain 1–100 characters, use only letters, spaces, apostrophes and hyphens, and contain no unsupported characters.
- **FR-005**: The system MUST validate email as a required valid email address no longer than 254 characters, without email ownership or two-factor verification.
- **FR-006**: The password MUST contain at least eight characters, and the confirmation MUST match it; no additional strength rule is required.
- **FR-007**: On blur, each invalid field MUST show an error state and associated message; after a change makes it valid, the error state and message MUST clear immediately.
- **FR-008**: The system MUST re-evaluate password confirmation when either password field changes and MUST prevent submission while any required field is invalid.
- **FR-009**: The system MUST submit valid registration details once to the existing registration service, use the provided email as the account identifier, include the split name and password, and never send password confirmation.
- **FR-010**: While a registration request is pending, the system MUST prevent duplicate submissions.
- **FR-011**: On successful registration, the system MUST navigate to login and show a success toast at the top-right of the page; it MUST NOT automatically authenticate the visitor.
- **FR-012**: On every backend registration error, the system MUST display the existing error modal, remain on the form and avoid showing success. It MUST retain meaningful, safely presented backend rejection messages. For an unavailable service or unreadable error, it MUST explain that registration could not be completed, suggest trying again later and avoid exposing technical details; exact wording is not prescribed.
- **FR-013**: Dismissing an error modal MUST leave entered details, including both password fields, available for correction while the form remains open.
- **FR-014**: Labels, field errors, the toast and modal MUST be accessible to keyboard and assistive-technology users, and the pages MUST remain usable at narrow viewport widths.
- **FR-015**: The feature MUST preserve the existing frontend authentication security boundaries and MUST NOT store authentication tokens or passwords in browser storage or logs.

### Key Entities *(include if feature involves data)*

- **Registration details**: A visitor's name, email and password, with the name split into first and last names and the email also used as the user identifier.
- **Registration outcome**: A successful account creation or a failure returned by the existing registration service.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In an acceptance test with a compatible registration service, all valid registration cases create an account, return the visitor to login and show one success confirmation without signing them in.
- **SC-002**: All tested invalid field cases display an error on blur and clear it when corrected, without needing a second blur.
- **SC-003**: All tested service rejections and unavailable-service cases show an error modal without displaying success or leaving the registration page.
- **SC-005**: All primary registration controls and modal actions can be reached and operated by keyboard at desktop and narrow viewport widths.

### Usability Goal

- **SC-004**: A visitor can complete registration and reach login in under two minutes with valid details and an available service. This is a goal for later human assessment, not an implementation pass/fail criterion.

## Assumptions

- This feature is frontend-only; backend changes, email verification, password-strength policies, account recovery and automatic sign-in are outside its scope.
- **Blocking dependency**: The registration service must accept a valid email address as the account identifier. The current backend validation does not permit email punctuation in that identifier, so it rejects addresses with symbols such as `@`. Backend compatibility must be resolved separately; release and a successful end-to-end claim require a real compatible-service registration and manual sign-in check. No backend change is authorized by this specification.
- The existing registration service remains authoritative for account creation and duplicate-account decisions.
- The existing error modal and success toast are the intended shared components. No new notification pattern is required.
- The supplied waves-and-stars background image is available in the repository workspace and must be preserved. Its repository location and the existing registration transport contract are documented in the implementation artifacts for `005-create-account`.
