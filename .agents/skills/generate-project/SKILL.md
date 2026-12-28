---
name: generate-project
description: Scaffolds a complete, runnable .NET solution and React frontend based on the template-api-generator architecture from a JSON schema and solution name, adapting namespaces, solution structure, docker orchestration, and local development configurations.
---

# Generate Project Skill

Use this skill when you need to generate a new .NET microservice/API solution and React frontend based on the `template-api-generator` template and one or more JSON schema files.

## Invocation & Inputs

The skill requires:
1. **Schema Path**: Path to a single JSON schema file or a directory of schema files (e.g., `sample-schemas/wishlist.json`).
2. **Solution Name**: PascalCase valid C# identifier / namespace (e.g., `Birthday.Wishlist`).
3. **Optional Flags**:
   - `--no-frontend`: Omit the React frontend project (`.Frontend.React`), producing an API-only solution.

**Output Destination**: Solutions are generated in `_output/{SolutionName}/` at the repository root.

---

## Core Generation Directives

1. **Mandatory deterministic base scaffold**: The base solution MUST be created by the repository bootstrap command below. Do not manually copy/rebrand template directories, reconstruct project files, or fall back to agent-authored replacement of the base scaffold if the command fails.
2. **Work Silently**: Do not stream massive amounts of C# or TypeScript code into the conversation before writing files. Read the schemas and templates, create the files directly on disk, and provide concise progress updates.
3. **Strict Fidelity**: Do NOT refactor or redesign architectural patterns. Replicate the exact patterns (Minimal APIs, CQRS handlers, MongoDB repository, PBKDF2/JWT security, Next.js BFF proxy) established in `Template.*`.
4. **Namespace Replacement Only**: Replace `Template.` with `{SolutionName}.` in C# namespaces, project files, and `using` directives. Do not rename internal classes or methods unless they are entity-specific.
5. **Preserve Built-in Authentication**: Every generated solution must include the complete authentication subsystem (`User`, `UserAccessInfo`, `Template.Security` as `{SolutionName}.Security`, authentication handlers, and `/auth/*` endpoints).
6. **Preserve Local Development Files**: Always copy and adapt `.vscode/`, `mongo-init/`, `docker-compose.yml`, and `.env_template`.

## Base Scaffold Command

Run this command from the repository root before reading or generating any schema entities:

```text
python -m scripts.generate_base --solution-name NAME [--no-frontend]
```

- `NAME` is the dotted or undotted C# namespace name (for example, `Birthday.Wishlist`).
- The destination is always `_output/NAME/`.
- `--no-frontend` produces an API-only solution. Without the flag, preserve the React frontend.
- The command must fail with a nonzero exit if the destination already exists; it must not overwrite, merge, or modify that existing destination. Never use `--force`.
- The bootstrap owns all base copying, rebranding, solution/project wiring, development configuration, built-in auth preservation, backend test copy, and frontend asset filtering. It preserves the sample `Status` entity and must not perform entity cleanup.
- `schema-mapper` exclusively owns the later targeted cleanup of sample `Status` assets and references.
- If publication fails after writing begins, the command may retain an incomplete destination with a `GENERATION-INCOMPLETE-<token>.txt` marker. Report the diagnostic and any staging path. Inspect the retained directory, manually remove it before retrying, and preserve any concurrent files; do not blindly delete or reconstruct it.

---

## Target Solution Layout

Production backend and frontend project folders reside under `src/`. Backend test projects are siblings under the generated solution's root `tests/` directory:

```
_output/{SolutionName}/
├── {SolutionName}.sln                         # Solution file including 8 production and 3 backend test projects
├── .vscode/                                   # VS Code launch and task configs
│   ├── launch.json
│   ├── tasks.json
│   └── extensions.json
├── mongo-init/                                # Database initialization
│   └── 01-init.js
├── .dockerignore
├── .env_template
├── .gitignore
├── docker-compose.yml
├── global.json
├── tests/
│   ├── {SolutionName}.Api.Tests/
│   ├── {SolutionName}.Application.Tests/
│   ├── {SolutionName}.Security.Tests/
│   ├── coverage.runsettings
│   └── testconfig.json
└── src/
    ├── {SolutionName}.Api/
    ├── {SolutionName}.Application/
    ├── {SolutionName}.Contract/
    ├── {SolutionName}.DatabaseFactory/
    ├── {SolutionName}.Infrastructure/
    ├── {SolutionName}.Model/
    ├── {SolutionName}.Repository/
    ├── {SolutionName}.Security/
    └── {SolutionName}.Frontend.React/        # (Omitted if --no-frontend)
```

---

## Step-by-Step Execution Workflow

### Step 1: Parse and Validate Inputs
- Verify that the schema file(s) exist, parse as JSON, and contain entity definitions (`title`, `properties`, `required`). This structural check and generated C#/TypeScript types do not constitute full JSON Schema validation or prove exact schema conformance.
- Validate that `SolutionName` is a valid C# namespace identifier (e.g., no spaces, special characters, or numeric prefixes).
- Determine whether frontend generation is enabled: `includeFrontend = !args.Contains("--no-frontend")`.
- Derive exact collision-resistant generated names from the exact UTF-8 `SolutionName`:
  1. `{prefix}` = lowercase `SolutionName` with runs of non-alphanumeric characters replaced by `-`, trim `-`, take the first 40 characters, then trim trailing `-`; if empty, use `app`.
  2. `{slug}` = `{prefix}` + `-` + the first 10 lowercase hexadecimal characters of SHA-256(exact UTF-8 `SolutionName`).
  3. `{package-name}` = `{slug}-frontend`.
  4. `{api-container-name}` = `{slug}` with `-` replaced by `_`.
  5. `{mongo-container-name}` = `{api-container-name}_mongodb`.
  6. `{mongo-db-name}` = `{api-container-name}_db`.
- Example: `Alequeshow.Gamehud` -> prefix `alequeshow-gamehud`, slug `alequeshow-gamehud-d7824729eb`, package `alequeshow-gamehud-d7824729eb-frontend`, API container `alequeshow_gamehud_d7824729eb`, Mongo container `alequeshow_gamehud_d7824729eb_mongodb`, Mongo DB `alequeshow_gamehud_d7824729eb_db`.

### Step 2: Initialize Output Structure
Run `python -m scripts.generate_base --solution-name {SolutionName}` (append `--no-frontend` when requested). Let the script create `_output/{SolutionName}/`, `src/`, `tests/`, and the complete copied/rebranded base solution. Backend test projects are always generated, including with `--no-frontend`. Do not create or reconstruct this structure manually.

The bootstrap validates the name and destination, stages output safely, refuses to modify a destination that existed before invocation, excludes source caches/secrets/frontend test assets, preserves binary files byte-for-byte, and leaves the source tree untouched. If a failure leaves a marked incomplete destination, inspect and remove it manually before retrying; include reported staging-path or cleanup diagnostics.

### Step 3: Verify the Bootstrap's Local Development Configuration

Verify that the bootstrap copied and adapted development configuration from the repository root to `_output/{SolutionName}/`; do not repeat these transformations:

1. **`.vscode/launch.json`**:
   - Update all references from `Template.Api` to `{SolutionName}.Api`.
   - Update DLL path:
     ```json
     "program": "${workspaceFolder}/src/{SolutionName}.Api/bin/Debug/net10.0/{SolutionName}.Api.dll"
     ```
2. **`.vscode/tasks.json`**:
   - Update project path in build/restore tasks:
     ```json
     "${workspaceFolder}/src/{SolutionName}.Api/{SolutionName}.Api.csproj"
     ```
   - Update any solution references from `ApiGenerator.sln` to `{SolutionName}.sln`.
3. **`.vscode/extensions.json`**: Copy as-is.
4. **`mongo-init/01-init.js`**:
   - Verify database name is `{mongo-db-name}`:
     ```javascript
     db = db.getSiblingDB('{mongo-db-name}');
     ```
5. **`.env_template`**:
   - Preserve the two actual placeholders: `MONGO_LOCAL_PASSWORD` and `JWT_SECRET`.
   - Do not invent or insert a `MongoConfiguration__ConnectionString` entry in `.env_template`; that key belongs in `docker-compose.yml` and is adapted there.
   - Verify the bootstrap preserved assignment order, whitespace, and blank lines while replacing all assignment values with safe defaults. It must fail explicitly on unknown, missing, or duplicate keys and on comments or unsupported lines; comments are not allowed because they may contain secrets.
6. **`docker-compose.yml`**:
   - Keep the Compose service name `api`; do not rename it to `template-api` or to a solution-derived service name.
   - Keep the build context `.` and use Dockerfile `src/{SolutionName}.Api/Dockerfile`.
   - Preserve port mapping `5203:8080`, Mongo healthcheck, volume, and secret placeholders.
   - Verify the API container name is `{api-container-name}`, the Mongo container name is `{mongo-container-name}`, and the Mongo database/name in `MONGO_INITDB_DATABASE` and `MongoConfiguration__ConnectionString` is `{mongo-db-name}`.
7. **`.dockerignore` & `.gitignore`**: Copy as-is.

### Step 4: Verify the Bootstrap's Copied and Rebranded Projects

Verify the backend projects produced by the bootstrap under `_output/{SolutionName}/src/`; do not copy or rebrand them again:

| Source in Template | Destination in Generated Solution | Notes |
|---|---|---|
| `src/Template.Api` | `src/{SolutionName}.Api` | Rename `.csproj` to `{SolutionName}.Api.csproj` |
| `src/Template.Application` | `src/{SolutionName}.Application` | Rename `.csproj` to `{SolutionName}.Application.csproj` |
| `src/Template.Contract` | `src/{SolutionName}.Contract` | Rename `.csproj` to `{SolutionName}.Contract.csproj` |
| `src/Template.DatabaseFactory` | `src/{SolutionName}.DatabaseFactory` | Rename `.csproj` to `{SolutionName}.DatabaseFactory.csproj` |
| `src/Template.Infrastructure` | `src/{SolutionName}.Infrastructure` | Rename `.csproj` to `{SolutionName}.Infrastructure.csproj` |
| `src/Template.Model` | `src/{SolutionName}.Model` | Rename `.csproj` to `{SolutionName}.Model.csproj` |
| `src/Template.Repository` | `src/{SolutionName}.Repository` | Rename `.csproj` to `{SolutionName}.Repository.csproj` |
| `src/Template.Security` | `src/{SolutionName}.Security` | Rename `.csproj` to `{SolutionName}.Security.csproj` |

- Verify all C# source files (`.cs`) use `{SolutionName}.` in namespaces and imports instead of `Template.`.
- Verify `.csproj` project references point to sibling `{SolutionName}.*` projects and that `<RootNamespace>` and `<AssemblyName>` use the generated names.

#### Backend Test Projects:
Verify that the bootstrap copied and adapted the three corresponding projects from the template root `tests/` directory:

| Template source | Generated destination |
|---|---|
| `tests/Template.Api.Tests` | `tests/{SolutionName}.Api.Tests` |
| `tests/Template.Application.Tests` | `tests/{SolutionName}.Application.Tests` |
| `tests/Template.Security.Tests` | `tests/{SolutionName}.Security.Tests` |

- Verify test project and assembly names are `{SolutionName}.Api.Tests`, `{SolutionName}.Application.Tests`, and `{SolutionName}.Security.Tests`.
- Verify test namespaces and fully qualified types use `{SolutionName}.`, project references traverse `..\..\src\{SolutionName}.{Project}\...`, and xUnit/Moq/VSTest/TestHost/coverage dependencies remain intact.
- Verify `global.json` selects Microsoft.Testing.Platform and `tests/testconfig.json` includes only the generated API, Application, and Security assemblies for coverage.
- Verify no production secret or test-only signing configuration was copied into generated sources.

#### Frontend Project (React):
The bootstrap must already have applied this policy:
When `includeFrontend = true`:
- The frontend is copied directly to `src/{SolutionName}.Frontend.React`.
- Verify `package.json` is named `{package-name}`, for example `alequeshow-gamehud-d7824729eb-frontend`.
- Preserve only supported frontend source/config assets; exclude `.next`, `node_modules`, test assets, local `.env.local`, caches, and build output.
- Verify `.env.example` sets `NEXT_PUBLIC_API_BASE_URL=http://localhost:5203` and no real local `.env.local` was copied.
- Schema-generated forms must preserve values without lossy roundtrips: string arrays (including commas and empty strings), optional booleans (unset versus `false`), and date-time precision/timezone. Verify representative roundtrips and report the results; retain the backend-tests-only policy (no generated frontend test assets).

### Step 5: Verify the Bootstrap's `{SolutionName}.sln`
The bootstrap generated a standard .NET 10 solution file at the solution root containing the 8 production backend projects and all 3 backend test projects:
- `.Api`, `.Application`, `.Contract`, `.DatabaseFactory`, `.Infrastructure`, `.Model`, `.Repository`, `.Security`.
- Test projects: `{SolutionName}.Api.Tests`, `{SolutionName}.Application.Tests`, and `{SolutionName}.Security.Tests`.
- Organize production projects inside a solution folder named `src` and test projects inside a solution folder named `tests`.
- Note: The React frontend project is an npm workspace and is not part of the Visual Studio `.sln`.

### Step 6: Generate Schema Entities via `schema-mapper`
For each entity identified in the input JSON schema:
- Validate the supported schema subset before generation. Explicit `"additionalProperties": false` is supported on contract types with `System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow`; absent/default `additionalProperties` or `true` require no restriction. Surface schema-valued `additionalProperties` objects and unsupported or ambiguous constructs such as `$ref`, `oneOf`/`anyOf`/`allOf`, enum-backed behavior, tuple arrays, and unsupported formats/types explicitly instead of silently guessing or dropping them. Report the file and entity/property path and stop mapping that entity until the construct is resolved or implemented separately.
- Because C# nonnullable declarations do not alone reject explicit JSON `null`, generated POST/PUT routes must locally reject null for every schema-required nonnullable string and every nonnullable array before calling the command handler, with focused HTTP tests for both methods. Also reject null elements in primitive arrays whose schema item type disallows null, with focused POST/PUT HTTP tests. These guards do not claim full JSON Schema validation; preserve shared authentication and global/API handler behavior.
- Treat required/optional C#/TypeScript nullability as a mapping convention, not full runtime schema validation. An optional non-nullable string can be omitted but may still accept explicit JSON `null` through the nullable contract representation. If strict rejection of schema-invalid payloads is required, surface this limitation and stop unless runtime validation for the relevant constraints is implemented and tested.
- Only for this fresh bootstrap output, verify the expected template sample `Status` files and references before asking `schema-mapper` to remove them. If exact template ownership is not confirmed, preserve everything and report/ask.
- `schema-mapper` owns cleanup of confirmed sample model/contract/handler/mapper and dedicated tests/registration references, including the shared `TestApiHost` fixture and DI test assertion. Do not broadly replace `Status`: retain unrelated authentication/registration names, HTTP status metadata, response codes, and other status concepts.
- When using `schema-mapper` against an existing/nonfresh solution, preserve all `Status` assets and registrations; report and ask about any collision rather than deleting or rewriting user-owned code.
- Preserve `.RequireAuthorization()` on every generated CRUD route. Do not weaken route protection for tests or frontend/BFF integration.
- Follow the rules in [`schema-mapper`](../schema-mapper/SKILL.md) to generate:
  1. `{Entity}.cs` in `{SolutionName}.Model`
  2. `{Entity}.cs` in `{SolutionName}.Contract`
  3. `{Entity}QueryHandler.cs` and `{Entity}CommandHandler.cs` in `{SolutionName}.Application/Handlers`
  4. `{Entity}Mapper.cs` in `{SolutionName}.Api/Extensions/EndpointMappers`
  5. *(If frontend enabled)* BFF route handlers in `app/api/bff/{entityname}/` (`route.ts` and `[id]/route.ts`)
  6. *(If frontend enabled)* Feature module in `src/features/{entityname}/` (`types.ts`, `api.ts`, `hooks/use{Entity}.ts`, and `components/`)
  7. *(If frontend enabled)* Next.js App Router pages in `app/{entityname}/` (`page.tsx`, `create/page.tsx`, `edit/[id]/page.tsx`)
  8. Backend application-handler tests in `tests/{SolutionName}.Application.Tests/`
  9. Backend API route tests in `tests/{SolutionName}.Api.Tests/`

For every input schema entity, add its own query-handler, command-handler, and mapper tests to the existing Application/API test projects, plus meaningful tests for any other generated behavior-bearing backend classes in the corresponding test project. The test inventory must account for every entity regardless of how many schemas or entities are supplied; do not create a test project per entity or trivial tests solely for data-container properties. Tests use the real generated handlers and endpoint mappers, with replaceable repositories mocked as prescribed by `schema-mapper`. No frontend tests are generated.

### Step 7: Update Registrations & Wiring

#### Backend Wiring:
1. **`{SolutionName}.Repository/Extensions/ServiceCollectionExtensions.cs`**:
   ```csharp
   services
       .ConfigureMongoDatabase()
       .AddMongoRepository<User>()
       .AddMongoRepository<UserAccessInfo>()
       .AddMongoRepository<{Entity1}>()
       .AddMongoRepository<{Entity2}>();
   ```

2. **`{SolutionName}.Application/Extensions/ServiceCollectionExtensions.cs`**:
   ```csharp
   // Handlers
   services.AddScoped<UserQueryHandler>();
   services.AddScoped<UserCommandHandler>();
   services.AddScoped<{Entity1}QueryHandler>();
   services.AddScoped<{Entity1}CommandHandler>();

   // Security & Auth Services (ALWAYS INCLUDE)
   services.AddSecurityServices();
   services.AddScoped<IAuthenticationService, AuthenticationService>();
   services.AddScoped<IUserRegistrationService, UserRegistrationService>();
   ```

3. **`{SolutionName}.Api/Extensions/WebApplicationExtensions.cs`**:
   ```csharp
   app
       .MapAuthenticationEndpoint()
       .MapUserEndpoint()
       .Map{Entity1}Endpoint()
       .Map{Entity2}Endpoint();
   ```

#### Frontend Wiring (When frontend enabled):
1. **`src/{SolutionName}.Frontend.React/src/shared/bff/endpoints.ts`**:
   Register endpoint paths:
   ```typescript
   export const bffEndpoints = {
     login: "/api/bff/auth/login",
     refresh: "/api/bff/auth/refresh",
     logout: "/api/bff/auth/logout",
     userInfo: "/api/bff/auth/userinfo",
     {entity1}: "/api/bff/{entity1}",
     {entity2}: "/api/bff/{entity2}",
   } as const;
   ```

2. **`src/{SolutionName}.Frontend.React/src/modules/smartadmin/navigation.ts`**:
   Add navigation items for each entity:
   ```typescript
   export const navigationItems = [
     { label: "Dashboard", href: "/" },
     { label: "{Entity1}", href: "/{entity1}" },
     { label: "{Entity2}", href: "/{entity2}" },
   ];
   ```

3. **`src/{SolutionName}.Frontend.React/proxy.ts`**:
   Add entity routes to `protectedPrefixes` so unauthenticated visitors are redirected to `/login`:
   ```typescript
   const protectedPrefixes = ["/auth", "/{entity1}", "/{entity2}"];
   ```

---

## Verification & Validation Checklist

Before finalizing the generated project, verify:
- [ ] Solution root contains `.sln`, `.vscode/`, `mongo-init/`, `docker-compose.yml`, `.env_template`, and `src/`.
- [ ] All 8 production `.csproj` projects reside under `src/`, and the 3 backend test `.csproj` projects reside under root `tests/`.
- [ ] All 11 backend production/test projects are included in the generated solution with correct project references.
- [ ] Each generated backend test project uses xUnit and Moq, and all test namespaces/assembly names match `{SolutionName}`.
- [ ] Every schema entity's application handlers, API routes, and other generated behavior-bearing backend classes have corresponding passing tests in the existing backend test projects.
- [ ] All three backend test projects run when frontend generation is disabled; no frontend test project or test assets are present.
- [ ] If coverage is collected, schema-generated source in the API and Application assemblies is included in the coverage denominator.
- [ ] The generated solution builds and the backend test suites pass without live MongoDB/network infrastructure.
- [ ] No `Template.` namespaces or using directives remain in generated C# code.
- [ ] `User`, `UserAccessInfo`, and all Value Objects (`PersonName`, `Email`, `UserIdentifier`, `ActiveInfo`) are present.
- [ ] Security project (`{SolutionName}.Security`) is included and referenced.
- [ ] All schema entities are registered in Repository, Application, and Api extensions.
- [ ] Mongo DB is `{mongo-db-name}` in `mongo-init/01-init.js` and `docker-compose.yml`; API and Mongo containers use `{api-container-name}` and `{mongo-container-name}`; `.env_template` remains limited to `MONGO_LOCAL_PASSWORD` and `JWT_SECRET`.
- [ ] If `--no-frontend` was passed, no frontend directory exists.
- [ ] If frontend was created, `bffEndpoints`, `navigationItems`, and `proxy.ts` are wired for all entities.
- [ ] Generated forms preserve comma/empty-string array values, optional boolean unset versus `false`, and date-time seconds/fractions/offsets without lossy conversion; record representative verification.
- [ ] The generated project uses the actual template config key `MongoConfiguration__ConnectionString`, Docker port `5203`, and Docker/API context `src/{SolutionName}.Api`.

---

## Summary Output Format

Upon completing generation, report:
- **Solution Name & Location**: `_output/{SolutionName}/`
- **Frontend Included**: Yes / No (`--no-frontend`)
- **Projects Created**: List of all projects in solution
- **Backend Test Projects**: List the API, Application, and Security test projects and the schema-generated entity test suites
- **Entities Scaffolding**: List of all entities generated from schema
- **Combined Backend Coverage**: If collected, report aggregate coverage for the generated API, Application, and Security assemblies without applying a required threshold.
- **Quickstart Instructions**:
  ```bash
  # Docker Compose: start MongoDB and the API once
  cd _output/{SolutionName}
  # Copy .env_template to .env and set MONGO_LOCAL_PASSWORD/JWT_SECRET
  docker compose up --build

  # Alternative direct API run (do not run it simultaneously with Docker Compose)
  cd _output/{SolutionName}
  docker compose up -d mongodb
  dotnet user-secrets init --project src/{SolutionName}.Api/{SolutionName}.Api.csproj
  dotnet user-secrets set "Authorization:JwtSettings:Secret" "<local-JWT-secret>" --project src/{SolutionName}.Api/{SolutionName}.Api.csproj
  dotnet user-secrets set "MongoConfiguration:ConnectionString" "mongodb://appuser:<local-Mongo-password>@localhost:27017/{mongo-db-name}?authSource={mongo-db-name}" --project src/{SolutionName}.Api/{SolutionName}.Api.csproj
  dotnet run --project src/{SolutionName}.Api/{SolutionName}.Api.csproj

  # Start Frontend separately (if included)
  cd src/{SolutionName}.Frontend.React
  # Set NEXT_PUBLIC_API_BASE_URL=http://localhost:5203
  npm install
  npm run dev
  ```
