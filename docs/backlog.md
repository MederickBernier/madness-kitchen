# Requested improvements

These items record product requests, not implemented behavior or automatic
additions to the current milestone. Schedule each as a bounded task.

## REC-001 — Sous vide and traditional cooking options

Status: Core model, legacy compatibility, and validation implemented; workflow/UI pending.

The maintainer selected documentation first on 2027-01-01 and confirmed shared
ingredients plus method-specific ingredient/quantity differences. See
[the specification](cooking-options.md) and
[ADR-0006](../adr/0006-cooking-options-within-one-recipe.md).

A recipe should be able to offer both sous vide and traditional cooking
directions, such as a skillet or whichever equipment the preparation calls for.
Clearly distinguish alternative cooking paths from a method that combines
techniques, such as sous vide followed by a skillet finish.

When implemented:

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
Next bounded implementation step: option-aware server operations and safe public/
authorized preview projections, then editor and public selection. The current
single-method website and existing stored snapshots remain intact.
