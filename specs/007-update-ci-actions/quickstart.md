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
2. Confirm every frontend and backend invocation is covered:

```powershell
Select-String -Path .github/workflows/ci.yml -Pattern 'actions/(checkout|setup-node|setup-dotnet|upload-artifact)@'
```

3. Run the repository CI gate verification:

```powershell
pwsh -NoProfile -File tests/verify-ci-gate.ps1
```

4. Run the application checks locally where dependencies are available:

```powershell
dotnet restore ApiGenerator.sln
dotnet build ApiGenerator.sln --no-restore
dotnet test ApiGenerator.sln --no-build --no-restore --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory artifacts/backend-test-results -p:TestingPlatformDotnetTestSupport=false
```

```powershell
Push-Location src/Template.Frontend/Template.Frontend.React
npm ci
npm run build
npm run test:coverage
Pop-Location
```

## GitHub Actions verification

Run a pull request workflow or push to `main` that executes both jobs. Open the backend and frontend job logs and verify:

- No Node.js 20 deprecation warning is emitted for checkout.
- No Node.js 20 deprecation warning is emitted for setup-node or setup-dotnet.
- No Node.js 20 deprecation warning is emitted for upload-artifact.
- Frontend build and tests complete with their existing coverage report.
- Backend build and tests complete with their existing coverage artifact.
- The CI gate reports success for the selected jobs.
