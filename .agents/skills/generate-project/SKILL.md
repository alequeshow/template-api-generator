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

1. **Work Silently**: Do not stream massive amounts of C# or TypeScript code into the conversation before writing files. Read the schemas and templates, create the files directly on disk, and provide concise progress updates.
2. **Strict Fidelity**: Do NOT refactor or redesign architectural patterns. Replicate the exact patterns (Minimal APIs, CQRS handlers, MongoDB repository, PBKDF2/JWT security, Next.js BFF proxy) established in `Template.*`.
3. **Namespace Replacement Only**: Replace `Template.` with `{SolutionName}.` in C# namespaces, project files, and `using` directives. Do not rename internal classes or methods unless they are entity-specific.
4. **Preserve Built-in Authentication**: Every generated solution must include the complete authentication subsystem (`User`, `UserAccessInfo`, `Template.Security` as `{SolutionName}.Security`, authentication handlers, and `/auth/*` endpoints).
5. **Preserve Local Development Files**: Always copy and adapt `.vscode/`, `mongo-init/`, `docker-compose.yml`, and `.env_template`.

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
├── tests/
│   ├── {SolutionName}.Api.Tests/
│   ├── {SolutionName}.Application.Tests/
│   ├── {SolutionName}.Security.Tests/
│   └── coverage.runsettings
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
- Verify that the schema file(s) exist and contain valid JSON with entity definitions (`title`, `properties`, `required`).
- Validate that `SolutionName` is a valid C# namespace identifier (e.g., no spaces, special characters, or numeric prefixes).
- Determine whether frontend generation is enabled: `includeFrontend = !args.Contains("--no-frontend")`.
- Derive `{SanitizedSolutionName}` by stripping dots from `SolutionName` (e.g., `Birthday.Wishlist` → `BirthdayWishlist`), used for database names and container names.
- Derive `{kebab-case-solution-name}` (e.g., `birthday-wishlist`).

### Step 2: Initialize Output Structure
Create the destination directory `_output/{SolutionName}/` and its `src/` and `tests/` directories. Backend test projects are always generated, including when `--no-frontend` is selected.

### Step 3: Copy & Adapt Local Development Files

Copy development configuration from the repository root to `_output/{SolutionName}/`:

1. **`.vscode/launch.json`**:
   - Update all references from `Template.Api` to `{SolutionName}.Api`.
   - Update DLL path:
     ```json
     "program": "${workspaceFolder}/src/{SolutionName}.Api/bin/Debug/net9.0/{SolutionName}.Api.dll"
     ```
2. **`.vscode/tasks.json`**:
   - Update project path in build/restore tasks:
     ```json
     "${workspaceFolder}/src/{SolutionName}.Api/{SolutionName}.Api.csproj"
     ```
   - Update any solution references from `ApiGenerator.sln` to `{SolutionName}.sln`.
3. **`.vscode/extensions.json`**: Copy as-is.
4. **`mongo-init/01-init.js`**:
   - Update database name to `{SanitizedSolutionName}Db`:
     ```javascript
     db = db.getSiblingDB('{SanitizedSolutionName}Db');
     ```
5. **`.env_template`**:
   - Update connection string database name:
     ```
     ConnectionStrings__DefaultConnection=mongodb://root:example@localhost:27017/{SanitizedSolutionName}Db?authSource=admin
     ```
6. **`docker-compose.yml`**:
   - Change service name from `template-api` to `{kebab-case-solution-name}-api`.
   - Change image name to `{kebab-case-solution-name}-api`.
   - Update Dockerfile build context to `./src/{SolutionName}.Api`.
   - Update MongoDB connection string / database environment variable to `{SanitizedSolutionName}Db`.
7. **`.dockerignore` & `.gitignore`**: Copy as-is.

### Step 4: Copy & Rebrand Template Projects

#### Backend Projects:
Copy project directories from `src/` to `_output/{SolutionName}/src/`:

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

- In all C# source files (`.cs`):
  - Replace `namespace Template.` with `namespace {SolutionName}.`
  - Replace `using Template.` with `using {SolutionName}.`
- In all `.csproj` files:
  - Update `ProjectReference` elements to point to sibling `{SolutionName}.*` projects (`../{SolutionName}.OtherProject/{SolutionName}.OtherProject.csproj`).
  - Update `<RootNamespace>` and `<AssemblyName>` where applicable.

#### Backend Test Projects:
Copy and adapt the three corresponding projects from the template root `tests/` directory:

| Template source | Generated destination |
|---|---|
| `tests/Template.Api.Tests` | `tests/{SolutionName}.Api.Tests` |
| `tests/Template.Application.Tests` | `tests/{SolutionName}.Application.Tests` |
| `tests/Template.Security.Tests` | `tests/{SolutionName}.Security.Tests` |

- Rename each test project and assembly to `{SolutionName}.Api.Tests`, `{SolutionName}.Application.Tests`, or `{SolutionName}.Security.Tests`.
- Replace `Template.` namespaces and `using` directives in test `.cs` files with `{SolutionName}.`.
- Repoint project references from the template projects to their generated counterparts under `src/`; because tests are under `tests/`, references to source projects traverse `..\..\src\{SolutionName}.{Project}\{SolutionName}.{Project}.csproj`.
- Preserve the xUnit, Moq, VSTest, TestHost, and coverage dependencies required by the template test suites. Adapt `tests/coverage.runsettings` to include only the generated API, Application, and Security assemblies. Do not include frontend or test assemblies in the production coverage denominator.
- Keep any test-only signing configuration ephemeral. Do not copy production secrets into generated test sources or settings.

#### Frontend Project (React):
When `includeFrontend = true`:
- Copy `src/Template.Frontend/Template.Frontend.React` to `src/{SolutionName}.Frontend.React`.
- In `package.json`: update `name` to `{kebab-case-solution-name}-frontend`.
- In `.env.example` and `.env.local`: ensure `NEXT_PUBLIC_API_BASE_URL=http://localhost:5000`.

#### Status Sample Cleanup:
- In backend: Remove `Template.Model/Status.cs`, `Template.Contract/Status.cs`, `StatusQueryHandler.cs`, `StatusCommandHandler.cs`, and `StatusMapper.cs`.
- In frontend: Remove sample status files:
  - `src/features/status/`
  - `app/status/`
  - `app/api/bff/status/`
  - Remove `status` entry from `src/shared/bff/endpoints.ts`, `src/modules/smartadmin/navigation.ts`, and `proxy.ts`.

### Step 5: Generate `{SolutionName}.sln`
Generate a standard .NET 9 solution file at the solution root containing the 8 production backend projects and all 3 backend test projects:
- `.Api`, `.Application`, `.Contract`, `.DatabaseFactory`, `.Infrastructure`, `.Model`, `.Repository`, `.Security`.
- Test projects: `{SolutionName}.Api.Tests`, `{SolutionName}.Application.Tests`, and `{SolutionName}.Security.Tests`.
- Organize production projects inside a solution folder named `src` and test projects inside a solution folder named `tests`.
- Note: The React frontend project is an npm workspace and is not part of the Visual Studio `.sln`.

### Step 6: Generate Schema Entities via `schema-mapper`
For each entity identified in the input JSON schema:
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
- [ ] Database name in `mongo-init/01-init.js` and `.env_template` matches `{SanitizedSolutionName}Db`.
- [ ] If `--no-frontend` was passed, no frontend directory exists.
- [ ] If frontend was created, `bffEndpoints`, `navigationItems`, and `proxy.ts` are wired for all entities.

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
  # 1. Start MongoDB and Backend API
  cd _output/{SolutionName}
  docker-compose up -d
  dotnet run --project src/{SolutionName}.Api

  # 2. Start Frontend (if included)
  cd src/{SolutionName}.Frontend.React
  npm install
  npm run dev
  ```
