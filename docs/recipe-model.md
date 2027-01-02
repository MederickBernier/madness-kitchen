# Madness Kitchen — Recipe Model v0.1

Implementation status: first-workflow revision and translation rules are authorized and implemented. See the [first-workflow implementation record](implementation-milestone.md) for the structured JSON snapshot mapping, relational constraints, and deferred media/cooking-test capabilities. This document is not a claim that every proposed record type has a UI.

- Status: First-workflow policy accepted; broader model draft
- Cooking options: [Core, server operations and editor/reader implemented](cooking-option-ui-validation.md) under ADR-0006
- Scope: Recipe identity, revisions, translations, ingredients, and yield
- Related documents:
  - `inventory-and-format.md`
  - `mvp-scope.md`
  - `architecture.md`
  - `editorial-workflow.md`

## 1. Purpose

Define the information the application stores and the rules that keep it consistent.

The model must support:

- Structured recipe editing.
- Ingredient scaling.
- English and French Canadian translations.
- Draft changes isolated from published content.
- Traceable recipe revisions.
- Search and classification.
- Incremental expansion.

This document defines logical concepts and invariants.

Exact table names, EF Core mappings, indexes, and C# types will follow during implementation.

## 2. Decision status

The revision/translation policy in this model was authorized for implementation by the first-workflow brief and ADR-0005.

Authorized first-workflow choices:

- A revision contains shared recipe data and its translations.
- Publishing selects one complete revision.
- Translations can be missing.
- Available translations are published together with that revision.
- The initial adjustable yield type is servings.
- Ingredient lines do not require a comprehensive ingredient catalog.
- Published content revisions are immutable.
- Public slugs are localized and retain redirect history.

Authorization comes from the implementation brief. The exact initial database mapping and remaining limitations are recorded in implementation-milestone.md.

## 3. Model overview

| Concept | Responsibility |
|---|---|
| Recipe | Stable identity and publication pointers |
| Recipe revision | A version of shared content and translated content |
| Recipe translation | Language-specific recipe text |
| Ingredient group | Ordered component such as sauce or garnish |
| Ingredient line | Quantity, unit, preparation, and scaling behaviour |
| Instruction step | Ordered cooking instruction |
| Equipment item | Required or optional equipment |
| Classification | Cuisine, dish type, and cooking method |
| Media attachment | Recipe image and localized descriptive metadata |
| Source reference | Provenance |
| Cooking test record | Evidence of cooking validation |
| Slug history | Stable navigation through title and URL changes |

## 4. Recipe identity

### 4.1 Recipe

A Recipe represents the enduring identity of a preparation.

It contains:

- Recipe ID.
- Creation timestamp.
- Current draft revision ID, when present.
- Published revision ID, when present.
- Publication timestamp, when applicable.
- Concurrency token.

The Recipe ID remains stable when:

- The title changes.
- A translation is added.
- Quantities are corrected.
- A new revision is published.
- The URL slug changes.

Use an application-generated UUID for recipe identity.

### 4.2 Variants

A materially different preparation receives its own Recipe ID.

Examples:

- Pork and chicken versions with substantially different methods.
- A substantially different dish/result, beyond an alternative way to cook the same dish.
- An adaptation that changes the recipe beyond translation.

Related recipes may later be linked as variants.

A translation alone does not create a variant.

The maintainer's 2027-01-01 cooking-options task explicitly replaces the former
example that automatically separated oven and sous vide versions with different
instructions. Technique-specific directions and ingredient differences for the
same dish may now belong to one recipe under [ADR-0006](../adr/0006-cooking-options-within-one-recipe.md).

### 4.3 Cooking options

Core extension implemented; see [the complete specification](cooking-options.md)
and [model/compatibility checkpoint](cooking-option-model-validation.md).

- One revision owns ordered, stable cooking option IDs and one included default.
- Each option owns its method classification, timing, source references, and full
  ordered instruction sequence, with localized name, equipment text, steps, and notes.
- Base yield/unit and scaling constraints are shared. An ingredient line is common
  to all options or belongs to one option. Different amounts use distinct original
  decimal lines; do not merge them or duplicate quantities per language.
- Option IDs and instruction IDs retain identity through revisions/translations.
- The included option set is shared across published locales; completeness/review
  covers every included option. Excluded work stays internal to the saved snapshot.
- Legacy single-method content reads as one default option. Frozen history is never
  rewritten merely to adopt the new format.

These fields are implemented in Core format 2 and supported by server operations
and safe projections. The option-aware editor authors format 2; legacy drafts
retain format-1 editing until explicitly converted. See the [UI checkpoint](cooking-option-ui-validation.md).
Legacy conversion is explicit and never rewrites stored/frozen snapshots on read.

## 5. Recipe revisions

### 5.1 RecipeRevision

A revision contains a coherent snapshot of recipe content:

- Revision ID.
- Recipe ID.
- Revision number.
- Revision state.
- Base revision ID, when copied from an earlier revision.
- Base yield.
- Timing information.
- Ingredient groups and lines.
- Instruction steps.
- Equipment.
- Cooking options, their inclusion/default, and ingredient applicability (Core format 2 and server workflow implemented).
- Classifications.
- Translations.
- Media attachments.
- Source references.
- Editorial notes.
- Creation and modification timestamps.
- Change summary.
- Concurrency token.

### 5.2 Revision states

| State | Meaning |
|---|---|
| Draft | Editable working content |
| Frozen | Published previously or currently; content is immutable |

Whether a frozen revision is publicly visible is determined by the Recipe's
published revision pointer.

A previously published revision does not become editable when replaced
or unpublished.

### 5.3 Revision numbers

Revision numbers:

- Increase within a recipe.
- Are not reused.
- May contain gaps.
- Are independent of document format versions.

The recipe-model version and recipe content revision are separate concepts.

### 5.4 Draft creation

Editing a published recipe creates a draft copied from the published revision
unless a draft already exists.

At most one active draft exists per recipe in the initial implementation.

### 5.5 Publication

Publication:

1. Validates the draft.
2. Freezes its content.
3. Changes the Recipe's published revision pointer.
4. Clears the active draft pointer.
5. Records the publication event.

These changes occur atomically.

## 6. Translation model

### 6.1 RecipeTranslation

Each revision may contain one translation per supported locale.

Initial locales:

- `en`
- `fr-CA`

A translation contains:

- Locale.
- Title.
- Short description.
- Adaptation note.
- Storage and reheating guidance.
- Allergen and ingredient-check notes.
- Supporting notes.
- Localized URL slug.
- Editorial completeness state.

Ingredient, instruction, equipment, and image text is localized through
their corresponding records.

### 6.2 Shared data

Translations share:

- Recipe identity.
- Revision identity.
- Ingredient quantities.
- Units.
- Ingredient and instruction ordering.
- Base yield.
- Timing.
- Classifications.
- Scaling rules.

### 6.3 Localized data

Translations provide:

- Titles.
- Descriptions.
- Ingredient names.
- Ingredient preparation notes.
- Ingredient-group headings.
- Instruction text.
- Equipment labels.
- Supporting notes.
- Image alternative text.

### 6.4 Translation completeness

A locale is publishable only when its required text is complete.

The public application must not assemble a partially translated recipe by
silently borrowing missing fields from another language.

### 6.5 Translation freshness

Changing shared data invalidates the review state of affected translations.

Examples:

- Adding an ingredient requires its localized name.
- Changing quantities may require checking instruction text.
- Reordering steps requires verifying translated instructions.

A translation must be reviewed against the current draft before publication.

### 6.6 Publication policy

Authorized initial policy:

- Publish one coherent revision.
- Include only complete, reviewed translations.
- Do not automatically carry forward stale translations.
- Identify unavailable languages explicitly.

If a new revision lacks a previously available translation, publishing must
warn the administrator that the language will no longer be publicly available
for that recipe.

This policy is authorized by the implementation brief and implemented under ADR-0005.

## 7. Yield

### 7.1 Base yield

Each recipe revision defines:

- Quantity.
- Yield unit.

Examples:

- 4 servings.
- 12 pieces.
- 750 millilitres.

The base yield quantity must be greater than zero for publication.

### 7.2 Initial scaling scope

Authorized first-workflow behaviour:

- Servings support interactive adjustment.
- Other yield types may be stored and displayed as fixed yields.

Additional adjustable yield types can be introduced after their behaviour
is defined.

### 7.3 Scaling factor

For supported adjustable yields:

scaling factor = selected yield / base yield

Ingredient quantities are calculated from their original stored values.

### 7.4 Scaling restrictions

A revision may include:

- Scaling enabled or disabled.
- Optional minimum supported yield.
- Optional maximum supported yield.
- Localized batch-size guidance.

Do not invent limits automatically.

Limits must reflect documented recipe or interface constraints.

## 8. Ingredient groups

### 8.1 IngredientGroup

An ingredient group contains:

- Group ID.
- Revision ID.
- Display order.
- Localized heading.

Examples:

- Meatballs.
- Sauce.
- Rice.
- Garnish.

An unlabelled default group supports simple recipes.

### 8.2 Ordering

Groups have a deterministic order.

Ingredient lines have a deterministic order within their group.

Display order is independent of translated text.

## 9. Ingredient lines

### 9.1 IngredientLine

An ingredient line contains:

- Line ID.
- Group ID.
- Display order.
- Quantity kind.
- Lower quantity, when applicable.
- Upper quantity, when applicable.
- Unit code, when applicable.
- Optional status.
- Scaling rule.
- Localized ingredient name.
- Localized preparation note.
- Localized quantity text, when applicable.

Examples:

- 800 g pork shoulder, cut into cubes.
- 2–3 tbsp soy sauce.
- 1 onion, finely chopped.
- Salt, to taste.
- Neutral oil, as needed.

### 9.2 Quantity kinds

| Kind | Representation |
|---|---|
| Exact | One positive numeric quantity |
| Range | Positive lower and upper quantities |
| Text | Localized quantity text without numeric scaling |

Zero quantities are not published as ingredient lines.

### 9.3 Numeric type

Use decimal values for quantities.

Do not store fractions only as formatted strings.

For example:

- Store `1.5`.
- Display `1½` where the formatting policy permits.

### 9.4 Range rules

For numeric ranges:

- Lower quantity must be greater than zero.
- Upper quantity must be at least the lower quantity.
- Both endpoints use the same unit.
- Both endpoints follow the line's scaling rule.

### 9.5 Ingredient names

The initial model allows localized ingredient names directly on ingredient lines.

A global ingredient catalog is not required.

A future ingredient reference may be added without removing recipe-specific
wording and preparation notes.

### 9.6 Optional ingredients

Optional status is explicit.

An optional numeric ingredient may still scale.

Optional does not mean allergen-free or irrelevant to ingredient checks.

## 10. Units

### 10.1 Controlled unit list

Use stable unit codes rather than arbitrary free-text unit identifiers.

Initial categories:

- Mass.
- Volume.
- Count.

Examples:

| Code | Meaning |
|---|---|
| g | Gram |
| kg | Kilogram |
| ml | Millilitre |
| l | Litre |
| tsp | Teaspoon |
| tbsp | Tablespoon |
| cup | Cup |
| item | Counted item |

The initial unit codes above are supported. Teaspoon = 5 ml, tablespoon = 15 ml, cup = 250 ml. No conversions are performed; source measures must be reviewed before entry.

### 10.2 Localized display

Unit labels are localized separately from numeric quantities.

Singular and plural presentation belongs to formatting.

### 10.3 Household measurements

Teaspoon, tablespoon, and cup definitions must be explicit.

Do not assume every source uses the same cup size.

Imported quantities retain their original meaning until reviewed and converted.

### 10.4 Conversions

Only defined conversions are permitted.

Do not convert:

- Ingredient volume to mass without ingredient-specific data.
- Whole ingredients to weight without a documented relationship.
- Different count units based on guesswork.

Display conversion must not mutate stored recipe quantities.

## 11. Ingredient scaling

### 11.1 Initial scaling rules

| Rule | Behaviour |
|---|---|
| Proportional | Multiply numeric quantities by the scaling factor |
| Fixed | Preserve numeric quantities |
| TextOnly | Preserve localized nonnumeric quantity text |

Unsupported rule combinations are invalid.

Examples:

- A numeric ingredient can be proportional or fixed.
- A text quantity uses TextOnly.
- A range scales both numeric endpoints when proportional.

### 11.2 Practical limitations

The model must not claim that proportional arithmetic guarantees equivalent
cooking results.

Recipe-specific notes may explain:

- Fractional eggs.
- Seasoning adjustments.
- Equipment limits.
- Batch cooking.
- Thickener or fermentation constraints.

More advanced scaling formulas are outside the MVP.

### 11.3 Precision and formatting

- Calculate using original decimal quantities.
- Retain calculation precision internally.
- Round only for display.
- Use locale-aware number formatting.
- Avoid presenting a small positive quantity as zero.
- Keep formatting deterministic.

Implemented display policy: two decimal places, midpoint away from zero, localized formatting. Positive values below display precision show < 0.01 (localized). Software quantity/yield input bounds are documented in implementation-milestone.md. Fraction typography is deferred.

## 12. Instructions

### 12.1 InstructionStep

An instruction step contains:

- Step ID.
- Revision ID.
- Display order.
- Localized instruction text.

A published translation must provide text for every required step.

In Core format 2, each option has a complete ordered step
sequence. Required text covers all included options for an eligible locale; steps
are not silently borrowed from another method or language.

### 12.2 Quantities in instructions

Avoid fixed quantities embedded in prose when they would contradict scaling.

Prefer:

“Add the stock.”

If a recipe uses divided quantities, publication requires clear instructions
that remain valid after scaling.

Structured ingredient allocations within steps are deferred unless required
by the first representative recipes.

### 12.3 Temperature and timing

Instruction text includes relevant temperatures, durations, and doneness cues.

Yield adjustment does not automatically rewrite these values.

Machine-readable step timers and temperature fields are outside the initial model.

## 13. Timing

A revision stores:

- Active preparation duration.
- Cooking duration.
- Waiting duration, when applicable.
- Total elapsed duration.

These are recipe-level fields in legacy format 1, used by the current editor. Core
format 2 stores the complete set on each option, with rules ensuring that its totals
are coherent. SSR now shows the queried/default option's own durations.
Total elapsed remains explicitly entered and reviewed.

Use whole minutes as the initial storage unit.

Rules:

- Durations cannot be negative.
- Waiting may be absent when inapplicable.
- Total elapsed time is entered and reviewed explicitly.
- Do not calculate total time by blindly summing overlapping activities.

Drafts may have missing timing fields.

Publication applies the completeness requirements from the editorial format.

## 14. Equipment

An equipment item contains:

- Equipment item ID.
- Revision ID.
- Display order.
- Required or optional status.
- Localized name.
- Localized capacity or usage note.

Examples:

- Required: stockpot, at least 5 litres.
- Required: sous vide circulator.
- Optional: cast-iron pan for finishing.

A comprehensive equipment catalog is outside the MVP.

Core format 2 uses localized multiline equipment
text per option, rather than introducing this proposed structured catalog. Equipment
shown and printed must belong to the selected method, including finishing equipment.

## 15. Classifications

Use controlled classifications for:

- Dish type.
- Cuisine or regional inspiration.
- Cooking method.

A recipe may have multiple cuisine and cooking-method associations.

Cuisine classification does not establish authenticity.

Allow an explicit inspired/fusion description where appropriate.

Store stable identifiers separately from localized labels.

Classification changes affecting published presentation must follow the
publication workflow or an explicitly documented metadata policy.

## 16. Images

A revision may reference zero or more media attachments.

An attachment contains:

- Attachment ID.
- Revision ID.
- Media asset reference.
- Display order.
- Localized alternative text.
- Caption, when applicable.
- Illustration disclosure, when applicable.

The media asset stores:

- Storage key.
- Media type.
- Dimensions.
- File size.
- Attribution and permission information where applicable.

A recipe does not require an image to publish.

Deleting a file must not break a retained or published revision.

## 17. Sources

A source reference contains:

- Source reference ID.
- Revision ID.
- Source type.
- Source identifier or URL.
- Source title.
- Notes.

Examples:

- Original Markdown collection.
- Conversation reference.
- Published cookbook.
- External recipe.
- Original development notes.

Source references preserve provenance but do not independently establish
permission, accuracy, or cooking validation.

## 18. Cooking validation

Cooking-test records are separate from publication state.

A test record contains:

- Test ID.
- Recipe ID.
- Tested revision ID or captured draft version.
- Test date.
- Tester.
- Modifications made during cooking.
- Outcome.
- Notes.

A test applies to the content actually cooked.

Do not automatically mark a later modified revision as tested.

The application may show that an earlier revision was tested without claiming
that the current revision was tested.

## 19. Editorial metadata

Editorial metadata includes:

- Completeness status.
- Publication blockers.
- Internal notes.
- Review date.
- Reviewer.
- Change summary.

Distinguish:

- Internal administrative notes.
- Public recipe notes.

Internal information must not enter public projections accidentally.

Detailed state transitions belong in `editorial-workflow.md`.

## 20. URLs and slugs

### 20.1 Localized slugs

Each published translation has a localized slug.

Example routes:

- `/en/recipes/boller-i-karry`
- `/fr-CA/recipes/boller-i-karry`

Implemented routes use /{locale}/recipes/{slug}; slugs are lowercase ASCII and unique per locale. Historical slugs remain reserved and redirect only while the current translation is public.

### 20.2 Slug uniqueness

Slugs must be unique within their locale.

Comparison and normalization rules must be explicit.

### 20.3 Slug history

Changing a published slug retains a redirect from its earlier public URL.

Historical slugs must not be reassigned in ways that make old URLs identify
a different recipe.

### 20.4 Unpublished recipes

Historical URLs do not bypass unpublishing.

Redirect resolution must still verify that the recipe and requested language
are publicly available.

## 21. Deletion

For the MVP:

- Unpublishing is supported.
- Permanent deletion of published recipe history is not a normal editor action.
- Discarding an unpublished draft may be supported.
- Media removal must respect existing references.

Detailed retention and deletion policies remain to be defined.

## 22. Concurrency

Draft saves use optimistic concurrency.

A save request includes the version originally loaded.

If the stored version changed:

- Reject the stale write.
- Return a conflict result.
- Preserve available administrator input.
- Require deliberate reconciliation.

Publication also checks that the draft being published is the version
the administrator reviewed.

## 23. Core invariants

1. Recipe identity is stable across revisions and translations.
2. A revision belongs to exactly one recipe.
3. At most one active draft exists per recipe.
4. A published pointer identifies a frozen revision of the same recipe.
5. Frozen content cannot be edited.
6. A revision contains at most one translation per locale.
7. Shared quantities are not duplicated independently by language.
8. Public translations satisfy their completeness requirements.
9. Published base yield is greater than zero.
10. Numeric ingredient quantities are positive.
11. Range upper quantities are not below lower quantities.
12. Ingredient and instruction ordering is deterministic.
13. Scaling uses original stored quantities.
14. Display rounding does not change stored values.
15. Public scaling never modifies recipe content.
16. Draft edits do not change published content.
17. Cooking tests identify the content actually tested.
18. Public queries exclude internal notes and unpublished revisions.
19. Slug changes do not silently break historical recipe identity.
20. Media deletion cannot break retained content references.

## 24. Authorized and implemented first-workflow decisions

- [x] Revision snapshot includes shared data and translations.
- [x] Publication selects one complete revision.
- [x] Only complete, reviewed translations are included in publication.
- [x] Missing translations are permitted under the launch language policy.
- [x] At most one active draft exists per recipe.
- [x] Published revisions are immutable.
- [x] Initial interactive scaling supports servings.
- [x] Ingredient lines can use localized names without a global catalog.
- [x] Unit definitions are controlled and explicit.
- [x] Localized slugs retain redirect history.
- [x] Cooking validation remains independent of editorial approval; evidence entry is deferred.

## 25. Model validation examples

Validate this model against:

1. A simple recipe with one ingredient group.
2. A meal with sauce, protein, and accompaniment groups.
3. A sous vide recipe with long passive cooking time.
4. An ingredient expressed as “to taste.”
5. A numeric ingredient range.
6. A recipe with one complete language and one incomplete translation.
7. A published recipe receiving a new draft.
8. A recipe with no photograph.
9. A non-serving recipe with a fixed yield.
10. A recipe whose translated slug changes.

Revise the model when these examples expose a concrete gap.
