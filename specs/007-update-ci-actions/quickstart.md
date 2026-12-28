# Quickstart Validation

## Prerequisites

- Repository checkout
- GitHub Actions-capable pull request or push to `main`
- .NET 10 SDK available to the backend job
- Node.js 22 available to the frontend job

## Validate the workflow

1. Update the named action references in `.github/workflows/ci.yml`:
   - `actions/checkout@v7`
   - `actions/setup-node@v7`
   - `actions/setup-dotnet@v6`
   - `actions/upload-artifact@v7`
   - `dorny/paths-filter@v4`
2. Confirm the changes, frontend, and backend invocations are covered:

```powershell
Select-String -Path .github/workflows/ci.yml -Pattern '(actions/(checkout|setup-node|setup-dotnet|upload-artifact)|dorny/paths-filter)@'
```

3. Run the repository CI gate verification:

```powershell
pwsh -NoProfile -File tests/verify-ci-gate.ps1
```

4. Run the application checks locally where dependencies are available:

```powershell
dotnet restore ApiGenerator.sln
dotnet build ApiGenerator.sln --no-restore
dotnet test --solution ApiGenerator.sln --no-build --no-restore
foreach ($project in @("Template.Api.Tests", "Template.Application.Tests", "Template.Security.Tests")) {
    dotnet test --project "tests/$project/$project.csproj" --no-build --no-restore -- --coverlet --results-directory "$PWD/artifacts/backend-test-results/$project"
}
```

```powershell
Push-Location src/Template.Frontend/Template.Frontend.React
npm ci
npm run build
npm run test:coverage
Pop-Location
```

## GitHub Actions verification

Run a pull request targeting `main` that includes the workflow change and executes both application jobs. A push to `main` skips the filter step and cannot verify its warning. Inspect the changes, backend, and frontend jobs and their annotations and logs:

- The `Classify pull request changes` step executed without a Node.js 20 deprecation warning for `dorny/paths-filter`, and the frontend and backend selection outputs match the changed paths.
- No Node.js 20 deprecation warning is emitted for checkout.
- No Node.js 20 deprecation warning is emitted for setup-node or setup-dotnet.
- No Node.js 20 deprecation warning is emitted for upload-artifact.
- Frontend build and tests complete with their existing coverage report.
- Backend build and tests complete with their existing coverage artifact.
- The CI gate reports success for the selected jobs.
- Both existing coverage artifacts are present.

Where an appropriate run is available, also confirm that a pull request changing only one application selects only that application, and that a push to `main` selects both. Record the run links and outcomes; leave hosted verification pending if it cannot be inspected.
