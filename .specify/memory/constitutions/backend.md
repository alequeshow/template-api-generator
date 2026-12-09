<!--
Sync Impact Report
Version: 0.1.0 -> 1.0.0 (scope split and changed governance selection)
Modified: layered architecture, generator integrity, security and verification.
Added: backend integration and use-case boundaries.
Removed: frontend-only UI rules from this scope; retained in frontend.md.
Deferred: ratification date pending human review.
-->
# Template API Generator Backend Constitution

Scope: features whose `.scope` is `backend`, including backend contracts.
Full-stack application work MUST use separate backend and frontend specs; links
or dependencies between those specs are not required.

## Core Principles

### I. Layered Architecture and Contracts

Features MUST respect the domain, application, contract, API, and infrastructure
boundaries described in `.agents/project-structure.md`. Use the established
CQRS and repository patterns where applicable. Contracts MUST remain independent
of persistence representations. Public API and DTO behavior MUST be preserved
unless a change is explicitly specified and reviewed with affected clients.
Commands own state-changing use cases; queries MUST NOT introduce unrelated
mutations. Use-case orchestration belongs in the application layer.

### II. Generator Integrity

Changes MUST preserve this repository as both a working template and a source
for generated solutions. Schema-driven and generation changes MUST follow
`.agents/skills/schema-mapper/SKILL.md` and
`.agents/skills/generate-project/SKILL.md` where applicable, including
authentication and generated-solution boundaries.

### III. Authentication and Security

Changes MUST preserve authentication and authorization behavior unless a
feature explicitly changes it. Preserve the existing password hashing and token
services rather than duplicating them. Validate input at the API boundary;
secrets MUST come from external configuration and MUST NOT appear in specs,
source files, logs, or validation evidence. Errors MUST NOT disclose internals
or sensitive personal data.

### IV. External Integration Boundaries

New or changed external integrations MUST place provider-specific code and
client factories in the owning infrastructure layer, register clients through
dependency injection, and expose reusable capability-oriented abstractions to
application workflows. Application use cases MUST NOT depend on provider SDK
types. New or changed integration configuration MUST be validated at startup
and accessed through options. Use structured logging without sensitive values.
Document existing exceptions and migration work rather than claiming that
existing integrations already satisfy these rules.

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

This constitution governs backend-scoped feature planning and review. A proposed
exception MUST be documented with its rationale and reviewed before
implementation. Amendments require a documented proposal and human review;
record migration considerations for changed expectations. Increment the major
version for incompatible principle changes or removals, minor for new or
materially expanded principles, and patch for clarifications. Reviewers check
applicable principles and validation evidence for each feature.

**Version**: 1.0.0 | **Ratified**: TODO(RATIFICATION_DATE): pending human review | **Last Amended**: 2026-12-09
