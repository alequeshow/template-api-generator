# Registration Contract: Email User Identifier

## Compatibility statement

This feature makes no change to the registration request or response contract.

## `POST /auth/register`

### Request

Existing `UserRegistrationRequest` fields remain unchanged:

```json
{
  "userIdentifier": "Ada.Lovelace@example.com",
  "firstName": "Ada",
  "lastName": "Lovelace",
  "email": "ada.lovelace@example.com",
  "password": "secret"
}
```

| Field | Existing behavior |
|---|---|
| `userIdentifier` | Accepts 1–100 ASCII letters/digits or a valid email identifier no longer than 254 characters. |
| `firstName` | Existing person-name validation. |
| `lastName` | Existing person-name validation. |
| `email` | Existing email validation and uniqueness behavior. |
| `password` | Existing password and registration behavior. |

### Response

No response fields or status values change. Existing success, conflict, partial-match, and validation outcomes remain in force.

## Validation boundary

- A valid email-shaped identifier passes domain and model validation.
- An alphanumeric identifier continues to pass unchanged.
- Blank, malformed, unsupported-punctuation, and over-limit values remain invalid.
- Uppercase input remains lowercased before uniqueness and authentication comparisons.
