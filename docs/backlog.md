# Requested improvements

These items record product requests. Each status distinguishes implemented work
from future additions; schedule unfinished work as a bounded task.

## REC-001 — Sous vide and traditional cooking options

Status: Implemented through the option-aware editor and visible local reader selector; local validation complete.

The maintainer selected documentation first on 2027-01-01 and confirmed shared
ingredients plus method-specific ingredient/quantity differences. See
[the specification](cooking-options.md) and
[ADR-0006](../adr/0006-cooking-options-within-one-recipe.md).

A recipe should be able to offer both sous vide and traditional cooking
directions, such as a skillet or whichever equipment the preparation calls for.
Clearly distinguish alternative cooking paths from a method that combines
techniques, such as sous vide followed by a skillet finish.

Implemented behavior:

- Show the instructions, equipment, cooking/waiting times, and temperatures
  appropriate to each path, with any ingredient differences made explicit.
- Preserve serving adjustment and make printing reflect the chosen cooking path.
- Support EN/fr-CA content and the existing draft, review, and publication workflow.
- Include only editorially reviewed directions; do not generate missing alternative
  instructions or infer that either method has been cooking-tested.

The [recipe variant policy](recipe-model.md#42-variants) now explicitly permits
method alternatives within one recipe. The specification covers public selection,
method-specific ingredients/instructions/timing/equipment, printing, admin editing,
coherent translation/publication, and legacy single-method compatibility.

[The model checkpoint](cooking-option-model-validation.md) records versioned snapshots,
legacy conversion, ingredient applicability, completeness/review rules, and tests.
[The server checkpoint](cooking-option-operations-validation.md) adds safe public/
authorized preview projections, publication planning/removal confirmation, SSR
query selection, and public search filtering. The [editor/reader checkpoint](cooking-option-ui-validation.md)
completes option authoring, saved-plan approval/removal warnings, method selection,
local servings/checks, native printing and mobile startup validation. Existing
single-method workflows and stored/frozen snapshots remain intact. Next: bounded
editorial review of a real two-method recipe before publication.
