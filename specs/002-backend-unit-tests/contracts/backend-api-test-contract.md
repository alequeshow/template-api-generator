# Existing Backend API Behavior Under Test

This is a regression-test contract for the currently mapped HTTP routes. It does not introduce or change an API endpoint, payload schema, authorization policy, or status code. The API test project exercises the existing route mappers in an in-process host with controlled collaborators.

| Method and route | Existing access configuration | Success behavior | Existing error behavior to verify |
|---|---|---|---|
| `POST /auth/register` | Anonymous | `201 Created` with user result | `400 Bad Request` for invalid data; `409 Conflict` for already-registered or partial-match cases; `ApiHandler`-mapped errors |
| `POST /auth/token` | Anonymous | `200 OK` with token result | `400 Bad Request` and `401 Unauthorized` |
| `POST /auth/token/refresh` | Anonymous | `200 OK` with refreshed token result | `400 Bad Request` and `401 Unauthorized` |
| `POST /auth/token/revoke` | Authorization required | `204 No Content` | `400 Bad Request` and `401 Unauthorized` |
| `POST /auth/userinfo` | Authorization required | `200 OK` with user DTO | `400 Bad Request` and `401 Unauthorized` |
| `GET /user/{id}` | Authorization required | `200 OK` with user DTO | `404 Not Found` and `401 Unauthorized` |
| `GET /user` | Authorization required | `200 OK` with user collection | `401 Unauthorized` |
| `POST /user` | No explicit authorization requirement in the current mapper | `201 Created` with created ID | `400 Bad Request` and existing `ApiHandler` error mappings |
| `PUT /user/{id}` | Authorization required | `204 No Content` | `400 Bad Request`, `404 Not Found`, and `401 Unauthorized` |
| `DELETE /user/{id}` | Authorization required | `204 No Content` | `400 Bad Request`, `404 Not Found`, and `401 Unauthorized` |
| `GET /status/{id}` | Authorization required | `200 OK` with status DTO | `404 Not Found` and `401 Unauthorized` |
| `GET /status` | Authorization required | `200 OK` with status collection | `401 Unauthorized` |
| `POST /status` | Authorization required | `201 Created` with status ID | `400 Bad Request` and `401 Unauthorized` |
| `PUT /status/{id}` | Authorization required | `204 No Content` | `400 Bad Request`, `404 Not Found`, and `401 Unauthorized` |
| `DELETE /status/{id}` | Authorization required | `204 No Content` | `400 Bad Request`, `404 Not Found`, and `401 Unauthorized` |

Tests preserve the current route configuration, including the absence of an explicit authorization requirement on `POST /user`; changing that behavior is outside this test-only feature. `ApiHandler` tests verify its existing conversion of application errors, argument errors, missing resources, unauthorized access, and unexpected exceptions into HTTP results.

## Test boundary

- Use the production endpoint mapping extensions and a test-only in-process ASP.NET Core host.
- Register test authentication for authorization-required routes; do not use production credentials or network dependencies.
- Register real application handlers and mock their interface dependencies using Moq.
- Assert HTTP status and representative response/error payloads; verify relevant mocked calls.
- Do not use a deployed API, MongoDB, or frontend/BFF in these tests.

## Schema-generated entity route contract

For each schema-generated entity `{entityname}`, the API test project exercises the mapper's collection and item routes. These tests are generated in `{SolutionName}.Api.Tests` and use the real generated mapper/handler with mocked repository interfaces.

| Method and route | Success behavior | Failure behavior |
|---|---|---|
| `GET /{entityname}` | `200 OK` with the mapped collection | Existing `ApiHandler` error mapping for a collaborator failure |
| `GET /{entityname}/{id}` | `200 OK` with the mapped entity | `404 Not Found` when the generated handler reports a missing entity; other errors use the existing `ApiHandler` mapping |
| `POST /{entityname}` | `201 Created` with the created entity ID/result | Existing `ApiHandler` mapping for invalid input or collaborator failure |
| `PUT /{entityname}/{id}` | `204 No Content` | `404 Not Found` for a missing entity and existing error mapping for other failures |
| `DELETE /{entityname}/{id}` | `204 No Content` | Existing error mapping for a collaborator failure |

Generated tests assert authorization metadata and behavior as defined by the generated mapper; the test-generation feature does not alter endpoint security policy. Test cases do not assert trivial POCO property getters merely to inflate coverage. Schema-generated Application handlers are covered separately in `{SolutionName}.Application.Tests`.
