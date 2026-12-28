# Quickstart: Email User Identifiers

## Prerequisites

- .NET 10 SDK.
- Repository dependencies restored.
- No database migration or configuration change is required.

## Run focused tests

From the repository root:

```powershell
dotnet test --project tests/Template.Application.Tests/Template.Application.Tests.csproj -- --filter-class Template.Application.Tests.Validators.UserValidatorTests Template.Application.Tests.Validators.UserIdentifierTests
```

## Validation scenarios

1. **Existing identifier**
   - Create `new UserIdentifier("Ada123")`.
   - Confirm `Identifier == "ada123"`.
   - Confirm `UserIdentifier.IsValid(...)` returns `true`.

2. **Valid email identifier**
   - Create `new UserIdentifier("Ada.Lovelace@Example.com")`.
   - Confirm `Identifier == "ada.lovelace@example.com"`.
   - Confirm `UserIdentifier.IsValid(...)` returns `true`.

3. **Length boundaries**
   - Confirm an alphanumeric identifier of 100 characters passes.
   - Confirm an alphanumeric identifier of 101 characters fails.
   - Confirm an email-shaped identifier accepted by existing email rules and no longer than 254 characters passes.
   - Confirm an email-shaped identifier over 254 characters fails.

4. **Malformed values**
   - Confirm blank, whitespace, unsupported punctuation, and non-email strings fail.

5. **Existing registration behavior**
   - Run `UserValidatorTests` and verify valid email-shaped identifiers do not produce `InvalidUserId`.
   - Verify a registration is rejected when its identifier matches another user's email or its email matches another user's identifier.
   - Verify email updates reject another user's identifier but allow the account's own identifier and email to match.

## Full backend check

```powershell
dotnet test --solution ApiGenerator.sln
```
