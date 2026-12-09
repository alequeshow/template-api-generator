<!--
Sync Impact Report
Version: unversioned scaffold -> 0.1.0
Added: five core principles, project constraints, development workflow, governance.
Removed: scaffold examples and placeholders.
Deferred: ratification date pending human review.
-->
# Template API Generator Constitution (Historical)

This document records the pre-split constitution and is retained for historical
references. It is superseded by the scoped constitutions in
`.specify/memory/constitutions/` and is not the active authority for new work.

## Core Principles

### I. Layered Architecture and Contracts

Features MUST respect the existing domain, application, contract, API, and
infrastructure boundaries described in `.agents/project-structure.md`. Use
the established CQRS and repository patterns where they apply. Preserve public
API and DTO behavior unless a change is explicitly specified and reviewed.

### II. Generator Integrity

Changes MUST preserve the repository's role as both a working template and a
source for generated solutions. Schema-driven and project-generation changes
MUST follow the applicable `.agents/skills/schema-mapper/SKILL.md` and
`.agents/skills/generate-project/SKILL.md` guidance, including existing
authentication and generated-solution boundaries.

### III. Authentication and Security Boundaries

Changes MUST preserve authentication and authorization behavior unless the
feature explicitly changes it. Frontend work MUST retain the BFF, HTTP-only
cookie handling, and CSRF protections; authentication tokens MUST NOT be
exposed to browser storage or client logs. Never include secrets in specs,
source files, or validation evidence.

### IV. Accessible, Consistent UI

Scoped shared UI, shell, and authentication-layout work MUST follow
`.agents/skills/monsteradmin-compliance/SKILL.md`, including inspection of the
local reference and its accessibility, interaction, and visual-test rules.
Preserve semantic and keyboard-accessible behavior; visual parity MUST NOT
override accessibility.

### V. Evidence-Based Verification

Each feature MUST define testable acceptance criteria and identify relevant
validation before implementation. Changes MUST receive focused tests or
checks appropriate to their behavior and affected layers; report the commands
and outcomes, including checks not run and why. Use existing tools and test
conventions rather than assuming an unavailable suite or a coverage threshold.

## Project Constraints

- Keep changes compatible with the .NET solution and Next.js frontend and reuse
  existing components and dependencies where appropriate.
- Treat `.agents/README.md` and the referenced architecture and skills as
  operational guidance. If they conflict with the constitution, resolve the
  conflict explicitly rather than silently ignoring either source.
- Requirements and plans MUST state compatibility, security, and accessibility
  implications when relevant to the feature.

## Development Workflow

- Use Spec Kit for future features. Specify outcomes and acceptance criteria,
  clarify ambiguity, plan against these principles, review requirement quality,
  create traceable tasks, and analyze consistency before implementation.
- Review generated artifacts and code together. Run appropriate checks, then
  use convergence review to identify unresolved requirements.
- Retain feature specifications, plans, tasks, and relevant supporting
  artifacts in version control; update them when requirements change. Do not
  retroactively specify the existing application solely for adoption.

## Governance

This constitution governs feature planning and review. A proposed exception
MUST be documented with its rationale and reviewed before implementation.
Amendments require a documented proposal and human review; record migration
considerations when a rule changes existing expectations. Increment the major
version for incompatible principle changes or removals, the minor version for
new or materially expanded principles, and the patch version for clarifications.
Reviewers check applicable principles and validation evidence for each feature.

**Version**: 0.1.0 | **Ratified**: TODO(RATIFICATION_DATE): pending human review | **Last Amended**: 2026-11-27
