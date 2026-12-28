# Quickstart: Backend Unit Tests

## Prerequisites

- .NET 10 SDK compatible with the repository's `net10.0` projects.
- NuGet access for restoring xUnit, Moq, ASP.NET Core TestHost, and Coverlet packages.
- ReportGenerator available as a .NET global/local tool for merging the three Cobertura reports.

Install ReportGenerator if it is not already available:

```powershell
dotnet tool install --global dotnet-reportgenerator-globaltool
```

## Run the suites independently

From the repository root, restore the template solution and run each test project:

```powershell
dotnet restore ApiGenerator.sln
dotnet test --project tests\Template.Api.Tests\Template.Api.Tests.csproj
dotnet test --project tests\Template.Application.Tests\Template.Application.Tests.csproj
dotnet test --project tests\Template.Security.Tests\Template.Security.Tests.csproj
```

Expected result: each project builds and all its xUnit tests pass without starting MongoDB or another external service.

## Review project-generation guidance

Manually review `.agents/skills/generate-project/SKILL.md` and `.agents/skills/schema-mapper/SKILL.md`. Confirm:

- The generator copies and adapts API, Application, and Security test projects under root `tests/`, with solution entries, namespaces, project references, and coverage filters adapted to the requested solution name.
- The same backend test projects and per-entity tests are required with and without `--no-frontend`, and no frontend test assets are generated.
- Every input schema entity maps to tests for its generated query and command handlers, all its API routes, and any other generated behavior-bearing backend classes. Tests cover relevant success and failure behavior with real handlers, mocked replaceable dependencies, and an in-process route host.
- Data-only models and DTOs do not get trivial property tests solely to increase coverage; generated production and authorization behavior remain unchanged.

Record the review outcome and any missing instruction. This review does not generate a solution or prove that generated projects build or generated tests pass. Normal generation retains its own build/test instructions.

## Build and run all tests

```powershell
dotnet build ApiGenerator.sln --no-restore
dotnet test --solution ApiGenerator.sln --no-build
```

Expected result: the template solution builds with all three test projects included, then all tests pass. Frontend tests are not part of this solution test scope.

## Verify combined line coverage

The `tests\testconfig.json` configuration includes only `Template.Api`, `Template.Application`, and `Template.Security` production assemblies and excludes test/generated/build-output code. Each test project uses the Coverlet Microsoft.Testing.Platform extension. Generated solutions adapt the filters to `{SolutionName}.Api`, `{SolutionName}.Application`, and `{SolutionName}.Security`; if generated coverage is collected, include schema-generated production source in the API/Application denominator.

Collect all three reports and merge them:

```powershell
foreach ($project in @("Template.Api.Tests", "Template.Application.Tests", "Template.Security.Tests")) {
    dotnet test --project "tests/$project/$project.csproj" -- --coverlet --results-directory "$PWD/TestResults/$project"
}
reportgenerator "-reports:TestResults\**\coverage.cobertura*.xml" "-targetdir:TestResults\Coverage" "-reporttypes:Html;TextSummary;Cobertura"
```

Expected result: inspect `TestResults\Coverage\Summary.txt` (and the merged Cobertura report) and confirm **combined line coverage for the three in-scope production assemblies is at least 80%**. The report must not count tests or other projects, and ordinary production source must not be excluded to inflate the percentage. A result below 80% fails the feature criterion; investigate uncovered behavior or document genuine constraints without changing production code.

Enforce the threshold against the merged report:

```powershell
.\tests\validate-coverage.ps1 TestResults\Coverage\Cobertura.xml
```

The script requires all three in-scope assemblies in the merged report and exits unsuccessfully if the aggregate line coverage is below 80%.

**Implementation validation result**: 98.6% combined line coverage (505/512 executable production lines across `Template.Api`, `Template.Application`, and `Template.Security`).

No generated-solution coverage threshold or generated-solution coverage run is required for this feature.

## Endpoint test scenario

Use the API test project's in-process TestServer host to map the existing endpoint extensions, register mock-backed handlers/services, and exercise representative successful and failing requests. Use test authentication for routes requiring authorization. See [the regression contract](contracts/backend-api-test-contract.md) for existing route behavior; see [the test data model](data-model.md) for production objects and relationships used in the test cases.
