# ADR-0004 — Select Blazor Rendering and Interactivity

- Status: Provisionally authorized for implementation (first-workflow brief, 2026-12-29)
- Date: 2026-12-20
- Scope: Public rendering, ingredient scaling, and administrative interaction

## Context

Madness Kitchen has two different interaction patterns.

Public visitors primarily read recipes, with lightweight interactions:

- Adjusting yield.
- Checking ingredients.
- Resetting selections.

Administrators use stateful editing workflows:

- Editing structured ingredients and instructions.
- Validating drafts.
- Previewing content.
- Publishing revisions.

Public recipe content must remain readable before interactive features
initialize or if those features fail.

The rendering approach should preserve C# implementation while keeping
public interactions responsive and administration manageable.

## Provisionally authorized decision

Use:

- Static server-side rendering for public pages by default.
- Prerendered Interactive WebAssembly components for public yield
  adjustment and ingredient checkboxes.
- Interactive Server components for recipe administration.
- The supported Identity integration for authentication pages and operations.

Verify the exact configuration against the selected framework version
before implementation.

## Public rendering

Return meaningful recipe HTML in the initial response.

Include:

- Recipe identity and description.
- Base yield and ingredient quantities.
- Instructions.
- Relevant notes.

Do not require interactive initialization to read the recipe.

Search and filtering must provide an appropriate server-backed workflow;
their detailed interaction design is separate from the yield widget.

## Public interactive component

Keep the yield selector and ingredient list within one coordinated
interactive boundary.

The component receives a public recipe projection containing only:

- Base yield.
- Supported yield constraints.
- Ingredient groups.
- Quantities and ranges.
- Units and localized display text.
- Scaling rules.
- Relevant batch-size notes.

It does not receive internal editorial information or credentials.

Calculate quantity changes locally from the original values.

Checking ingredients and changing yield must not modify stored content.

## Initialization behaviour

During prerendering and interactive startup:

- Show the base recipe.
- Avoid unnecessary duplicate database reads.
- Transfer only the public state required by the component.
- Do not present enabled-looking controls that cannot operate.
- Avoid resetting visible selections during activation.
- Avoid unexpected layout shifts.

Validate behaviour through a prototype before extending the pattern.

## Administrative interaction

Use Interactive Server for the editor.

Administrative components call authorized server application operations.

Requirements:

- Explicit save feedback.
- Clear connection-loss handling.
- Short-lived database contexts per operation.
- Concurrency checks for saves and publication.
- No assumption that in-memory editor state is durable.

Administrative interactivity requires a working server connection.

## Authentication

Use supported ASP.NET Core Identity patterns for the selected framework.

Do not force login, logout, or account-management operations into an
interactive component when the supported integration uses ordinary
HTTP requests and server-rendered pages.

Authorization remains enforced server-side.

## Printing

The print representation must reflect the currently selected yield.

Do not depend on a separate server-rendered print page unless the selected
yield is transferred and validated explicitly.

Keep the original readable recipe available when interactivity is unavailable.

## Alternatives considered

### Interactive Server for all interactions

Benefits:

- Less browser runtime download.
- A single interactive execution model.

Trade-offs:

- Public quantity adjustments depend on server connectivity.
- Each interaction can require network communication.
- Public traffic creates additional server-side interactive state.

Not proposed as the default for the public yield widget.

### Interactive WebAssembly for the entire application

Benefits:

- Consistent browser-side interaction model.

Trade-offs:

- Broader client payload.
- Administrative data access requires explicit server endpoints.
- More client/server coordination than the initial application needs.

Not proposed for the entire application.

### Interactive Auto

Could combine initial server interaction with later browser execution.

Not proposed initially because execution can differ between visits,
increasing the behaviours we must reason about and test.

Reconsider only if measured benefits justify that complexity.

### JavaScript yield widget

Could implement the public interaction with a small browser payload.

Not selected as the proposed starting point because the project explicitly
aims to use C# for interactive recipe behaviour.

It remains a possible alternative if the Blazor client payload proves
disproportionate to the feature.

## Consequences

### Benefits

- Public reading does not depend on interactive startup.
- Quantity adjustments execute without a server round trip after startup.
- Shared C# calculation rules can be tested independently.
- Administration keeps database operations on the server.
- Different execution models match different workflows.

### Costs and constraints

- The solution uses more than one rendering mode.
- WebAssembly introduces a runtime and assembly download.
- Prerendering and client activation require careful state handling.
- Interactive Server administration depends on connection availability.
- Hosting must support the administrative connection model.
- Public browser assemblies must contain no secrets.

## Validation checkpoint

Build a representative recipe page and editor prototype.

Verify:

1. Recipe content is present in the initial HTML.
2. The base recipe remains usable without interactive startup.
3. Quantity changes run locally after initialization.
4. Ingredient selections survive yield changes.
5. Printed quantities match the selected yield.
6. EN and FR-CA formatting remains consistent.
7. Draft preview remains authorized.
8. Administrative connection loss produces understandable feedback.
9. Browser download and startup costs are acceptable on a mobile connection.

## Acceptance condition

Accept this ADR after reviewing the proposed approach and validating its
critical behaviours against the selected framework version.

If the prototype reveals excessive complexity or startup cost, revise
the proposal before expanding implementation.

## Boundaries

This decision does not select:

- Exact framework versions.
- UI component library.
- Final project names.
- Hosting provider.
- Search implementation.
- Offline recipe support.
- Persistence of visitor selections across visits.

## Related documents

- `0001-use-aspnet-core-and-blazor.md`
- `../docs/architecture.md`
- `../docs/design.md`
- `../docs/development-and-delivery.md`
## Implementation checkpoint

The three-project mixed-rendering application has been implemented. Initial HTML, local public scaling, selection preservation, locale formatting, authorized preview, and server administration are covered by HTTP, integration, and browser checks. See [the implementation record](../docs/implementation-milestone.md).

[Print and mobile validation](../docs/print-and-mobile-validation.md) now records visually reviewed native PDFs, responsive and keyboard checks, and a published Release startup measurement. On the sampled cold Slow 4G / 4× CPU profile, reading painted around 1.35 s and controls activated at 19.51 s, with about 2.3 MB transferred. The remaining decision is whether that interaction delay meets the product's startup budget. Keep this ADR provisional until that cost is explicitly reviewed; successful functional validation alone does not silently accept it. Physical mobile devices and other browser engines remain additional coverage.

The authorized [startup optimization follow-up](../docs/print-and-mobile-validation.md#startup-optimization-follow-up) keeps these rendering modes and C# calculations. Native relinking and explicit EN/fr-CA decimal formatting allow the browser runtime to omit ICU and timezone data. A repeat cold-network sample reduced transfer from 2.31 to 1.58 MB and activation from 19.15 to 14.82 seconds, with content painting around 1.3 seconds. Server localization is retained. The numeric browser contract must be revisited before adding cultures or culture-dependent browser features. The remaining startup-budget decision keeps this ADR provisional.
