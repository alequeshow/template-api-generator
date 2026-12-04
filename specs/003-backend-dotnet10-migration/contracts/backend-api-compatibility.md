# Backend API Compatibility Contract

## Purpose

The .NET target migration does not intentionally change the externally consumed API. This contract defines the compatibility boundary for implementation and verification.

## Required invariants

- Preserve existing routes, HTTP methods, request and response representations, status behavior, and API documentation.
- Preserve authentication, authorization, token handling, CORS, and error behavior.
- Do not add, remove, or rename endpoints or DTO fields as part of the framework migration.
- Keep the frontend applications and their configuration unchanged.
- Investigate any .NET 10 or ASP.NET Core 10 behavior change that affects these invariants and resolve it without expanding the feature scope.

## Verification

- Run all API integration tests in `Template.Api.Tests` through `dotnet test ApiGenerator.sln`.
- Compare the generated OpenAPI surface before and after the migration when a baseline is available; investigate any endpoint or schema drift.
- Report any compatibility check that cannot be performed and its reason.
