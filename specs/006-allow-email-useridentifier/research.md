# Phase 0 Research: Allow Email Addresses as User Identifiers

## Decision: Reuse the existing email value-object rules

**Decision**: `UserIdentifier.IsValid` will accept identifiers that pass the existing `ValidationRegex` for 1–100 ASCII alphanumeric characters or pass `Email.IsValid` for the identifier string.

**Rationale**: This directly satisfies the feature without duplicating or drifting from the existing email validation rules. `Email.IsValid` already rejects blanks, values over 254 characters, and values not accepted as `MailAddress` addresses with an exact address match.

**Alternatives considered**:
- Add a separate email regular expression to `UserIdentifier`: rejected because it would duplicate and potentially diverge from established email behavior.
- Modify the existing email or registration DTO validation only: rejected because the domain `UserIdentifier` value object would remain invalid and model validation would still reject email-shaped identifiers.
- Accept all strings containing `@`: rejected because malformed and unsupported punctuation must remain invalid.

## Decision: Preserve normalized lowercase storage

**Decision**: Keep the `UserIdentifier` constructor behavior unchanged; it lowercases identifiers in `Identifier`.

**Rationale**: Existing duplicate lookup and authentication compare normalized identifiers. Lowercasing email-shaped identifiers preserves the established normalized behavior and keeps storage and uniqueness semantics unchanged.

**Alternatives considered**:
- Stop normalizing emails or add email-specific normalization: rejected because it would alter existing case behavior and create inconsistent uniqueness/authentication lookups.

## Decision: Verify at the domain and validator layers

**Decision**: Add focused tests for the `UserIdentifier` boundary and add/retain registration validator coverage so accepted identifiers continue through registration.

**Rationale**: The value object is the root defect; `UserModelValidator` is where it affects add/update workflows. Tests should prove valid alphanumeric identifiers, valid emails, malformed values, 254-character boundaries, blanks, and lowercase normalization.

**Alternatives considered**:
- API-only tests: rejected because they would not isolate the value-object contract or prove 1–100 and 254-character boundaries directly.
