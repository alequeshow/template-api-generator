# Data Model: Create Account

## Registration Form

Transient client-side input collected on the create-account page.

| Field | Type | Validation and behavior |
|---|---|---|
| `name` | string | Trim surrounding whitespace; require at least two nonempty words. First word becomes `firstName`; remaining words become `lastName`. Validate each part against the existing person-name rule: 1–100 characters, letters/whitespace/apostrophes/hyphens, and neither part blank. |
| `email` | string | Required valid email address, maximum 254 characters. Also used as `userIdentifier` in the request. |
| `password` | string | Required, minimum eight characters. No additional strength policy. |
| `confirmPassword` | string | Required and equal to `password`; revalidate when either password value changes. Never sent to the service. |

Form state remains in memory only. Do not persist it to browser storage or logs. Preserve all values while the form remains open after a failed request or modal dismissal.

## Registration Request

The BFF forwards the existing backend registration contract:

| Field | Type | Source |
|---|---|---|
| `userIdentifier` | string | `email` |
| `firstName` | string | First trimmed name word |
| `lastName` | string | Remaining trimmed name words |
| `email` | string | Validated email |
| `password` | string | Validated password |

The request is transient and must not be logged. The current backend's identifier validator rejects email punctuation; see the release prerequisite in `plan.md` and `research.md`.

## Registration Outcome

| State | Meaning | UI transition |
|---|---|---|
| Pending | One registration request is in flight | Disable repeat submission |
| Created | Backend returns HTTP 201 | Enqueue one success toast, navigate client-side to login, and remain unauthenticated |
| Rejected | Backend returns a validation, conflict, or other error | Show the existing error modal; stay on the form and retain all fields |
| Unavailable/unreadable | BFF cannot reach the service or cannot interpret its error response | Show an understandable generic failure in the error modal; do not show success or navigate |

No registration data is stored in the frontend beyond the transient form state.
