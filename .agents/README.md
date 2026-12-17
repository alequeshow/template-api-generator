# Repository Agent Guide & Catalog

Welcome to the `.agents` knowledge and capabilities center for the **Template API Generator**. This folder centralizes all AI-agnostic instructions, architecture documentation, and operational skills.

---

## Directory Index

| Document / Skill | Path | Description |
|---|---|---|
| **Project Structure & Architecture** | [`project-structure.md`](./project-structure.md) | Comprehensive overview of the repository's purpose, clean/layered architecture, and detailed breakdown of each application/library in `src/`. |
| **Project Generation Skill** | [`skills/generate-project/SKILL.md`](./skills/generate-project/SKILL.md) | Skill for scaffolding a new domain solution based on the template, handling local development files, solution files, namespace substitutions, and solution orchestration. |
| **Schema Mapper Skill** | [`skills/schema-mapper/SKILL.md`](./skills/schema-mapper/SKILL.md) | Skill defining the exact layer-by-layer translation rules and code templates for turning a JSON schema into Model, Contract, Handlers, API endpoints, and React components/BFF routes. |
| **MonsterAdmin Compliance Skill** | [`skills/monsteradmin-compliance/SKILL.md`](./skills/monsteradmin-compliance/SKILL.md) | Skill for implementing and reviewing UI components in `Template.Frontend.React` to ensure visual and behavioral parity with MonsterAdmin templates. |
| **Scoped Constitutions** | [`backend`](../.specify/memory/constitutions/backend.md), [`frontend`](../.specify/memory/constitutions/frontend.md), [`repository`](../.specify/memory/constitutions/repository.md) | Scope-specific feature-development principles and review expectations for Spec Kit. |

---

## Guide for AI Assistants

### 1. When asked about repository architecture or project responsibilities:
- Consult [`project-structure.md`](./project-structure.md). It outlines project dependencies, CQRS setup, MongoDB persistence, and the built-in authentication/security system.

### 2. When asked to scaffold or generate a new solution from a JSON schema:
- Run `python -m scripts.generate_base --solution-name NAME [--no-frontend]` from the repository root. This is mandatory; do not manually reconstruct or copy/rebrand the base template.
- The command writes `_output/NAME/` and refuses to modify a destination that already exists. On a publish failure it may retain a `GENERATION-INCOMPLETE-<token>.txt` marker and staging path; inspect and remove the incomplete destination manually before retrying. Never use an overwrite or reconstruct fallback.
- Follow [`skills/generate-project/SKILL.md`](./skills/generate-project/SKILL.md).
- Use [`skills/schema-mapper/SKILL.md`](./skills/schema-mapper/SKILL.md) for generating the entity-specific code across all layers.
- Preserve `Template.Security` as the generated security project/authentication subsystem and keep the actual template configuration key `MongoConfiguration__ConnectionString` and Docker port `5203`.
- Remove sample `Status` assets only from a freshly bootstrapped output after confirming they are the exact template assets; in an existing/nonfresh solution, preserve all `Status` code and ask about collisions before changes.
- Clean shared `TestApiHost` sample-Status fixtures and the DI extension test's sample-Status handler assertion explicitly; do not broad-replace unrelated `Status` identifiers.
- Generated CRUD routes must keep `.RequireAuthorization()`; test and frontend wiring must not change route protection.
- Do not copy or generate frontend test assets; retain the existing three backend test projects and add only per-entity backend behavior tests.
- Work silently on the file system; create files directly without chat output saturation.

### 3. When asked to create or map new entities from a JSON schema into an existing solution:
- Follow [`skills/schema-mapper/SKILL.md`](./skills/schema-mapper/SKILL.md) directly for type conversions, CQRS handlers, API endpoints, and DI registrations.

### 4. When asked to modify or review the React frontend:
- Follow [`skills/monsteradmin-compliance/SKILL.md`](./skills/monsteradmin-compliance/SKILL.md).

## Spec-driven feature development

This repository uses [Spec Kit](https://github.com/github/spec-kit) for future
features, not to retroactively specify the application. Each feature has exactly
one `.scope`: `backend`, `frontend`, or `repository`. Review that scope's
constitution and continue to apply the existing project skills. Repository scope
covers shared tooling, documentation, CI, and generator work; application work
affecting both backend and frontend uses separate specs, without requiring links
or dependencies between them. Missing or invalid scope must be corrected before
continuing. The setup uses
Copilot skills and Python scripts; the generated `.specify/init-options.json`
records the installed Spec Kit version and options. To install that version
with uv when needed, use `uv tool install specify-cli==1.0.8`. Python 3.11+
and uv are prerequisites; check the installation with `specify version` and
`specify check`. Do not replace an existing shared installation without first
checking its version.

On Windows, start Copilot from a PowerShell session with UTF-8 mode enabled
(`$env:PYTHONUTF8 = "1"`) so the Python template resolver can emit Unicode.
For VS Code, ensure its process inherits that environment setting; an already
running instance may need to be restarted. Ensure `python3` resolves to Python
3.11+ on the machine. Restart Copilot or VS Code after setup if the new skills
are not discovered.

Invoke these skills in Copilot chat, reviewing each result before continuing:

1. `/speckit-specify`: define the outcome, actors, scope, acceptance criteria,
   edge cases, and relevant compatibility, security, and accessibility needs.
2. `/speckit-clarify`: resolve important ambiguity and update the specification.
3. `/speckit-plan`: select a design consistent with the constitution and the
   existing architecture.
4. `/speckit-checklist`: review requirements for completeness, clarity,
   consistency, and testability. Custom checklist items are owned and marked
   by reviewers, not used as implementation progress.
5. `/speckit-tasks` and `/speckit-analyze`: break down work and review
   traceability and consistency across the spec, plan, and tasks. Fix gaps in
   their source artifacts before implementation.
6. `/speckit-implement` and `/speckit-converge`: implement and verify against
   the artifacts; address remaining tasks and repeat until converged.

Keep the feature spec, plan, tasks, and relevant supporting artifacts under
version control and update them when requirements change. The active feature
is recorded in local `.specify/feature.json`; changing Git branches alone does
not switch it. No Spec Kit Git extension or feature-branch convention is
required by this setup. Record applicable validation commands, results, and
any omissions in the existing pull request template; see the frontend README
for its available checks.
