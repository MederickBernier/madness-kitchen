# ADR-0001 — Use ASP.NET Core and Blazor

- Status: Accepted
- Date: 2026-12-20
- Amended: 2026-12-29, explicitly authorized by the maintainer's SSR/widget task
- Scope: Application framework and UI technology

## Context

Madness Kitchen requires:

- Public recipe pages.
- Search and filtering.
- Interactive ingredient quantities.
- An administration interface.
- English and French Canadian content.
- Incremental expansion into additional cooking tools.

Laravel and ASP.NET Core were considered.

Both fit the application requirements.

The maintainer already works with .NET and wants to reinforce that
experience through this project.

Blazor permits application logic and interactive UI behaviour to be
implemented primarily in C#, alongside Razor markup, HTML, and CSS.

## Decision

Use ASP.NET Core with Blazor for the application.

Use C# for:

- Recipe business rules.
- Application operations.
- Ingredient-scaling calculations.
- Interactive Blazor components.
- Server-side validation.

The 2026-12-29 amendment permits a small JavaScript portion widget over Blazor
static SSR. C# remains the authoritative server calculation and validation
reference. The widget uses exact decimal arithmetic and is compared against
C# through deterministic parity tests. This bounded presentation exception
replaces browser C# scaling; it does not change the ASP.NET backend, Blazor
administration, or one-application deployment. See [ADR-0004](0004-select-blazor-rendering-and-interactivity.md).

Deploy one application initially.

Select the exact SDK version and rendering modes separately.

## Alternatives considered

### Laravel with Livewire

A viable option supporting primarily PHP-based application and
interactive UI development.

Not selected because this project will also support the maintainer's
ongoing .NET development experience.

### Laravel with a JavaScript frontend

A viable option, but introduces a separate frontend language and
toolchain that are not required by the current project goals.

### Static content website

Suitable for publishing recipes, but less aligned with the chosen
database-backed administration and editing workflow.

## Consequences

### Benefits

- Reinforces an ecosystem used professionally.
- Allows shared C# calculation logic.
- Supports public pages and administration in one application.
- Avoids requiring a separate JavaScript frontend application.

### Costs and constraints

- Rendering and interactivity require explicit architectural choices.
- Browser-executed components introduce runtime download considerations.
- Server-interactive components depend on server connectivity.
- HTML, CSS, accessibility, and browser behaviour remain essential concerns.
- JavaScript interoperability may still be needed for specific browser features.

## Boundaries

This decision does not select:

- The .NET SDK version.
- Blazor rendering modes.
- A UI component library.
- Database technology.
- Hosting infrastructure.
- Physical project boundaries.

Those decisions are documented separately.

## Reconsideration triggers

Revisit this decision only if demonstrated requirements or operational
constraints make the selected framework unsuitable.

A new framework release or preference alone is not sufficient reason
to rewrite the application.

## Related documents

- `../docs/architecture.md`
- `../docs/mvp-scope.md`
- `../docs/design.md`
