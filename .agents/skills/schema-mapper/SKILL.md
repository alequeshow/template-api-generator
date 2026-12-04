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

---

## Type Mapping Reference

| JSON Schema Type / Format | C# Type | TypeScript Type | HTML Input Type | Nullability (C# / TS) | Default Assignment |
|---|---|---|---|---|---|
| `string` | `string` | `string` | `text` | `required string` / `string` (or `string?` / `string?`) | None |
| `string` (format: `email`) | `string` | `string` | `email` | `required string` / `string` (or `string?` / `string?`) | None |
| `string` (format: `date-time`) | `DateTime` | `string` | `datetime-local` | `DateTime` / `string` (or `DateTime?` / `string?`) | None |
| `string` (format: `date`) | `DateTime` | `string` | `date` | `DateTime` / `string` (or `DateTime?` / `string?`) | None |
| `number` | `decimal` | `number` | `number` (step `0.01`) | `decimal` / `number` (or `decimal?` / `number?`) | None |
| `integer` | `int` | `number` | `number` (step `1`) | `int` / `number` (or `int?` / `number?`) | None |
| `boolean` | `bool` | `boolean` | `checkbox` | `bool` / `boolean` | None |
| `array` (of primitives) | `List<T>` | `T[]` | dynamic list / tags | Non-null | `= [];` |
| `array` (of objects) | `List<NestedClass>` | `NestedType[]` | sub-form list | Non-null | `= [];` |
| `object` (nested) | `NestedClass` | `NestedType` | fieldset | `required NestedClass` (or `NestedClass?`) | None |

---

## Status Sample Cleanup:
Before starting the generation process, clean up the sample status entity from both backend and frontend to avoid conflicts with the new entities.

- Remove any references to `Status` in test files, including dedicated test files for the sample entity, to avoid test failures related to the removed sample entity.
- In backend: Remove `Template.Model/Status.cs`, `Template.Contract/Status.cs`, `StatusQueryHandler.cs`, `StatusCommandHandler.cs`, and `StatusMapper.cs`.
- In frontend: Remove sample status files:
  - `src/features/status/`
  - `app/status/`
  - `app/api/bff/status/`
  - Remove `status` entry from `src/shared/bff/endpoints.ts`, `src/modules/smartadmin/navigation.ts`, and `proxy.ts`.
- Remove any references to `Status` in routing, navigation, or other configuration files to ensure the sample entity is fully cleaned up.

## Layer-by-Layer Generation Rules

For every entity defined in the schema (e.g. `Wishlist`):

### 1. Model Layer (`{SolutionName}.Model/{EntityName}.cs`)

- **Base Class**: Must inherit from `EntityModel`.
- **Primary Key**: Do NOT redeclare `Id`; it is inherited from `EntityModel` as `string Id`.
- **Properties**:
  - Convert property names from camelCase / snake_case to **PascalCase**.
  - Add `required` keyword to properties listed in the schema's `required` array.
  - Mark properties NOT in `required` as nullable (`?`).
  - Arrays are initialized to empty list `= [];`.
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
            .WithTags("{EntityName}");

        app.MapGet("/{entityname}/{id}", (string id, {EntityName}QueryHandler handler, CancellationToken ct) =>
            ApiHandler.HandleEndpointAsync(async () =>
            {
                var result = await handler.HandleAsync(new QuerySingle<EntityContract>(id), ct);
                return Results.Ok(result);
            }))
            .WithTags("{EntityName}");

        app.MapPost("/{entityname}", ([FromBody] EntityContract payload, {EntityName}CommandHandler handler, CancellationToken ct) =>
            ApiHandler.HandleEndpointAsync(async () =>
            {
                var result = await handler.HandleAsync(new Command<EntityContract>(payload, CommandOperation.Create), ct);
                var created = ApiHandler.HandleResult(result);
                return Results.Created($"/{entityname}/{created.Id}", new Result<string>(created.Id));
            }))
            .WithTags("{EntityName}");

        app.MapPut("/{entityname}/{id}", (string id, [FromBody] EntityContract payload, {EntityName}CommandHandler handler, CancellationToken ct) =>
            ApiHandler.HandleEndpointAsync(async () =>
            {
                payload.Id = id;
                var result = await handler.HandleAsync(new Command<EntityContract>(payload, CommandOperation.Update), ct);
                ApiHandler.HandleResult(result);
                return Results.NoContent();
            }))
            .WithTags("{EntityName}");

        app.MapDelete("/{entityname}/{id}", (string id, {EntityName}CommandHandler handler, CancellationToken ct) =>
            ApiHandler.HandleEndpointAsync(async () =>
            {
                var payload = new EntityContract { Id = id /* initialize required schema properties as needed */ };
                var result = await handler.HandleAsync(new Command<EntityContract>(payload, CommandOperation.Delete), ct);
                ApiHandler.HandleResult(result);
                return Results.NoContent();
            }))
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
- **`{EntityName}Form.tsx`**: Controlled form with field inputs corresponding to schema properties, error state, and submit callback.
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

