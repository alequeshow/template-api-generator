---
name: schema-mapper
description: Maps JSON schema definitions into strongly-typed C# domain models, DTO contracts, CQRS handlers, API endpoint mappers, and React components/BFF routes across solution layers.
---

# Schema Mapper Skill

Use this skill to convert JSON schema definitions into clean, strongly-typed code across both the .NET backend layers and the Next.js/React frontend.

## Schema Input Structure

A JSON schema definition typically contains:
- `title`: Name of the entity in PascalCase (e.g., `Wishlist`, `Product`, `CustomerOrder`).
- `type`: Usually `"object"`.
- `properties`: Dictionary of property definitions.
- `required`: Array of property names that are mandatory.

Before mapping, validate each entity and property against the supported mapping table. If a construct is unsupported or ambiguous, do not silently approximate, drop constraints, or flatten semantics. Surface a concise diagnostic naming the schema file and entity/property path (for example, `$ref`, `oneOf`, `anyOf`, `allOf`, tuple arrays, unsupported formats/types, or ambiguous enum behavior), explain why it cannot be mapped safely, and stop mapping that entity until it is resolved by a separate approved implementation or revised schema.

The required/optional-to-C#/TypeScript mapping below is a code-generation convention, not full JSON Schema validation and does not guarantee exact schema conformance. For example, an optional string represented as a nullable C# property may accept an explicit JSON `null`, even when the schema allows omission but not `null`; TypeScript optional properties likewise do not provide runtime validation. Do not claim strict validation or exact conformance from these types alone. If the requirement is to reject all schema-invalid payloads (including nullability, formats, ranges, patterns, or other constraints), surface this limitation and stop before claiming completion unless corresponding runtime validation is actually implemented and tested.

The generated Contract DTO's `required` modifier and non-nullable declarations alone do not reject explicit JSON `null` at runtime. To prevent invalid handler calls, generate route-local checks in both POST and PUT for every schema-required nonnullable string and every nonnullable array property. For primitive arrays whose schema item type disallows null, also reject any null item (for example, `payload.Labels.Any(label => label is null)`). Return HTTP 400 before invoking the command handler; do not change shared authentication, global JSON options, or `ApiHandler` behavior. This focused guard does not provide complete JSON Schema validation.

---

## Type Mapping Reference

| JSON Schema Type / Format | C# Type | TypeScript Type | HTML Input Type | Nullability (C# / TS) | Default Assignment |
|---|---|---|---|---|---|
| `string` | `string` | `string` | `text` | `required string` / `string` (or `string?` / `string?`) | None |
| `string` (format: `email`) | `string` | `string` | `email` | `required string` / `string` (or `string?` / `string?`) | None |
| `string` (format: `date-time`) | `DateTime` | `string` | precision-preserving text input | `DateTime` / `string` (or `DateTime?` / `string?`) | None |
| `string` (format: `date`) | `DateTime` | `string` | `date` | `DateTime` / `string` (or `DateTime?` / `string?`) | None |
| `number` | `decimal` | `number` | `number` (step `0.01`) | `decimal` / `number` (or `decimal?` / `number?`) | None |
| `integer` | `int` | `number` | `number` (step `1`) | `int` / `number` (or `int?` / `number?`) | None |
| `boolean` | `bool` (or `bool?`) | `boolean` (or optional `boolean`) | checkbox (tri-state when optional) | `bool` / `boolean` (or nullable/optional) | None |
| `array` (of primitives) | `List<T>` | `T[]` | per-item dynamic list (no delimiter encoding) | Non-null | `= [];` |
| `array` (of objects) | `List<NestedClass>` | `NestedType[]` | sub-form list | Non-null | `= [];` |
| `object` (nested) | `NestedClass` | `NestedType` | fieldset | `required NestedClass` (or `NestedClass?`) | None |

### `additionalProperties`

- When the schema object explicitly declares `"additionalProperties": false`, support it on the corresponding contract POCO by adding
  `using System.Text.Json.Serialization;` and
  `[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]` immediately before the contract class declaration.
  ```csharp
  using System.Text.Json.Serialization;

  [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
  public class WishlistItem
  {
      // properties declared by the schema
  }
  ```
  Apply this to the top-level DTO and to each corresponding nested contract class whose own schema explicitly sets `additionalProperties: false`.
- Add an API mapper test that posts a known payload plus an unknown property and verifies the HTTP request is rejected (typically `400 Bad Request`) and no create/update repository operation occurs.
- When `additionalProperties` is absent or defaults to no restriction, emit no attribute and preserve the default JSON behavior.
- `additionalProperties: true` is permitted only as the default/unrestricted behavior and requires no annotation.
- Any schema-valued `additionalProperties` definition (for example, `"additionalProperties": { "type": "string" }`) is unsupported; report the schema file and object/property path and do not silently implement a dictionary or drop the constraint.

---

## Status Sample Cleanup:
Cleanup is permitted only during generation into a freshly bootstrapped `_output/{SolutionName}/` base. Before removing anything, confirm this is the current run's fresh bootstrap output and verify the exact template sample assets and references listed below are present. Remove only those positively identified template sample assets/references; this is not a general cleanup rule.

- Remove the backend sample assets `{SolutionName}.Model/Status.cs`, `{SolutionName}.Contract/Status.cs`, `StatusQueryHandler.cs`, `StatusCommandHandler.cs`, and `StatusMapper.cs`.
- Remove the known sample frontend assets:
  - `src/features/status/`
  - `app/status/`
  - `app/api/bff/status/`
- Remove targeted sample references from copied registration/wiring files and the known Status test fixture files. Also remove the dedicated `Status` API/Application tests and frontend status test assets.
- Specifically inspect and clean `tests/{SolutionName}.Api.Tests/TestHost/TestApiHost.cs`: remove the sample `Model.Status` object, `IRepository<Model.Status, string>` mock/setup, and `StatusQueryHandler` / `StatusCommandHandler` registrations. Do not remove the status field or enum in `UserRegistrationStatus` tests, authentication registration results, HTTP status assertions, or other unrelated status concepts.
- Specifically inspect `tests/{SolutionName}.Application.Tests/Extensions/ServiceCollectionExtensionsTests.cs`: remove assertions and type references for the sample `StatusQueryHandler` / `StatusCommandHandler`; retain assertions for `UserQueryHandler`, `UserCommandHandler`, validators, authentication services, and schema-generated handlers as applicable.
- Preserve unrelated `Status` names used by authentication or registration results, HTTP status metadata, authorization, and generic UI/session state. Do not blind-replace or globally delete every `Status` token.
- Preserve existing authentication tests and auth metadata; Status cleanup must not reduce coverage or alter `/auth/*`, `User`, or `UserAccessInfo` behavior.
- When mapping into an existing or nonfresh solution, do not delete, rename, or rewrite any `Status` assets, registrations, fixtures, or routes automatically. Treat them as user-owned. If the requested schema entity or generated route/registration collides with existing `Status` code, preserve the current files, explain the exact collision, and ask how to proceed before making conflicting changes.
- If freshness or template ownership cannot be confirmed, do not clean up; report the ambiguity and ask before any destructive action.

## Layer-by-Layer Generation Rules

For every entity defined in the schema (e.g. `Wishlist`):

### 1. Model Layer (`{SolutionName}.Model/{EntityName}.cs`)

- **Base Class**: Must inherit from `EntityModel`.
- **Primary Key**: Do NOT redeclare `Id`; it is inherited from `EntityModel` as `string Id`.
- **Properties**:
  - Convert property names from camelCase / snake_case to **PascalCase**.
  - Add `required` keyword to properties listed in the schema's `required` array.
  - Mark properties NOT in `required` as nullable (`?`) unless the template's established conventions require a non-null collection or value object.
  - Primitive and object properties that are absent from `required` must be nullable in C# and optional in TypeScript.
  - Arrays are non-null collection properties initialized to empty list `= [];`; map requiredness on array item types, not by making the collection nullable.
  - Nested objects become separate classes declared in the same file or adjacent files.

#### Example:
```csharp
namespace {SolutionName}.Model;

public class Wishlist : EntityModel
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public decimal TargetAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<WishlistItem> Items { get; set; } = [];
}

public class WishlistItem
{
    public required string ProductId { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
}
```

---

### 2. Contract Layer (`{SolutionName}.Contract/{EntityName}.cs`)

- **Pure POCO**: Standalone DTO; does NOT inherit from `EntityModel`.
- **Nullable Id**: Always include `public string? Id { get; set; }`. This allows the DTO to be sent in POST requests before an ID has been generated.
- **Properties**: Mirror properties from the Model, using matching C# types.
- **Nested Classes**: Define corresponding DTO classes for nested structures.

#### Example:
```csharp
namespace {SolutionName}.Contract;

public class Wishlist
{
    public string? Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public decimal TargetAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<WishlistItem> Items { get; set; } = [];
}

public class WishlistItem
{
    public required string ProductId { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
}
```

---

### 3. Repository Layer (`{SolutionName}.Repository`)

Entities are stored via the generic repository pattern backed by MongoDB. Simply register the entity in `{SolutionName}.Repository/Extensions/ServiceCollectionExtensions.cs`:

```csharp
services
    .ConfigureMongoDatabase()
    .AddMongoRepository<{EntityName}>();
```

---

### 4. Application Layer (`{SolutionName}.Application/Handlers/`)

Create two handlers for each entity:

#### Query Handler: `{EntityName}QueryHandler.cs`
Implements both `IQueryHandler<QuerySingle<EntityContract>, EntityContract>` and `IQueryHandler<QueryMany<EntityContract>, List<EntityContract>>`, where `EntityContract` is the generated Contract DTO and the repository stores the Model entity:

```csharp
using {SolutionName}.Application.Queries;
using {SolutionName}.Application.Interfaces.Handlers;
using EntityContract = {SolutionName}.Contract.{EntityName};
using EntityModel = {SolutionName}.Model.{EntityName};
using {SolutionName}.Model.Interfaces;
using {SolutionName}.Infrastructure.Exceptions;

namespace {SolutionName}.Application.Handlers;

public class {EntityName}QueryHandler(IRepository<EntityModel, string> repository) :
    IQueryHandler<QuerySingle<EntityContract>, EntityContract>,
    IQueryHandler<QueryMany<EntityContract>, List<EntityContract>>
{
    public async Task<EntityContract> HandleAsync(QuerySingle<EntityContract> query, CancellationToken cancellationToken = default)
    {
        var model = await repository.GetByIdAsync(query.Id) ?? throw new ResourceNotFoundException();
        return MapToContract(model);
    }

    public async Task<List<EntityContract>> HandleAsync(QueryMany<EntityContract> query, CancellationToken cancellationToken = default)
    {
        var models = await repository.ListAsync(_ => true);
        return [.. models.Select(MapToContract)];
    }

    private static EntityContract MapToContract(EntityModel model) => new()
    {
        Id = model.Id,
        // Map each schema property, including nested values and collections.
    };
}
```

#### Command Handler: `{EntityName}CommandHandler.cs`
Implements `ICommandHandler<Command<EntityContract>, EntityContract>`. Map all schema properties between the contract DTO and model using the same nullability/type rules as the Model and Contract layers:

```csharp
using {SolutionName}.Application.Commands;
using {SolutionName}.Contract.Common;
using {SolutionName}.Application.Interfaces.Handlers;
using EntityContract = {SolutionName}.Contract.{EntityName};
using EntityModel = {SolutionName}.Model.{EntityName};
using {SolutionName}.Model.Interfaces;
using {SolutionName}.Infrastructure.Exceptions;

namespace {SolutionName}.Application.Handlers;

public class {EntityName}CommandHandler(IRepository<EntityModel, string> repository) :
    ICommandHandler<Command<EntityContract>, EntityContract>
{
    public async Task<Result<EntityContract>> HandleAsync(Command<EntityContract> command, CancellationToken cancellationToken = default)
    {
        switch (command.Operation)
        {
            case CommandOperation.Create:
                var created = await repository.AddAsync(MapToModel(command.Value));
                command.Value.Id = created.Id;
                break;
            case CommandOperation.Update:
                var existing = await repository.GetByIdAsync(command.Value.Id!) ?? throw new ResourceNotFoundException();
                MapToModel(command.Value, existing);
                await repository.UpdateAsync(existing);
                break;
            case CommandOperation.Delete:
                await repository.DeleteAsync(command.Value.Id!);
                break;
            default:
                throw new NotSupportedException($"Operation {command.Operation} is not supported.");
        }

        return new Result<EntityContract>(command.Value);
    }

    private static EntityModel MapToModel(EntityContract value) => new()
    {
        Id = null!,
        // Map each schema property, including nested values and collections.
    };

    private static void MapToModel(EntityContract value, EntityModel model)
    {
        // Copy each schema property to the existing model.
    }
}
```

#### Handler Registration:
In `{SolutionName}.Application/Extensions/ServiceCollectionExtensions.cs`:
```csharp
services.AddScoped<{EntityName}QueryHandler>();
services.AddScoped<{EntityName}CommandHandler>();
```

---

### 5. API Layer (`{SolutionName}.Api/Extensions/EndpointMappers/`)

Create `{EntityName}Mapper.cs` with collection/item GET, POST, PUT, and DELETE endpoints using the existing template contracts: `ApiHandler.HandleEndpointAsync`, `Results`, `QuerySingle<T>(id)`, `QueryMany<T>()`, `Command<T>(value, operation)`, and `ApiHandler.HandleResult`. Use the Contract DTO at the HTTP boundary and preserve the template's current authorization metadata pattern; test generation MUST NOT change route security behavior. Routes use the lowercase singular entity name.

Match the Status mapper's protection and metadata conventions: every CRUD route is `.RequireAuthorization()`, and each route should have a stable `WithName`, `Produces`, and `Produces<ErrorResult>` metadata as appropriate. POST returns `Results.Created(location, created.Id)` as the created string ID, matching the existing Status endpoint; do not silently change it to an entity object or an arbitrary wrapper.

In the POST and PUT route bodies, replace `Name` and `Labels` below with every applicable property from the actual schema (required nonnullable strings and all nonnullable arrays):

For the DELETE template below, initialize every property declared with C# `required` in the generated contract, not only `Id`. The DELETE operation only uses `Id`; the remaining values are compile-safe construction defaults and must not change the HTTP contract or be sent by the caller. Use the following type-specific defaults:
- `string`: `string.Empty`
- `decimal`: `0m`
- `int`: `0`
- `bool`: `false`
- `DateTime`: `default`
- collection: `=[]`
- nested contract: construct a nested instance and initialize each of its `required` members recursively

Enumerate required contract properties from the actual schema before emitting the mapper. Do not leave an explanatory comment or a placeholder such as `/* initialize required properties */` in the final generated code. For example, if `Title`, `Quantity`, and `Items` are required, emit `Title = string.Empty`, `Quantity = 0`, and `Items = []` instead of only `Id = id`. Add or update a generated-route compile test for DELETE so missing required-member initialization is caught.

```csharp
using {SolutionName}.Api.Handlers;
using {SolutionName}.Application.Commands;
using {SolutionName}.Application.Handlers;
using {SolutionName}.Application.Queries;
using {SolutionName}.Contract.Common;
using EntityContract = {SolutionName}.Contract.{EntityName};
using Microsoft.AspNetCore.Mvc;

namespace {SolutionName}.Api.Extensions.EndpointMappers;

public static class {EntityName}Mapper
{
    public static WebApplication Map{EntityName}Endpoint(this WebApplication app)
    {
        app.MapGet("/{entityname}", ({EntityName}QueryHandler handler, CancellationToken ct) =>
            ApiHandler.HandleEndpointAsync(async () =>
            {
                var result = await handler.HandleAsync(new QueryMany<EntityContract>(), ct);
                return Results.Ok(result);
            }))
            .RequireAuthorization()
            .WithName("Get{EntityName}")
            .Produces<IEnumerable<EntityContract>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .WithTags("{EntityName}");

        app.MapGet("/{entityname}/{id}", (string id, {EntityName}QueryHandler handler, CancellationToken ct) =>
            ApiHandler.HandleEndpointAsync(async () =>
            {
                var result = await handler.HandleAsync(new QuerySingle<EntityContract>(id), ct);
                return Results.Ok(result);
            }))
            .RequireAuthorization()
            .WithName("Get{EntityName}ById")
            .Produces<EntityContract>(StatusCodes.Status200OK)
            .Produces<ErrorResult>(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .WithTags("{EntityName}");

        app.MapPost("/{entityname}", ([FromBody] EntityContract payload, {EntityName}CommandHandler handler, CancellationToken ct) =>
            ApiHandler.HandleEndpointAsync(async () =>
            {
                if (payload.Name is null ||
                    payload.Labels is null ||
                    payload.Labels.Any(label => label is null))
                {
                    return Results.BadRequest(ApiHandler.MapErrorResult("Required string and array fields cannot be null."));
                }

                var result = await handler.HandleAsync(new Command<EntityContract>(payload, CommandOperation.Create), ct);
                var created = ApiHandler.HandleResult(result);
                return Results.Created($"/{entityname}/{created.Id}", created.Id);
            }))
            .RequireAuthorization()
            .WithName("Add{EntityName}")
            .Produces<string>(StatusCodes.Status201Created)
            .Produces<ErrorResult>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .WithTags("{EntityName}");

        app.MapPut("/{entityname}/{id}", (string id, [FromBody] EntityContract payload, {EntityName}CommandHandler handler, CancellationToken ct) =>
            ApiHandler.HandleEndpointAsync(async () =>
            {
                if (payload.Name is null ||
                    payload.Labels is null ||
                    payload.Labels.Any(label => label is null))
                {
                    return Results.BadRequest(ApiHandler.MapErrorResult("Required string and array fields cannot be null."));
                }

                payload.Id = id;
                var result = await handler.HandleAsync(new Command<EntityContract>(payload, CommandOperation.Update), ct);
                ApiHandler.HandleResult(result);
                return Results.NoContent();
            }))
            .RequireAuthorization()
            .WithName("Update{EntityName}")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResult>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResult>(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .WithTags("{EntityName}");

        app.MapDelete("/{entityname}/{id}", (string id, {EntityName}CommandHandler handler, CancellationToken ct) =>
            ApiHandler.HandleEndpointAsync(async () =>
            {
                var payload = new EntityContract
                {
                    Id = id,
                    // Initialize every actual required member, for example:
                    // RequiredString = string.Empty,
                    // RequiredNumber = 0,
                    // RequiredDecimal = 0m,
                    // RequiredBoolean = false,
                    // RequiredDateTime = default,
                    // RequiredList = [],
                    // RequiredNested = new RequiredNestedContract
                    // {
                    //     RequiredNestedString = string.Empty
                    // }
                };
                var result = await handler.HandleAsync(new Command<EntityContract>(payload, CommandOperation.Delete), ct);
                ApiHandler.HandleResult(result);
                return Results.NoContent();
            }))
            .RequireAuthorization()
            .WithName("Delete{EntityName}")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResult>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResult>(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .WithTags("{EntityName}");

        return app;
    }
}
```

#### Registration:
In `{SolutionName}.Api/Extensions/WebApplicationExtensions.cs`:
```csharp
app.Map{EntityName}Endpoint();
```

### 6. Backend Test Projects

The project-generation workflow creates three xUnit test projects under root `tests/`: `{SolutionName}.Api.Tests`, `{SolutionName}.Application.Tests`, and `{SolutionName}.Security.Tests`. For every entity from every input schema, add its own query-handler, command-handler, and mapper tests to the existing Application/API test projects using Moq `Mock<T>` for replaceable dependencies; do not create a project per entity. Account for all entities regardless of their number, and add meaningful tests in the corresponding backend test project for any other generated behavior-bearing classes associated with each entity. Do not add trivial tests solely for properties of data-only models or DTOs.

Frontend test assets are not part of the base scaffold or schema mapping output: do not copy, generate, or adapt frontend unit, E2E, visual snapshot, or Playwright test assets. Generate and retain backend tests only, even when the React frontend is enabled.

#### Application handler tests

Generate `{EntityName}QueryHandlerTests.cs` and `{EntityName}CommandHandlerTests.cs` under `{SolutionName}.Application.Tests/Handlers/`.

- Instantiate the real generated handler and mock `IRepository<{SolutionName}.Model.{EntityName}, string>` with Moq.
- Query tests cover single-item and collection mapping; assert the existing not-found behavior for a missing item.
- Command tests cover create (including returned/generated ID), update, delete, repository interactions, and unsupported operations. Cover update of a missing entity where the generated handler throws the existing resource-not-found exception.
- Use representative schema values for required, optional, nested, and collection properties. Do not write tests that only assert plain property getters/setters.
- Match method names, records, result wrappers, and cancellation behavior to the current source contracts (`HandleAsync`, `Command<T>.Value`, `Result<T>`, and the repository interface). Do not mock concrete non-virtual handlers.

#### API route tests

Generate `{EntityName}MapperTests.cs` under `{SolutionName}.Api.Tests/Endpoints/`.

- Use `Microsoft.AspNetCore.TestHost` with a test-built `WebApplication`; invoke the generated mapper extension and register real generated handlers with Moq-backed repositories.
- Exercise collection/item reads, create, update, and delete through HTTP requests. Assert status codes, representative JSON/result payloads, and relevant repository calls.
- Cover missing-resource and collaborator/application errors according to the generated handler and `ApiHandler` behavior. Preserve, and test where relevant, the existing mapper authorization configuration rather than changing it for testability.
- When the entity or nested contract schema explicitly declares `additionalProperties: false`, include an HTTP test that sends an unknown property and asserts rejection (typically `400 Bad Request`) with no create/update repository call.
- For each schema-required nonnullable string and each nonnullable array property, add focused HTTP tests for POST and PUT payloads that explicitly set the property to `null`; assert `400 Bad Request` and verify the corresponding repository Add/Update call does not occur. The generated mapper must perform these checks locally before calling the command handler.
- For each primitive array whose schema item type disallows null, add focused POST and PUT HTTP tests with a `null` array element; assert `400 Bad Request` and verify the corresponding repository Add/Update call does not occur. Generate a route-local `Any(item => item is null)` check before handler invocation.
- Run without MongoDB, network services, or the frontend. The same tests are generated when `--no-frontend` is selected.

If coverage is collected, the combined coverage report must include schema-generated handlers/mappers compiled into the in-scope Application/API assemblies; never exclude production source merely because it was generated. No generated-solution coverage threshold is required.

---

### 7. Frontend Layer (`Template.Frontend.React`)

When frontend generation is enabled, generate the following components inside `src/{SolutionName}.Frontend.React`:

#### Part A: BFF Server Route Handlers

1. **`app/api/bff/{entityname}/route.ts`**:
```typescript
import { NextRequest, NextResponse } from "next/server";
import { assertCsrfToken } from "@/shared/bff/server/cookies";
import { callBackendAuthorized, toProxyResponse } from "@/shared/bff/server/proxyAuth";

export async function GET(request: NextRequest) {
  const { response, updatedTokens } = await callBackendAuthorized(request, "/{entityname}", {
    method: "GET",
  });
  return toProxyResponse(response, updatedTokens);
}

export async function POST(request: NextRequest) {
  const csrfError = assertCsrfToken(request);
  if (csrfError) {
    return NextResponse.json({ message: csrfError }, { status: 403 });
  }

  const payload = await request.text();
  const { response, updatedTokens } = await callBackendAuthorized(request, "/{entityname}", {
    method: "POST",
    body: payload,
  });
  return toProxyResponse(response, updatedTokens);
}
```

2. **`app/api/bff/{entityname}/[id]/route.ts`**:
```typescript
import { NextRequest, NextResponse } from "next/server";
import { assertCsrfToken } from "@/shared/bff/server/cookies";
import { callBackendAuthorized, toProxyResponse } from "@/shared/bff/server/proxyAuth";

type Params = {
  params: Promise<{ id: string }>;
};

export async function GET(request: NextRequest, { params }: Params) {
  const { id } = await params;
  const { response, updatedTokens } = await callBackendAuthorized(request, `/{entityname}/${id}`, {
    method: "GET",
  });
  return toProxyResponse(response, updatedTokens);
}

export async function PUT(request: NextRequest, { params }: Params) {
  const csrfError = assertCsrfToken(request);
  if (csrfError) {
    return NextResponse.json({ message: csrfError }, { status: 403 });
  }

  const payload = await request.text();
  const { id } = await params;
  const { response, updatedTokens } = await callBackendAuthorized(request, `/{entityname}/${id}`, {
    method: "PUT",
    body: payload,
  });
  return toProxyResponse(response, updatedTokens);
}

export async function DELETE(request: NextRequest, { params }: Params) {
  const csrfError = assertCsrfToken(request);
  if (csrfError) {
    return NextResponse.json({ message: csrfError }, { status: 403 });
  }

  const { id } = await params;
  const { response, updatedTokens } = await callBackendAuthorized(request, `/{entityname}/${id}`, {
    method: "DELETE",
  });
  return toProxyResponse(response, updatedTokens);
}
```

3. **Register in `src/shared/bff/endpoints.ts`**:
```typescript
export const bffEndpoints = {
  // ... existing endpoints
  {entityname}: "/api/bff/{entityname}",
} as const;
```

---

#### Part B: Feature Module (`src/features/{entityname}/`)

1. **`src/features/{entityname}/types.ts`**:
```typescript
export type {EntityName}Item = {
  id?: string;
  // properties mapped from JSON schema
  title: string;
  description?: string;
  createdAt: string;
};
```

2. **`src/features/{entityname}/api.ts`**:
```typescript
import { bffEndpoints } from "@/shared/bff/endpoints";
import { readCsrfTokenFromDocument } from "@/shared/utils/csrf";
import type { {EntityName}Item } from "@/features/{entityname}/types";

async function performApiRequest(path: string, init?: RequestInit): Promise<Response> {
  const response = await fetch(path, {
    ...init,
    credentials: "include",
    headers: {
      "content-type": "application/json",
      ...(init?.method && init.method !== "GET" ? { "x-csrf-token": readCsrfTokenFromDocument() } : {}),
      ...(init?.headers ?? {}),
    },
    cache: "no-store",
  });

  if (!response.ok) {
    throw new Error(`Request failed with status ${response.status}`);
  }

  return response;
}

async function apiRequestJson<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await performApiRequest(path, init);
  return response.json() as Promise<T>;
}

async function apiRequestText(path: string, init?: RequestInit): Promise<string> {
  const response = await performApiRequest(path, init);
  if (response.status === 204) {
    return "";
  }
  return response.text();
}

async function apiRequestNoContent(path: string, init?: RequestInit): Promise<void> {
  await performApiRequest(path, init);
}

export function get{EntityName}List() {
  return apiRequestJson<{EntityName}Item[]>(bffEndpoints.{entityname}, { method: "GET" });
}

export function get{EntityName}ById(id: string) {
  return apiRequestJson<{EntityName}Item>(`${bffEndpoints.{entityname}}/${id}`, { method: "GET" });
}

export function create{EntityName}(payload: {EntityName}Item) {
  return apiRequestText(bffEndpoints.{entityname}, {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function update{EntityName}(id: string, payload: {EntityName}Item) {
  return apiRequestNoContent(`${bffEndpoints.{entityname}}/${id}`, {
    method: "PUT",
    body: JSON.stringify({ ...payload, id }),
  });
}

export function delete{EntityName}(id: string) {
  return apiRequestNoContent(`${bffEndpoints.{entityname}}/${id}`, {
    method: "DELETE",
  });
}
```

3. **`src/features/{entityname}/constants.ts`**:
```typescript
export const {ENTITY_NAME}_MODAL_TIMEOUT_MS = 2500;
```

4. **`src/features/{entityname}/hooks/use{EntityName}.ts`**:
```typescript
"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  create{EntityName},
  delete{EntityName},
  get{EntityName}ById,
  get{EntityName}List,
  update{EntityName},
} from "@/features/{entityname}/api";
import type { {EntityName}Item } from "@/features/{entityname}/types";

const {entityname}ListQueryKey = ["{entityname}", "list"] as const;

export function use{EntityName}ListQuery() {
  return useQuery({
    queryKey: {entityname}ListQueryKey,
    queryFn: get{EntityName}List,
  });
}

export function use{EntityName}ByIdQuery(id?: string) {
  const normalizedId = id ?? "";
  return useQuery({
    queryKey: ["{entityname}", "item", normalizedId],
    queryFn: () => get{EntityName}ById(normalizedId),
    enabled: normalizedId.length > 0,
  });
}

export function useCreate{EntityName}Mutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload: {EntityName}Item) => create{EntityName}(payload),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: {entityname}ListQueryKey });
    },
  });
}

export function useUpdate{EntityName}Mutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: {EntityName}Item }) => update{EntityName}(id, payload),
    onSuccess: async (_, variables) => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: {entityname}ListQueryKey }),
        queryClient.invalidateQueries({ queryKey: ["{entityname}", "item", variables.id] }),
      ]);
    },
  });
}

export function useDelete{EntityName}Mutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => delete{EntityName}(id),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: {entityname}ListQueryKey });
    },
  });
}
```

5. **`src/features/{entityname}/components/`**:
- **`{EntityName}Form.tsx`**: Controlled form with field inputs corresponding to schema properties, error state, and submit callback. Form state and conversion to/from the API DTO must preserve every schema-valid value without lossy roundtrips:
  - For arrays of strings, represent each element independently (add/remove item controls or an equivalent lossless editor). Never serialize by comma-joining or parse by comma-splitting; commas and empty strings are valid values, and `[]` must remain distinct from `[""]`.
  - On edit, do not trim or coerce schema-valid strings; preserve whitespace and distinguish an empty optional string (`""`) from an unset/omitted value.
  - For optional booleans, retain three states: unset, `true`, and `false`. Use a tri-state control (for example, an explicit unset/true/false select or a checkbox with a clear action). Omit the field from the request only when unset; preserve and submit `false` explicitly.
  - For `date-time` values, preserve the original ISO string including seconds, fractional seconds, and timezone/offset during edit/load/submit. Do not round-trip through JavaScript `Date`, `toISOString()`, or a minute-precision `datetime-local` value if that changes precision or offset. Use a text-based ISO editor or another control that demonstrably retains the complete value.
  - Before completing frontend mapping, verify representative roundtrips for string-array values containing commas and empty strings, optional boolean unset versus false, and a date-time with seconds, fractional precision, and offset. The generated-solution policy remains backend-tests-only; do not create frontend test assets for these checks.
- **`{EntityName}CreateCard.tsx`**: Renders `{EntityName}Form`, calls `useCreate{EntityName}Mutation()`, displays `Modal` for success/error feedback, and navigates back to `/{entityname}` on success.
- **`{EntityName}EditCard.tsx`**: Loads item with `use{EntityName}ByIdQuery(id)`, renders `{EntityName}Form` populated with initial values, calls `useUpdate{EntityName}Mutation()`, and displays feedback modals.
- **`{EntityName}ListTable.tsx`**: Displays a responsive, paginated table using `use{EntityName}ListQuery()` with search filter, sort, delete action modal, and action links to `/{entityname}/create` and `/{entityname}/edit/{id}`.

---

#### Part C: Next.js App Router Pages (`app/{entityname}/`)

1. **`app/{entityname}/page.tsx`**:
```tsx
import { {EntityName}ListTable } from "@/features/{entityname}/components/{EntityName}ListTable";
import { AppShell } from "@/modules/smartadmin/components/AppShell";
import { PageContainer } from "@/modules/smartadmin/components/PageContainer";

export default function {EntityName}Page() {
  return (
    <AppShell>
      <PageContainer
        title="{EntityName}"
        subtitle="Manage {entityname} entries"
        breadcrumbs={[{ label: "Dashboard", href: "/" }, { label: "{EntityName}" }]}
      >
        <{EntityName}ListTable />
      </PageContainer>
    </AppShell>
  );
}
```

2. **`app/{entityname}/create/page.tsx`**:
```tsx
import { {EntityName}CreateCard } from "@/features/{entityname}/components/{EntityName}CreateCard";
import { AppShell } from "@/modules/smartadmin/components/AppShell";
import { PageContainer } from "@/modules/smartadmin/components/PageContainer";

export default function {EntityName}CreatePage() {
  return (
    <AppShell>
      <PageContainer
        title="Create {EntityName}"
        subtitle="Create a new {entityname} entry"
        breadcrumbs={[
          { label: "Dashboard", href: "/" },
          { label: "{EntityName}", href: "/{entityname}" },
          { label: "Create" },
        ]}
      >
        <{EntityName}CreateCard />
      </PageContainer>
    </AppShell>
  );
}
```

3. **`app/{entityname}/edit/[id]/page.tsx`**:
```tsx
import { {EntityName}EditCard } from "@/features/{entityname}/components/{EntityName}EditCard";
import { AppShell } from "@/modules/smartadmin/components/AppShell";
import { PageContainer } from "@/modules/smartadmin/components/PageContainer";

export default async function {EntityName}EditPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;

  return (
    <AppShell>
      <PageContainer
        title="Edit {EntityName}"
        subtitle="Update an existing {entityname} entry"
        breadcrumbs={[
          { label: "Dashboard", href: "/" },
          { label: "{EntityName}", href: "/{entityname}" },
          { label: "Edit" },
        ]}
      >
        <{EntityName}EditCard id={id} />
      </PageContainer>
    </AppShell>
  );
}
```

---

#### Part D: Navigation & Security Registration

1. **`src/modules/smartadmin/navigation.ts`**:
   Add a link to the navigation bar:
   ```typescript
   { label: "{EntityName}", href: "/{entityname}" },
   ```

2. **`proxy.ts`**:
   Add the path to `protectedPrefixes` to guard it with authentication:
   ```typescript
   const protectedPrefixes = ["/auth", "/{entityname}"];
   ```

---

## Value Objects Pattern in Domain

Value Objects are used in the domain model to encapsulate and enforce invariants on primitive types.

### Domain Model vs Contract POCO
- **In `{SolutionName}.Model`**: Use C# records with initialization, validation, and domain behavior.
  - `PersonName(FirstName, LastName)`
  - `Email(Value)`: Normalizes email to lowercase.
  - `UserIdentifier(Identifier)`: Normalizes identifier to lowercase.
  - `ActiveInfo()`: Encapsulates `IsActive`, `IsActiveFrom`, `DeactivatedSince`, with `Activate()` and `Deactivate()` methods.
- **In `{SolutionName}.Contract`**: Flattened representation for JSON serialization over the wire.
  - E.g. `User.cs` in Contract exposes plain strings: `FirstName`, `LastName`, `Email`, `UserIdentifier`, and `IsActive` boolean.

