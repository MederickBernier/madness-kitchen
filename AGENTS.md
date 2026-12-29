# AGENTS.md

## Project

Madness Kitchen is an international recipe website built with ASP.NET Core
and Blazor.

The first release focuses on:

- Finding and reading recipes.
- Adjusting ingredient quantities by servings.
- Managing recipes through an administrator interface.
- Reviewing and publishing recipe revisions.
- Supporting English and French Canadian content.

Techniques, spice guides, shopping lists, meal planning, and community
features are future capabilities.

## Working approach

- Read the existing implementation before changing it.
- Complete the requested milestone rather than expanding into the whole roadmap.
- Prefer small, coherent changes that produce working behaviour.
- Resolve routine implementation details autonomously.
- Ask when a missing decision materially affects product behaviour,
  security, data integrity, or architecture.
- Document material assumptions.
- Do not treat every unchecked planning item as a blocker.
- Do not claim that checks passed unless they were run successfully.

## Instructions and decision authority

Follow applicable repository instructions, including more specific
`AGENTS.md` files.

For project decisions, use this order:

1. Explicit instructions in the current task.
2. Accepted ADRs and confirmed decisions.
3. Approved specifications.
4. Proposed documents and existing implementation conventions.

Proposed decisions are not automatically accepted.

A task may authorize implementation of a proposal. Record that authorization
and update the affected documentation consistently.

If authoritative documents conflict, explain the conflict before making
a consequential choice.

Do not silently change an accepted decision.

## Documentation map

Read documents relevant to the task:

- `docs/inventory-and-format.md`
  - Existing recipe sources and editorial format.
- `docs/design.md`
  - Visual direction and interaction requirements.
- `docs/mvp-scope.md`
  - First-release scope and acceptance criteria.
- `docs/architecture.md`
  - Application boundaries and rendering proposals.
- `docs/recipe-model.md`
  - Recipe identity, quantities, revisions, and translations.
- `docs/editorial-workflow.md`
  - Draft review and publication behaviour.
- `docs/development-and-delivery.md`
  - Setup, testing, deployment, and recovery.
- `adr/`
  - Architectural decisions and their status.

If a referenced document is missing, report the gap and continue with
independent work where possible.

Keep documentation aligned with implemented behaviour.

## Confirmed technology direction

- ASP.NET Core.
- Blazor.
- C#.
- PostgreSQL.
- Entity Framework Core with the compatible Npgsql provider.
- ASP.NET Core Identity for administrator authentication.
- One application deployment initially.
- Database as the authoritative store for managed recipes.

Before scaffolding:

- Verify supported framework versions and package compatibility.
- Prefer official documentation.
- Pin the selected SDK and dependency versions.
- Record the selection.

Do not upgrade framework or dependency versions during unrelated work
without a concrete reason.

## Architecture

Use a modular monolith with clear responsibilities.

Keep separate:

- Recipe rules and calculations.
- Application operations.
- Persistence.
- Presentation.
- Authentication and authorization.

Use the approved project structure. If it remains proposed, validate it
against the first implementation milestone.

Do not introduce infrastructure without a demonstrated requirement.

In particular, do not add:

- Microservices.
- Message brokers.
- Distributed event infrastructure.
- Generic repositories that merely wrap EF Core.
- A custom plugin framework.
- A separate HTTP endpoint for every internal operation.
- Interfaces with no meaningful boundary or substitution requirement.

Browser-delivered code and assemblies are public. They must contain
no secrets or server-only configuration.

## First implementation milestone

Unless the task specifies otherwise, prioritize this complete workflow:

1. An administrator signs in.
2. The administrator creates and saves a draft.
3. The draft contains structured ingredients and ordered instructions.
4. The administrator previews the saved draft.
5. Preview supports serving adjustment.
6. The administrator publishes the revision.
7. A visitor reads the published recipe and adjusts servings.
8. The administrator edits a new draft.
9. Public content remains unchanged until that draft is published.

Use representative development content.

Do not import the entire recipe collection before the model and workflow
have been validated.

## Recipe integrity

- Preserve stable recipe identity across revisions and translations.
- Distinguish translations from materially different recipe variants.
- Keep ingredient quantities structured.
- Keep ingredient and instruction ordering deterministic.
- Preserve source references.
- Record missing information instead of inventing it.
- Separate internal editorial notes from public recipe notes.
- Do not infer cooking validation from inclusion in the source collection.
- Do not introduce unsupported authenticity, health, or allergy-safety claims.

Existing source material is input for review, not automatically
publication-ready content.

## Quantity scaling

- Use decimal arithmetic for stored and calculated quantities.
- Calculate from original quantities and base yield.
- Never repeatedly scale already-rounded display values.
- Round only for display.
- Scale both endpoints of numeric ranges.
- Preserve nonnumeric quantities such as “to taste.”
- Respect fixed-quantity and disabled-scaling rules.
- Reject invalid yield input.
- Do not modify stored recipes through public controls.
- Do not automatically change cooking times or temperatures.
- Do not invent volume-to-mass conversions.
- Keep quantities embedded in instructions consistent with scaling.
- Ensure printing reflects the selected yield.

Test precision boundaries and awkward quantities explicitly.

## Revisions and publication

- Saving a draft does not publish it.
- Draft edits must not alter published content.
- Public queries explicitly select published content.
- Preview requires administrator authorization.
- Publication validates the exact saved version being reviewed.
- Publication updates are atomic.
- Detect stale edits and stale publication attempts.
- Do not silently overwrite newer changes.
- Retain immutable published revisions according to the approved model.
- Unpublishing must remove public access without silently deleting history.

Implement the approved revision and translation policy.

Do not invent a different publication model inside UI components.

## Languages

Support:

- `en`
- `fr-CA`

Separate interface localization from recipe translation.

- Share recipe identity and quantities across translations of the same revision.
- Localize titles, descriptions, ingredient text, instructions, and notes.
- Use locale-aware display formatting.
- Do not silently assemble incomplete translations from another language.
- Clearly identify unavailable translations.
- Preserve the current recipe when switching languages where possible.
- Respect the approved translation-review and publication rules.

Do not machine-translate existing recipes unless the task authorizes it.

## Database practices

- Keep database access server-side.
- Use short-lived contexts per operation.
- Do not retain a context for an interactive user session.
- Do not run concurrent operations through the same context.
- Use transactions for coordinated state changes.
- Use optimistic concurrency where stale writes would lose edits.
- Review query behaviour and indexes.
- Avoid unbounded result sets.
- Use PostgreSQL integration tests for database-dependent behaviour.

Track schema changes through EF Core migrations.

Do not:

- Edit an already-applied migration to conceal a new schema change.
- Drop databases without explicit authorization for that environment.
- Run production migrations merely because the application starts.
- use production data as development seed data.

## Authentication and authorization

- Use supported ASP.NET Core Identity patterns.
- Enforce authorization in server-side operations.
- Protect administrative routes and previews.
- Do not rely on hidden buttons as an authorization boundary.
- Do not trust client-provided roles or publication state.
- Keep public registration disabled unless explicitly added to scope.
- Never ship permanent default administrator credentials.
- Do not log passwords, tokens, or recovery secrets.

Use controlled administrator provisioning rather than direct password-hash
manipulation.

## UI and design

Follow `docs/design.md`.

The intended direction is:

- Warm cookbook presentation.
- Clear typography.
- Restrained paprika and olive accents.
- Mobile-friendly recipe reading.
- Prominent, predictable portion controls.
- Practical administration.

Prioritize the public recipe page, recipe index, and ingredient editor.

- Make missing-image layouts deliberate.
- Keep essential instructions visible.
- Provide explicit labels and errors.
- Preserve keyboard access and visible focus.
- Provide keyboard alternatives to drag-and-drop.
- Support zoom and text resizing.
- Avoid unnecessary animation.
- Keep draft and published states visually distinct.
- Do not expose implementation details in public cooking flows.

The base recipe must remain readable before interactive startup.

## Media and Markdown

For uploaded media:

- Validate file content and enforce explicit limits.
- Generate storage names.
- Use application-controlled storage locations.
- Do not expose draft media without authorization.
- Do not delete files referenced by retained content.
- Keep durable media outside ephemeral deployment directories.

For Markdown rendered as HTML:

- Use an explicit sanitization policy.
- Do not render arbitrary raw HTML as trusted content by default.

Do not add external images or assets without an appropriate usage basis.

## Testing

Write tests for meaningful rules and risks.

Prioritize:

- Scaling calculations and display boundaries.
- Quantity ranges and nonnumeric quantities.
- Draft isolation.
- Publication validation.
- Translation eligibility.
- Authorization.
- Concurrency.
- Database constraints and transactions.

Use a small number of end-to-end tests for complete workflows.

Avoid tests that only repeat implementation details or exercise trivial
framework behaviour.

Run the checks appropriate to the change.

After relevant checks pass, do not repeatedly rerun broad suites without
a new reason.

If checks cannot run, state:

- What was attempted.
- What prevented execution.
- What remains unverified.

## Development commands

Use verified repository commands documented in `README.md`.

If no working commands exist yet:

1. Establish them during setup.
2. Execute them successfully.
3. Document the actual commands.

Do not invent successful setup or test results.

Keep sample data deterministic and safe to reload.

## Scope control

Do not implement deferred features incidentally.

Examples:

- Public accounts.
- Comments and ratings.
- Shopping lists.
- Meal planning.
- Nutrition calculations.
- Community submissions.
- Comprehensive ingredient catalogs.
- Advanced cooking mode.
- Full recipe-import tooling.

Do not create extensive design systems or infrastructure before the
first workflow demonstrates a need.

## External actions

Local implementation and verification are within the normal task scope.

Unless explicitly authorized:

- Do not deploy publicly.
- Do not provision paid services.
- Do not purchase domains.
- Do not modify production data.
- Do not publish source material externally.
- Do not push, merge, or create external review requests.

Never commit secrets.

## Change reporting

At completion, report:

1. What behaviour was implemented.
2. Important decisions or assumptions.
3. Checks run and their results.
4. Remaining limitations or blockers.
5. The next bounded implementation step.

Keep reports concrete.

Distinguish implemented behaviour from planned behaviour.
