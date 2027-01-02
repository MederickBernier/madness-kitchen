# ADR-0006 — Keep cooking options within one recipe revision

- Status: Accepted; Core, server operations/projections and editor/local selector implemented
- Date: 2027-01-01
- Scope: Recipe identity, cooking options, ingredients, and revision publication
- Implementation: [Core model, compatibility reader, and validation checkpoint](../docs/cooking-option-model-validation.md)
- Server follow-up: [Operations and safe projections](../docs/cooking-option-operations-validation.md)
- UI follow-up: [Editor, local reader selector and validation](../docs/cooking-option-ui-validation.md)

## Context and authority

The maintainer explicitly requested sous vide and traditional methods on the same
recipe, with the correct instructions, timing, and equipment for each, and asked
for design/documentation first. In clarification, the maintainer selected shared
ingredients plus method-specific ingredients or quantities.

Recipe Model §4.2 previously listed oven and sous vide preparations with different
instructions as separate recipe identities. That blanket example conflicts with
the new requirement. This ADR records the authorized exception explicitly and
extends [ADR-0005](0005-model-recipe-revisions-and-translations.md) without changing
its one-revision publication and translation guarantees.

## Decision

Represent alternative cooking methods for the same dish as cooking options within
one stable recipe identity and content revision. Each option has authored
instructions, timing, equipment, and the relevant ingredient quantities. Common
ingredients can be shared; method differences must be explicit. Sous vide followed
by searing can be one complete option. Different instructions or technique-specific
ingredient changes alone do not require another recipe identity; genuinely different
dishes may still be separate recipes.

Keep one active draft and one published revision pointer. Options share a recipe
base yield and are translated as part of that revision. Publication, authorization,
optimistic concurrency, frozen history, and decimal calculation guarantees remain
in force. Public content must identify the method being read and printed.

## Implementation baseline

The [cooking-options specification](../docs/cooking-options.md) defines:

- Stable option/ingredient/step identities and one editor-selected default.
- Common versus option-owned ingredient lines with original decimal quantities.
- Full instruction sequences, timings, and localized equipment text per option.
- Explicit inclusion/exclusion of draft options and a coherent included set across
  published locales. Missing required text makes a locale ineligible for that set.
- All-or-nothing saved-revision publication and explicit warnings when an update
  removes an option or language previously available to readers.
- Static SSR for the selected method, ordinary method links as a fallback, and small
  local JavaScript enhancement preserving servings/checks and selected-method printing.
- Backward-compatible reading of legacy single-method snapshots without rewriting
  frozen history or inventing alternative cooking directions.

The maintainer's subsequent model/compatibility/validation task authorizes the Core
representation and limits. They are implemented with an explicit versioned reader.
The subsequent server-operations task implements both-format saves/review/publication,
removal confirmation, safe projections, and SSR query selection while protecting the
old editor. The maintainer’s subsequent editor/reader task authorizes and implements
option authoring, saved-plan approval, visible SSR links and local switching, with
mobile, fallback, disconnected and native print validation. No import, translation, or
fabricated cooking content is authorized by this decision.

## Alternatives considered

- Separate recipes for every technique duplicate dish identity, translations, and
  shared ingredients and do not meet the maintainer's requested reading experience.
- Mixed alternative instructions in one unstructured step list make timing,
  equipment, quantity differences, and printing ambiguous.
- Independent publication per method/locale adds divergent current content and
  expands the editorial lifecycle beyond the approved coherent-revision model.
- An executable step graph or generic override engine adds unnecessary complexity
  for two complete authored cooking paths.

## Consequences

Readers can choose a preparation without leaving the dish's recipe identity. The
editor and publication checks must account for every included method and its
translations. Public projections must exclude unfinished option content server-side,
including data hidden by the UI. Legacy compatibility and mobile payload cost need
explicit tests. Cooking-test evidence applies only to the method actually tested.

## Related documents

- [Reader/editor design](../docs/design.md#77-cooking-options)
- [Recipe model](../docs/recipe-model.md#43-cooking-options)
- [Editorial workflow](../docs/editorial-workflow.md#104-cooking-option-completeness)
- [Implementation backlog](../docs/backlog.md#rec-001--sous-vide-and-traditional-cooking-options)
