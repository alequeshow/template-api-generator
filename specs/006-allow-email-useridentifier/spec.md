# Feature Specification: Allow Email Addresses as User Identifiers

**Feature Branch**: `not created`

**Created**: 2026-12-16

**Status**: Draft

**Input**: "I want to review the backend register workflow so it allows the field userIdentifier be an e-mail address. Currently the ValueObject to userIdentifier has a regex the prevents email to be a valid input. I want to adpat it so it also allow and email address alongwith the current validation in place.
- No changes to the database structure or contract should be made
- Only validations and tests are expected to be affected"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Register with an email identifier (Priority: P1)

As someone creating an account, I want to use a valid email address as my account identifier so I can register without changing the existing registration request.

**Why this priority**: Registration currently rejects email-shaped identifiers even though email addresses are already used elsewhere in the account workflow. Accepting them removes that validation barrier while preserving existing identifier choices.

**Independent Test**: Submit registration details with a valid email address as `userIdentifier` and verify the identifier passes validation and the existing registration checks continue. Also verify a currently accepted alphanumeric identifier still passes and malformed identifiers remain rejected.

**Acceptance Scenarios**:

1. **Given** a registration request with an identifier containing 1–100 ASCII letters or digits, **When** its identifier is validated, **Then** it remains accepted.
2. **Given** a registration request with an email address accepted by the existing email rules and no longer than 254 characters, **When** its identifier is validated, **Then** it is accepted and the existing registration workflow continues.
3. **Given** an identifier that is neither a currently accepted alphanumeric value nor a valid email address, **When** it is validated, **Then** it is rejected.
4. **Given** an email-shaped identifier that exceeds the existing 254-character email limit, **When** it is validated, **Then** it is rejected.
5. **Given** an accepted identifier with uppercase letters, **When** the existing registration workflow processes it, **Then** its current case-normalization behavior is preserved.

### Edge Cases

- Blank or whitespace-only identifiers remain invalid.
- Alphanumeric identifiers shorter than one character or longer than 100 characters remain invalid.
- Email addresses at the existing maximum length remain eligible only when they satisfy the existing email rules; addresses over that limit are invalid.
- Values containing punctuation that do not form a valid email address remain invalid.
- Existing duplicate-identifier and other registration validation behavior remains unchanged.
- Registration request and response fields and the database structure remain unchanged.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Registration MUST continue to accept identifiers consisting of 1–100 ASCII letters or digits.
- **FR-002**: Registration MUST accept an identifier that is a valid email address under the existing email rules and is no longer than 254 characters.
- **FR-003**: Registration MUST reject an identifier that is blank or matches neither the existing alphanumeric rule nor the existing email rule.
- **FR-004**: The existing identifier case-normalization, duplicate handling, and remaining registration validation behavior MUST remain unchanged.
- **FR-005**: The feature MUST NOT change the database structure or any registration request or response fields.
- **FR-006**: Validation outcomes MUST be verified for existing identifiers, valid email identifiers, malformed values, and length boundaries.

### Key Entities

- **User identifier**: A string used to identify an account during registration. It may be either a legacy alphanumeric value or a valid email address; this feature does not introduce new account data or fields.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of representative identifiers accepted by the existing 1–100-character alphanumeric rule remain accepted.
- **SC-002**: 100% of representative valid email identifiers within the existing 254-character limit are accepted, and email identifiers beyond that limit are rejected.
- **SC-003**: 100% of representative blank, malformed, and otherwise unsupported identifiers are rejected.
- **SC-004**: No database structures or registration request/response fields change.
- **SC-005**: Account creators can use either an existing alphanumeric identifier or a valid email identifier without changing the registration request.

## Assumptions

- “Valid email address” uses the existing email acceptance rules and 254-character maximum.
- Existing alphanumeric identifier rules and case normalization remain unchanged.
- An identifier is accepted only when it satisfies at least one of the two allowed forms; this does not broaden acceptance to arbitrary punctuation or text.
- Existing uniqueness behavior and validation of other registration fields remain in force.
- No database migration or contract/version change is required or included.
