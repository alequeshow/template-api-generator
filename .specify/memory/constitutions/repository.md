<!--
Sync Impact Report
Version: 0.1.0 -> 1.0.0 (scope split and changed governance selection)
Modified: generator integrity, security and verification.
Added: repository-wide scope and workflow boundaries.
Removed: application-specific rules from this scope; retained in backend.md and frontend.md.
Deferred: ratification date pending human review.
-->
# Template API Generator Repository Constitution

Scope: features whose `.scope` is `repository`, including shared tooling,
documentation, CI, and generator work. This scope MUST NOT be used to combine
backend and frontend application features into one spec.

## Core Principles

### I. Generator Integrity

Changes MUST preserve the repository as both a working template and a source
for generated solutions. Schema-driven and project-generation changes MUST
follow `.agents/skills/schema-mapper/SKILL.md` and
`.agents/skills/generate-project/SKILL.md` where applicable, including
authentication and generated-solution boundaries.

### II. Architecture and Contracts

Changes MUST respect the domain, application, contract, API, and infrastructure
boundaries described in `.agents/project-structure.md`. Preserve public API
and DTO behavior unless a change is explicitly specified and reviewed.

### III. Authentication and Security Boundaries

Changes MUST preserve authentication and authorization behavior unless
explicitly specified and reviewed. Preserve the frontend BFF, HTTP-only cookie
handling, and CSRF protections; authentication tokens MUST NOT be exposed to
browser storage or client logs. Never include secrets in specs, source files,
or validation evidence.

### IV. Accessible, Consistent UI

Scoped shared UI, shell, and authentication-layout work MUST follow
`.agents/skills/monsteradmin-compliance/SKILL.md`, including inspection of the
local reference and its accessibility, interaction, and visual-test rules.
Preserve semantic and keyboard-accessible behavior; visual parity MUST NOT
override accessibility.

### V. Evidence-Based Verification

Each feature MUST define testable acceptance criteria and relevant validation
before implementation. Changes MUST receive focused tests or checks appropriate
to their behavior and affected layers. Report commands and outcomes, including
checks not run and why. Use existing tools and test conventions rather than
assuming an unavailable suite or a coverage threshold.

## Project Constraints

- Keep changes compatible with the .NET solution and Next.js frontend and reuse
  existing components and dependencies where appropriate.
- Treat `.agents/README.md` and the referenced architecture and skills as
  operational guidance. Resolve conflicts with this constitution explicitly.
- Requirements and plans MUST state compatibility, security, and accessibility
  implications when relevant.

## Development Workflow

- Use Spec Kit for future features: specify, clarify, plan, checklist, tasks,
  analyze, implement, and converge as appropriate. Retain feature artifacts
  in version control and update them when requirements change.
- Planning and task generation MUST NOT implement the feature. Feature
  artifacts and `.specify/feature.json` may be written by those phases;
  configured extension hooks may perform their documented actions.
- Review generated artifacts and code together, run appropriate checks, and
  use convergence review to identify unresolved requirements. Do not
  retroactively specify the existing application solely for adoption.

## Governance

This constitution governs repository-scoped feature planning and review. A
proposed exception MUST be documented with its rationale and reviewed before
implementation. Amendments require a documented proposal and human review;
record migration considerations for changed expectations. Increment the major
version for incompatible principle changes or removals, minor for new or
materially expanded principles, and patch for clarifications. Reviewers check
applicable principles and validation evidence for each feature.

**Version**: 1.0.0 | **Ratified**: TODO(RATIFICATION_DATE): pending human review | **Last Amended**: 2026-12-09
