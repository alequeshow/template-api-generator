# Quickstart: Add Repository README

This guide validates the root README's links and onboarding directions. It does not replace the linked architecture, generation, or frontend documentation.

## Prerequisites

- A working checkout of this repository.
- Git.
- For the local application scenario: Docker with Compose, .NET 9 SDK when running the API outside its container, and Node.js/npm for the frontend.

## Validate the README change

1. Open `README.md` and follow each internal link.

   **Expected**: every linked path exists and opens the intended architecture, contributor/Spec Kit, generation, or frontend guidance.

2. Check the external references.

   **Expected**: Spec Kit links to `https://github.com/github/spec-kit`; the example-site link is `https://alequeshow.dev` and is described as the author's site made with this template.

3. Review the local-use section against `docker-compose.yml`, the API launch settings, and the frontend README.

   **Expected**: the API URL is configured for the chosen launch path (Compose exposes `http://localhost:5203`); local secrets are supplied through ignored local environment files, not copied into the README; frontend setup remains separately documented.

## Follow the local reference-app path

1. Copy `.env_template` to `.env` and set local-only MongoDB and JWT values. Do not commit `.env`.
2. Start the API and MongoDB from the repository root:

   ```text
   docker compose up --build
   ```

   **Expected**: MongoDB becomes healthy and the API is exposed at `http://localhost:5203`.

3. In `src/Template.Frontend/Template.Frontend.React`, copy `.env.example` to `.env.local`, configure `NEXT_PUBLIC_API_BASE_URL` to the API URL in use (Compose default: `http://localhost:5203`), install dependencies, and run:

   ```text
   npm install
   npm run dev
   ```

   **Expected**: the frontend starts locally and uses the configured backend. Refer to the frontend README for scripts, environment details, and checks.

## Follow the generation path

Use the instructions in `.agents/skills/generate-project/SKILL.md` with a schema such as `sample-schemas/wishlist.json`. The expected generated output location and options are documented in that skill. This path is independent of running the repository's reference application.
