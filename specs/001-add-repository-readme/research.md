# Research: Add Repository README

## Scope and unknowns

This is a documentation-only feature. No new runtime technology, dependency, persistent entity, or external API is introduced, and the feature specification's assumptions resolve the content scope. No unresolved technical clarifications remain.

## Decisions

### README is an orientation layer over existing documentation

- **Decision**: The root README should summarize the purpose and top-level layout, then link to the existing architecture guide, agent guide, generation skill, schema-mapper skill, and frontend README for details.
- **Rationale**: The specification requires a concise introduction and explicitly says to defer in-depth architecture and specialized setup. Existing guides already document those topics.
- **Alternatives considered**: Reproduce architecture and setup details in the root README; rejected because it creates duplicate guidance that can drift.
- **Evidence**: `.agents/project-structure.md`, `.agents/README.md`, `.agents/skills/generate-project/SKILL.md`, and `src/Template.Frontend/Template.Frontend.React/README.md`.

### Separate local use from solution generation

- **Decision**: Present a local reference-application path separately from the JSON-schema solution-generation path.
- **Rationale**: The repository serves both purposes, but generating a new solution is not required to run the reference application.
- **Alternatives considered**: A single combined getting-started sequence; rejected because it could imply generation is a prerequisite for local use.
- **Evidence**: The feature specification's FR-002, FR-005, and FR-006; `docker-compose.yml`; `.agents/skills/generate-project/SKILL.md`.

### Use the configured API port when describing frontend setup

- **Decision**: Local-use guidance should explain that the frontend's `NEXT_PUBLIC_API_BASE_URL` must match the API URL in use; for the repository's Docker Compose and launch profile this is `http://localhost:5203`.
- **Rationale**: `docker-compose.yml` and `src/Template.Api/Properties/launchSettings.json` expose the API on port 5203, while the frontend `.env.example` currently defaults to port 5000. Readers need a clear configuration step rather than an inaccurate promise that the example default works with Compose.
- **Alternatives considered**: Repeat the frontend example's port 5000 as the default; rejected because it does not match the repository's current API launch configuration. Change the existing frontend example; outside this feature's scope.
- **Evidence**: `docker-compose.yml`, `src/Template.Api/Properties/launchSettings.json`, `src/Template.Frontend/Template.Frontend.React/.env.example`, and the frontend README.

### Use existing, safe configuration examples

- **Decision**: Refer readers to `.env_template` and `.env.example`; explain that local values belong in ignored local environment files and must not be committed.
- **Rationale**: The feature requires configuration guidance without disclosing secrets. The repository has example files and the root `.env` is local configuration, not documentation material.
- **Alternatives considered**: Copy environment values into the README; rejected because local values may be sensitive and documentation should not become a secret-bearing configuration source.
- **Evidence**: `.env_template`, `src/Template.Frontend/Template.Frontend.React/.env.example`, and the feature specification's FR-011 and Edge Cases.

### No interface contract artifact is needed

- **Decision**: Do not create a `contracts/` directory for this feature.
- **Rationale**: A Markdown README presents information to repository visitors; it adds no public API, CLI schema, or machine-consumed interface.
- **Alternatives considered**: Define a formal contract for README sections and links; rejected as unnecessary for a documentation-only landing page. The content structure and link constraints are captured in `data-model.md`.

## Reference destinations

- Repository-specific architecture and project map: `.agents/project-structure.md`
- Repository agent catalog and Spec Kit workflow: `.agents/README.md`
- Generation and schema mapping: `.agents/skills/generate-project/SKILL.md` and `.agents/skills/schema-mapper/SKILL.md`
- Frontend setup and scripts: `src/Template.Frontend/Template.Frontend.React/README.md`
- Official Spec Kit project: `https://github.com/github/spec-kit` (also referenced by `.agents/README.md`)
- Live example requested by the user: `https://alequeshow.dev`
