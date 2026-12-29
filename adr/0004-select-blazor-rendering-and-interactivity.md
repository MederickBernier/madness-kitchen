# ADR-0004 — Use Blazor SSR with a small local portion widget

- Status: Accepted
- Original proposal: 2026-12-20
- Decision: 2026-12-29
- Authority: The maintainer explicitly selected Blazor SSR and a small JavaScript
  portion widget, retaining the ASP.NET backend and Blazor admin, and requested
  implementation, validation, and a commit.
- Scope: Public rendering, ingredient scaling, saved previews, and administration

## Context

Visitors primarily read recipes, adjust servings, and check ingredients.
Administrators use a stateful editor with explicit saves, review, and publication.
Reading must work before interactive startup, and loaded portion controls must
continue working without a server connection.

The first workflow provisionally used prerendered Interactive WebAssembly for
public ingredients and Interactive Server for administration and preview controls.
After native relinking and payload optimization, a cold Slow 4G / 4× CPU sample
still required 14.82 seconds before public controls became usable. The maintainer
rejected that delay and selected the SSR/widget alternative in the
[rendering review](../docs/rendering-options-review.md). That explicit choice
also amends [ADR-0001](0001-use-aspnet-core-and-blazor.md)'s C# browser-scaling requirement.

## Decision

- Render public pages and saved-draft previews with Blazor static SSR.
- Enhance the ingredient section with a small dependency-free JavaScript module.
- Keep Interactive Server for the administrator workspace and editor.
- Keep supported ASP.NET Core Identity HTTP login/logout and server authorization.
- Keep one ASP.NET Core deployment, PostgreSQL, and existing C# application operations.
- Remove the WebAssembly client project, runtime downloads, and build dependencies.

The widget reads original quantities and constraints from lossless decimal strings
in server-rendered data attributes. It receives only the ingredient projection;
saved-draft data is rendered only after administrator authorization. It changes
the current DOM, never stored content. Application operations remain in C# behind
the same authorization, concurrency, and transaction boundaries. No new API caller
exists, so no separate API or HTTP layer is introduced.

## Decimal contract and preserved behavior

C# remains the server reference for recipe rules, calculations, and validation.
The browser uses BigInt coefficients matching System.Decimal's 96-bit coefficient,
maximum scale of 28, and ties-to-even intermediate rounding. It never calculates
quantities with JavaScript floating-point numbers. Display rounds to two decimals,
midpoint away from zero, with a localized positive-underprecision marker.

Always calculate original amount × selected servings ÷ base yield, including both
range endpoints. Respect fixed ingredients, nonnumeric text, disabled scaling,
non-serving yields, global input limits, and recipe-specific limits. EN accepts
the decimal point; fr-CA accepts the decimal comma. Keep exact selected-yield text,
checks through adjustments/reset, explicit clear checks, and unchanged cooking
times and temperatures. Compare parsing, arithmetic, and display with C# in the
test suite whenever either implementation changes.

## Startup, navigation, and printing

Initial HTML includes the base recipe, all instructions, and disabled controls.
The small module enables controls independently of Blazor startup. A noscript
message explains how to enable adjustments. Failed enhancement leaves readable
base content and disabled controls. Startup status reserves its space.

The standard Blazor JavaScript initializer observes enhanced navigation and
initializes new ingredient markup. Fragment navigation retains current selections;
new recipe/language pages start from their own base values. Listener replacement
avoids duplicate event handling when enhanced navigation reuses DOM nodes.

Typing updates the selected yield and quantities on the input event, including
before blur. Printing uses that same live DOM. Authorized draft prints retain the
saved revision and unpublished-content warning.

## Administration and authentication

The editor remains Interactive Server and calls authorized server application
operations directly. Saves/publication remain explicit and version-checked with
short-lived database contexts. Connection loss shows recovery guidance; only a
confirmed save is durable. Public and preview ingredient controls require no
server circuit. Loading a preview still requires authenticated server access.

## Alternatives considered

- An ASP.NET API plus Blazor WebAssembly retains the runtime startup dependency.
  An API can be added when a real remote consumer needs the application operations.
- Interactive Server for public controls reduces downloads but loses disconnected
  calculation and adds public server circuits.
- Interactive Auto selects a renderer per component instance; it does not hand an
  existing server instance to WebAssembly in the same visit. This adds execution
  paths without retaining the required disconnected first-visit behavior.
- A custom server-to-WebAssembly handoff adds state coordination and runtime cost
  disproportionate to this interaction.

## Consequences and validation

Public controls no longer wait for .NET downloads. The trade-off is a second,
bounded decimal presentation implementation whose parity must be maintained.
Node.js 22+ is required for parity tests; there is no npm dependency, frontend
bundler, or Node production service. BigInt-capable modern browsers are required
for enhancement. Administration still needs its server connection.

The [SSR validation record](../docs/ssr-portion-validation.md) records functional,
print, authorization, disconnected, and mobile checks. Two cold samples reached
the ingredients-ready mark at 1.609 and 1.590 seconds on the same throttling
profile, meeting the local review target of three seconds. These are local
diagnostics, not a production latency guarantee. Physical mobile devices,
other engines, and comprehensive accessibility remain further coverage.

This decision does not add offline page loading, persisted visitor selections,
new locales, a hosting provider, or broader release features. Revisit the decimal
contract before adding locales or new client calculations.
