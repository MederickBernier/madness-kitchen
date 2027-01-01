# Madness Kitchen — MVP Scope v0.1

Checkpoint: the current implementation brief combines the first recipe workflow with draft isolation, language eligibility, a minimal index, checks, and printing. It does not authorize the entire release scope below. See the [first-workflow implementation record](implementation-milestone.md).

- Status: First workflow and cooking-option Core/server operations implemented; option editor/local selector pending; full release scope draft
- Target: First public release
- Related documents:
  - `inventory-and-format.md`
  - `design.md`

## 1. Purpose

The first release establishes Madness Kitchen as a usable international recipe collection.

Visitors must be able to:

1. Find a recipe.
2. Understand its ingredients, equipment, and timing.
3. Adjust ingredient quantities to their desired yield.
4. Follow the instructions on a phone or desktop.
5. Print the recipe with the selected quantities.

Administrators must be able to create, edit, preview, publish, and unpublish recipes.

Educational sections and advanced planning tools will be added incrementally.

## 2. Scope status

The capabilities below define the proposed MVP.

The first-workflow brief confirms publication in either EN or FR-CA and initial servings-only adjustment. The remainder of this document describes the broader proposed public release.

Technical implementation details belong in the architecture and recipe-model documents.

Additional product requests are tracked in the [requested improvements backlog](backlog.md),
including sous vide and traditional cooking options for a recipe. These entries
do not imply implemented behavior or automatically expand the current milestone.

The 2027-01-01 maintainer task specifically authorizes cooking-options design and
documentation first. [The resulting specification](cooking-options.md) covers
same-recipe methods with distinct instructions, timing, equipment, and ingredient
differences. The [Core model, legacy reader, and validation](cooking-option-model-validation.md)
and [server operations/projections](cooking-option-operations-validation.md) are
implemented. The option editor/local selector remain the next milestones; the
existing single-method workflow is retained.

## 3. Users

### 3.1 Public visitor

A visitor can browse and use published recipes without an account.

### 3.2 Administrator

An authenticated administrator can manage recipes and publication.

The initial release does not include public registration, contributor accounts, or multi-stage editorial approval.

## 4. Public website

### 4.1 Homepage

The homepage includes:

- A short introduction to Madness Kitchen.
- Access to recipe search.
- Recently published recipes.
- Links to useful browsing categories.
- An optional featured recipe.

A featured recipe is not required for the homepage to function.

### 4.2 Recipe index

Visitors can:

- Browse published recipes.
- Search by recipe name and ingredient name.
- Filter by cuisine or regional inspiration.
- Filter by dish type.
- Filter by cooking method.
- Clear search and filters.

Search and filters must not expose drafts or unpublished content.

Empty results provide a clear message and an action to reset criteria.

Advanced relevance ranking, typo tolerance, and ingredient-substitution search are outside the MVP.

### 4.3 Recipe page

Each published recipe displays:

- Name and short description.
- Cuisine or regional inspiration.
- Adaptation notes where applicable.
- Base yield.
- Preparation, cooking, waiting, and total elapsed times.
- Required equipment.
- Grouped ingredients.
- Ordered instructions.
- Relevant allergen and ingredient checks.
- Reviewed storage and reheating guidance where applicable.
- Optional photographs and supporting notes.

Photographs are not required for publication.

The base recipe remains readable when interactive features are unavailable.

### 4.4 Yield adjustment

Visitors can:

- Increase or decrease the selected yield.
- Enter a yield directly.
- Reset to the original yield.
- See ingredient quantities update.

Rules:

- Calculate from the original stored quantities.
- Preserve calculation precision; round only for display.
- Preserve nonnumeric quantities such as “to taste.”
- Scale both endpoints of numeric quantity ranges.
- Leave cooking times and temperatures unchanged.
- Display relevant batch-size guidance.
- Reject invalid yield values with clear feedback.
- Never change the stored recipe through public controls.

Servings are adjustable initially; other yield types are displayed without adjustment.

### 4.5 Ingredient checkboxes

Visitors can mark ingredients while preparing a recipe.

Checkbox state must:

- Remain associated with the correct ingredient.
- Survive yield changes on the current page.
- Have a reset action.
- Leave stored recipe data unchanged.

Persistence across visits and synchronization across devices are outside the MVP.

### 4.6 Print layout

Visitors can print a readable recipe containing:

- Recipe title.
- Selected yield.
- Quantities matching that yield.
- Equipment.
- Instructions.
- Relevant safety and allergen notes.
- Recipe source URL.

Navigation, administrative controls, and interactive buttons are excluded.

Printing must not silently restore the original quantities.

### 4.7 About page

A short About page explains:

- The purpose of Madness Kitchen.
- Its focus on international home cooking.
- How adaptations and recipe validation are represented.

### 4.8 Cooking options (Core/server operations implemented; editor/local selector pending)

One recipe may offer sous vide and traditional preparations with common ingredients
and method-specific ingredients/quantities. Selecting a method presents its full
instructions, equipment, timings, and relevant notes together. Preserve portion
adjustment, ingredient identity/checks, and selected-method printing. A combined
method such as sous vide plus skillet finishing is one complete option.

Default selection, SSR fallback, localization, revision publication, legacy
compatibility, and proposed limits follow [cooking-options.md](cooking-options.md).
No alternative directions are generated or assumed cooking-tested.

## 5. Languages

The application supports English and French Canadian content.

Requirements:

- Translations share the same recipe identity.
- Available languages are clearly indicated.
- Switching languages preserves the current recipe when a published translation exists.
- Missing translations are identified explicitly.
- The interface never presents untranslated content as a completed translation.

Publication is permitted in either language; complete reviewed translations are published together under ADR-0005.

Publication and translation behaviour is authorized in ADR-0005 and implemented as recorded in `editorial-workflow.md`.

## 6. Administration

### 6.1 Access

- Administrator authentication is required.
- Management operations require server-side authorization.
- Public visitors cannot create, edit, publish, or delete content.

### 6.2 Recipe management

Administrators can:

- Create a recipe draft.
- Edit recipe details and yield.
- Add and reorder ingredient groups.
- Add, edit, remove, and reorder ingredient lines.
- Add, edit, remove, and reorder instructions.
- Manage translated text.
- Enter editorial notes and cooking-validation information.
- Add an optional recipe photograph.
- Preview a draft.
- Publish an eligible revision.
- Unpublish a recipe.

Keyboard-accessible controls must be available for reordering.

### 6.3 Drafts and publication

- Drafts may contain incomplete information.
- Publishing validates required content.
- Validation errors identify the affected fields.
- Draft previews are restricted to authorized administrators.
- Editing a published recipe does not immediately change its public content.
- Publication requires an explicit action.
- Cooking validation remains separate from editorial approval.

Revision retention and language-specific publication rules follow `editorial-workflow.md` and ADR-0005.

### 6.4 Unsaved changes

The editor clearly distinguishes:

- Unsaved changes.
- Successfully saved drafts.
- Published content.

Failed saves must not be presented as successful.

## 7. Initial content

The initial publishing target is approximately 10–15 reviewed recipes.

This is a target, not a reason to publish incomplete material.

Before preparing the full batch, normalize three representative recipes:

1. A straightforward recipe.
2. A meal with multiple components.
3. A long-cooking or sous vide recipe.

Use these to validate the editorial format, data model, editor, and public presentation.

The existing 149-entry inventory is a source backlog, not a requirement to import or publish every entry before launch.

## 8. Accessibility and responsive behaviour

The design targets WCAG 2.2 AA.

The release must support:

- Mobile and desktop layouts.
- Keyboard operation.
- Visible focus indicators.
- Labelled controls.
- Readable contrast.
- Browser zoom and text resizing.
- Clear validation messages.
- Meaningful feedback for dynamic quantity changes.

Essential content must not depend on hover interactions.

## 9. Out of scope

The first release excludes:

- Public accounts and registration.
- Public recipe submissions.
- Comments and ratings.
- Synchronized favourites.
- Personal recipe collections.
- Shopping-list generation.
- Meal planning.
- Nutrition calculations.
- Medical dietary recommendations.
- Automated allergen-safety guarantees.
- Comprehensive ingredient taxonomy.
- Unit conversion beyond explicitly implemented rules.
- Automated translation.
- Extensive technique, spice, equipment, or buying guides.
- Advanced cooking mode.
- Dark theme.
- Bulk recipe-import tooling.

Existing recipes may be entered manually for the first batch. Import tooling can follow once the target model is stable.

## 10. Acceptance criteria

### 10.1 Find and read a recipe

Given a published recipe:

- A visitor can find it through browsing or a supported search.
- Supported filters return appropriate published results.
- The recipe is readable on mobile and desktop.
- Draft content remains inaccessible to public visitors.

### 10.2 Adjust yield

Given a recipe with scalable quantities:

- Changing yield recalculates quantities from the base recipe.
- Reset restores the original yield and quantities.
- Nonnumeric quantities remain unchanged.
- Cooking times and temperatures remain unchanged.
- Invalid input produces clear feedback.
- Ingredient checkbox state survives the adjustment.

### 10.3 Print a recipe

Given an adjusted recipe:

- Printed yield matches the selected yield.
- Printed ingredients match the displayed quantities.
- Instructions and relevant notes remain available.
- Site navigation and interactive controls are excluded.

### 10.4 Manage a draft

Given an authenticated administrator:

- A draft can be created and saved.
- Ingredients and instructions can be edited and reordered.
- Incomplete fields do not prevent saving a draft.
- Preview reflects the saved draft.
- Preview supports yield adjustment.

### 10.5 Publish and revise

Given a valid draft:

- Publication requires an explicit administrator action.
- Invalid publication attempts identify missing requirements.
- Successful publication makes the approved content publicly available.
- Later draft edits do not alter the published revision.
- Unpublishing removes public access to recipe content.

### 10.6 Language behaviour

Given available translations:

- The interface identifies their languages correctly.
- Language switching reaches the corresponding published translation.
- Missing translations produce explicit guidance.

### 10.7 Cooking options (pending implementation)

- One recipe identity/URL supports two complete methods and one default.
- Switching updates ingredients, equipment, timings, and steps coherently, preserving
  yield and checks by ingredient identity; invalid method links give clear guidance.
- Printing and saved preview identify the selected method and use its correct content.
- Included methods publish together from the exact reviewed revision. Incomplete
  locale/method text and excluded draft content are not silently exposed.
- Old single-method recipes remain readable and editable without rewriting history.
- Mobile, keyboard, no-JavaScript, disconnected, EN/fr-CA, and decimal behavior retain
  their documented guarantees. Cooking-option tests remain to be run after implementation.

## 11. Decisions requiring confirmation

### MVP-001 — Launch language policy

Options:

- A. Require EN and FR-CA for every launch recipe.
- B. Publish recipes in either language and add translations incrementally.

Proposed default: B.

Reason: translation work should not block publication of otherwise complete recipes.

Status: Confirmed by the first-workflow implementation brief; option B selected.

### MVP-002 — Initial adjustable yield types

Options:

- A. Support servings initially.
- B. Support servings, pieces, and mass/volume yields initially.

Proposed default: A.

Recipes with other yield types may still be published with a fixed yield.

Reason: validate scaling and display behaviour before introducing additional yield semantics.

Status: Confirmed by the first-workflow implementation brief; option A selected.

## 12. Implementation milestones

### Milestone 1 — First complete recipe workflow

Create draft → enter ingredients and instructions → preview →
adjust yield → publish → read public recipe.

### Milestone 2 — Revision and language workflow

Edit a published recipe → retain the published version →
manage translations → publish an update.

### Milestone 3 — Discovery and kitchen use

Recipe index → search and filters → ingredient checkboxes →
print adjusted recipe.

### Milestone 4 — Initial content and release preparation

Normalize the initial collection, verify accessibility, and complete
deployment, backup, and restore preparations.

## 13. Completion rule

The MVP is complete when:

- The confirmed scope is implemented.
- Acceptance criteria pass.
- Initial recipes meet publication requirements.
- Known limitations are documented.
- Deployment and recovery procedures are ready.

Features deferred from the MVP do not block release.
