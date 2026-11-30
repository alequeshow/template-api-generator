# Data Model: Repository README

This feature introduces no runtime or persisted data entities. The README is a static documentation artifact; its content is organized as the following information records.

## Landing-page section

| Section | Required content | Validation |
|---|---|---|
| Introduction | Repository purpose; explain that it is both a working reference template and a source for JSON-schema-generated domain solutions. | A newcomer can distinguish these roles without reading linked documents. |
| Project map | Briefly identify the backend, frontend, shared/reference assets, and supporting development/sample resources. | Every named destination exists in the repository. |
| Local getting started | Identify .NET 9, Docker Compose, and Node.js/npm prerequisites as relevant; direct users to safe environment examples and backend/frontend run guidance. | Steps distinguish local app use from generation; no secret values are included; API configuration matches the chosen local API URL. |
| Generate a solution | Point to the generation skill and schema-mapper guidance, and optionally the sample schemas. | A reader can find the JSON-schema workflow without assuming it is needed to run the reference app. |
| Spec Kit workflow | Identify `/speckit-specify` as the entry point, then summarize clarification, planning, checklist, tasks, analysis, implementation, and convergence. Link the official project. | Sequence reflects `.agents/README.md`, and the external link targets the official Spec Kit project. |
| Example site | Identify `https://alequeshow.dev` as the author's personal site built using the template. | Destination and attribution match the specification. |

## Reference link

Each README link has:

- **Label**: Descriptive text that communicates the destination.
- **Destination**: A repository-relative file/directory path or an explicitly intended external URL.
- **Kind**: Internal or external.
- **Validation rule**: Internal destinations resolve from the repository root; external destinations match the intended URL and are not represented as a requirement for understanding the repository.

## Security and maintenance invariants

- Do not copy secret values from local `.env` files.
- Use checked-in example/template files for configuration references.
- Update README links if their targets move or are renamed.
- Keep detailed architecture and specialized setup in the referenced source documents.
