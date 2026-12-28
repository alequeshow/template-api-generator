# Phase 1: Data Model

This feature changes declarative CI configuration and has no application entities or persistent data model.

## CI Action Reference

| Field | Description |
|---|---|
| Action | Fully qualified GitHub Action name |
| Release | Major release reference used from the workflow |
| Runtime | Action implementation runtime declared in `action.yml` |
| Invocation | Job and step in `.github/workflows/ci.yml` |

## Workflow Relationships

- The `changes` job uses `paths-filter` on pull requests and selects the frontend and backend jobs; pushes select both jobs without invoking the filter.
- The frontend job invokes checkout, setup-node, and upload-artifact.
- The backend job invokes checkout, setup-dotnet, and upload-artifact.
- The `ci-gate` job consumes frontend/backend outcomes and coverage status.

No new entities, relationships, migrations, or state transitions are introduced.
