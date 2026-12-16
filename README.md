# Template API Generator

Welcome! I created this repository as both a working reference template and a starting point for generating domain-specific solutions from JSON schemas.

- As a **working reference**, it demonstrates a layered .NET 10 API with MongoDB, CQRS, authentication, and a Next.js/React frontend.
- As a **solution generator**, it gives you repository skills and JSON schemas to scaffold domain-specific solutions without changing the reference application.

If you'd like to explore the architecture and layer responsibilities in more detail, see [.agents/project-structure.md](.agents/project-structure.md).

## Project map

Here's where you can find the main parts of the repository:

- **Backend:** [src/Template.Api](src/Template.Api), [src/Template.Application](src/Template.Application), [src/Template.Contract](src/Template.Contract), [src/Template.Model](src/Template.Model), [src/Template.Repository](src/Template.Repository), [src/Template.DatabaseFactory](src/Template.DatabaseFactory), [src/Template.Infrastructure](src/Template.Infrastructure), and [src/Template.Security](src/Template.Security)
- **Frontend:** [src/Template.Frontend/Template.Frontend.React](src/Template.Frontend/Template.Frontend.React) for the Next.js/React application and [src/Template.Frontend/Template.MonsterAdmin](src/Template.Frontend/Template.MonsterAdmin) for shared reference theme assets
- **Development and samples:** [.agents](.agents) for repository guidance and skills, [.vscode](.vscode) for editor configuration, [mongo-init](mongo-init) for MongoDB initialization, [docker-compose.yml](docker-compose.yml) for local services, and [sample-schemas](sample-schemas) for generation examples
- **Contributor guidance:** [.agents/README.md](.agents/README.md)

## Run the reference application locally

To run the reference application, you'll need:

- .NET 10 SDK
- Docker with Docker Compose
- Node.js and npm

## Verify the backend

From the repository root, restore, build, and run all backend test suites:

```text
dotnet restore ApiGenerator.sln
dotnet build ApiGenerator.sln --no-restore
dotnet test ApiGenerator.sln --no-build
```

1. Copy [.env_template](.env_template) to `.env` and provide your local-only MongoDB and JWT values. Docker Compose requires `MONGO_LOCAL_PASSWORD` and `JWT_SECRET`; never commit `.env` or its secret values.
2. From the repository root, start MongoDB and the API:

   ```text
   docker compose up --build
   ```

   2.1. Whenever you change the api and want to recreate the container with the updated change, use:
   ```text
   docker compose up -d --build --force-recreate --no-deps api
   ```

   You can reach the API at `http://localhost:5203`.

3. For the frontend, copy [src/Template.Frontend/Template.Frontend.React/.env.example](src/Template.Frontend/Template.Frontend.React/.env.example) to `.env.local`. Set `NEXT_PUBLIC_API_BASE_URL=http://localhost:5203` for Docker Compose, then follow [src/Template.Frontend/Template.Frontend.React/README.md](src/Template.Frontend/Template.Frontend.React/README.md) for installation and available scripts.

## Generate a solution

You don't need to generate a solution to run the reference application. If you want to create your own solution from a JSON schema, here's where to start:

- Follow [.agents/skills/generate-project/SKILL.md](.agents/skills/generate-project/SKILL.md) for project scaffolding.
- Follow [.agents/skills/schema-mapper/SKILL.md](.agents/skills/schema-mapper/SKILL.md) for mapping schemas across the domain, contracts, handlers, API, and frontend.
- Use an example from [sample-schemas](sample-schemas) as schema input.

## Spec Kit workflow

I use [Spec Kit](https://github.com/github/spec-kit) to guide feature development in this repository. If you'd like to contribute, the sequence in [.agents/README.md](.agents/README.md) is:

1. `/speckit-specify` - define the feature outcome and acceptance criteria.
2. `/speckit-clarify` - resolve important ambiguity.
3. `/speckit-plan` - design against the repository constitution and architecture.
4. `/speckit-checklist` - review requirements quality.
5. `/speckit-tasks` - create the implementation task list.
6. `/speckit-analyze` - check spec, plan, and task consistency.
7. `/speckit-implement` - implement and validate the approved tasks.
8. `/speckit-converge` - identify and address remaining work.

## Live example

I built my portfolio, [alequeshow.dev](https://alequeshow.dev), using this template. You can visit it to see a live example.
