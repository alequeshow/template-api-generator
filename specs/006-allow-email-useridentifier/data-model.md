# Data Model: Allow Email Addresses as User Identifiers

## User identifier

**Entity/Value object**: `Template.Model.ValueObjects.UserIdentifier`

| Field | Type | Rules |
|---|---|---|
| `Identifier` | `string` | Lowercase normalized value. Valid when either (1) 1–100 ASCII letters/digits, or (2) it satisfies the existing `Email.IsValid` rules and is no longer than 254 characters. |

## Existing email

**Entity/Value object**: `Template.Model.ValueObjects.Email`

The identifier validator delegates email-form values to `Email.IsValid`. Existing rules remain:
- Not blank or whitespace-only.
- Maximum 254 characters.
- Accepted by `System.Net.Mail.MailAddress`.
- Address value exactly matches the normalized email value.

## Relationships and persistence

- `User.UserId` remains `UserIdentifier`.
- `UserRegistrationRequest.UserIdentifier` remains a string.
- No database field, MongoDB document shape, relationship, or migration changes.
- `UserIdentifier.Identifier` remains the normalized value used for uniqueness and authentication comparisons.
