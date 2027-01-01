# Madness Kitchen — Design Direction v0.1

First-workflow design is implemented with standard Blazor components, custom CSS, system fonts, deliberate text-led cards, and localized public recipe controls. Publication in either language and browser-side public scaling are authorized by the brief; servings are adjustable initially. Full release design and accessibility conformance remain subject to review. See the [first-workflow implementation record](implementation-milestone.md).

- Status: Baseline implemented for the first workflow; release validation pending
- Scope: Public website and recipe administration
- Related document: `inventory-and-format.md`
- Technology direction: ASP.NET Core, Blazor, Entity Framework Core, PostgreSQL
- Cooking options: [Core and server projections implemented](cooking-option-operations-validation.md); option editor/local reader selector pending

## 1. Purpose

Madness Kitchen is an international recipe collection that will gradually expand into a practical cooking resource.

The first release helps visitors:

1. Find a recipe.
2. Understand the ingredients, equipment, and time required.
3. Adjust quantities for their desired number of servings.
4. Follow clear instructions while cooking.

The design must support future educational material without requiring those sections at launch.

## 2. Design identity

### 2.1 Direction

A warm international cookbook built for use in a real kitchen.

The visual identity combines:

- Warm backgrounds.
- Readable typography.
- Restrained food-inspired colours.
- Clear recipe layouts.
- Practical interactive controls.
- Actual food photography when available.

### 2.2 Personality

The name and editorial voice can express curiosity, experimentation, and humour.

Recipe instructions, quantities, and controls must remain precise.

“This week in Madness Kitchen…” can serve as a recurring introduction to featured recipes without implying a mandatory weekly publishing schedule.

### 2.3 Core principles

1. Help visitors reach the recipe quickly.
2. Make essential information easy to scan.
3. Design for phones and kitchen use.
4. Make interactive behaviour predictable.
5. Keep navigation aligned with available content.
6. Support English and French Canadian.
7. Treat accessibility as part of the design.
8. Allow recipes to publish without photographs.
9. Separate public cooking information from editorial administration.

## 3. Visual system

### 3.1 Colour direction

| Role | Direction | Intended use |
|---|---|---|
| Page background | Warm ivory | Main reading surfaces |
| Surface | White or light cream | Cards, panels, forms |
| Primary text | Deep charcoal | Instructions and body text |
| Primary accent | Dark paprika red | Primary actions, selected states, links |
| Secondary accent | Muted olive | Supporting details and secondary emphasis |
| Borders | Warm neutral grey | Panel and field boundaries |
| Status colours | Distinct accessible colours | Errors, warnings, success, editorial status |

Exact colour values remain to be selected and checked for contrast.

Colour must not be the only way to communicate status or meaning.

### 3.2 Typography

| Element | Direction |
|---|---|
| Site identity and major titles | Readable serif |
| Body text and instructions | Clean sans-serif |
| Controls and forms | Same sans-serif family |
| Quantities | Clear numerals with consistent alignment |

Typography must support:

- English and French accents.
- Legible fractions and measurement units.
- Comfortable reading on small screens.
- Browser zoom and user text-size preferences.

Avoid decorative typefaces for instructions and controls.

### 3.3 Spacing and layout

Use a consistent spacing scale across pages and components.

Prioritize:

- Clear separation between recipe sections.
- Comfortable spacing between instruction steps.
- Adequate touch targets.
- Controlled line lengths.
- Layouts that tolerate long dish names and translations.

Avoid fixed-height containers for variable recipe text.

### 3.4 Photography

Prefer photographs of the actual prepared dish.

When images are used:

- Keep framing and cropping reasonably consistent.
- Preserve a useful focal point across screen sizes.
- Provide appropriate alternative text.
- Record attribution and usage permission where applicable.
- Identify illustrations when they do not show the actual result.

Missing photographs must not prevent publication.

Recipe cards without images should use a deliberate text-led layout rather than broken-image placeholders.

## 4. Public navigation

### 4.1 Initial navigation

- Madness Kitchen — home.
- Recipes.
- About.
- Search.
- Language selection: EN / FR.

Search may be an integrated header control rather than a separate navigation link.

### 4.2 Future navigation

Introduce these sections when useful content exists:

- Techniques.
- Spice Blends.
- Equipment.
- Buying Ingredients.
- Meal Planning.

Do not display empty sections as active destinations.

### 4.3 Language behaviour

Language selection should preserve the current recipe when its translation exists.

If a translation is unavailable:

- State that clearly.
- Offer the available language or a route to the selected language’s recipe index.
- Do not silently present another language as if it were translated.

Use explicit language labels with accessible names.

## 5. Homepage

### 5.1 Purpose

Explain the website briefly and help visitors discover recipes immediately.

### 5.2 Content order

1. Site identity and a short introductory sentence.
2. Recipe search.
3. Featured recipe, when selected.
4. Latest published recipes.
5. Browse links for useful classifications.
6. Brief introduction to the project.

### 5.3 Featured recipe

An optional feature can use the heading:

“This week in Madness Kitchen…”

The feature should link to a published recipe and contain:

- Dish name.
- Short description.
- Photograph, when available.
- Clear recipe link.

The homepage must remain complete when no featured recipe is selected.

## 6. Recipe index

### 6.1 Purpose

Help visitors find an appropriate recipe without requiring knowledge of its original name.

### 6.2 Initial capabilities

- Search by dish name and ingredient.
- Filter by cuisine or regional inspiration.
- Filter by dish type.
- Filter by cooking method.
- Clear active filters.
- Show a useful empty-results state.

Filters should reflect published content.

### 6.3 Recipe cards

Each card should show:

- Dish name.
- Short description.
- Photograph, when available.
- Total elapsed time.
- Cooking method.
- Cuisine or regional inspiration.

Display active time as well when long passive cooking makes total time misleading.

Avoid overcrowding cards with badges.

### 6.4 Responsive behaviour

- Use a single-column or compact layout on narrow screens.
- Expand to a grid as space permits.
- Keep search and active filters easy to find.
- Provide a compact filter interface on mobile.
- Preserve search and filter state when returning from a recipe.

## 7. Recipe page

### 7.1 Primary objective

Allow someone to cook successfully from the page on a phone or desktop.

### 7.2 Information order

1. Dish name and descriptive translation.
2. Short introduction and relevant adaptation note.
3. Cooking method selection and its quick facts (selection is the planned extension).
4. Jump-to-recipe and print actions.
5. Photograph, when available.
6. Equipment.
7. Portion selector and ingredients.
8. Numbered instructions.
9. Allergen and ingredient checks.
10. Storage and reheating.
11. Substitutions and supporting notes.
12. Related recipes, when relevant.

Critical safety information must also appear at the step where it is needed.

### 7.3 Quick facts

Show:

- Original recipe yield.
- Active preparation time.
- Cooking time.
- Waiting time, when applicable.
- Total elapsed time.

Avoid implying that overlapping durations should simply be added together.

### 7.4 Desktop layout

Where space permits:

- Ingredients occupy a narrower column.
- Instructions occupy the main reading column.
- Supporting information follows the main recipe.

A sticky ingredient panel is optional and must not create scrolling or accessibility problems.

### 7.5 Mobile layout

Use one reading column.

- Place ingredients before instructions.
- Make the portion selector easy to operate.
- Allow long ingredient names and translated text to wrap.
- Avoid controls that obscure content.
- Keep navigation compact.

### 7.6 Instruction presentation

Use:

- Numbered steps.
- Clear paragraph spacing.
- Explicit temperatures and useful timing.
- Observable doneness cues.
- Short supporting notes where necessary.

Do not hide essential instructions in tooltips or hover interactions.

### 7.7 Cooking options

Planned extension; authoritative product direction is recorded in
[ADR-0006](../adr/0006-cooking-options-within-one-recipe.md), with the complete
[interaction/model specification](cooking-options.md).

One recipe can offer **Sous vide + skillet finish** and **Skillet**, or other authored
options appropriate to that dish. Combined techniques can be one option; an
alternative method is another complete preparation. Use descriptive localized
names and one editor-selected default, without treating “traditional” as an
authenticity claim.

- Place a labelled **Cooking method** group before the timing/equipment summary.
  Ordinary links have visible selected/focus states and wrap on narrow screens.
- Change the method name, timing, equipment, applicable ingredients, instructions,
  and method notes together. Keep recipe-wide guidance visible.
- Preserve servings and common ingredient checks on method changes. Remember each
  option-only check within the page; ingredient IDs, not names, determine identity.
- Keep a complete readable SSR selection and normal GET links when enhancement is
  unavailable. With the small module ready, switch locally without server requests.
- Use the method query parameter for reloads and language links. Invalid or retired
  choices show the default and an explanation, without exposing draft availability.
- Keep keyboard focus on the activated link, announce a concise update, and remove
  inactive method panels from the visible and accessibility reading order.

Do not show another method's times, instructions, or equipment while switching.
No animation, new cooking mode, or selection persistence across visits is needed.

## 8. Portion scaling

### 8.1 Purpose

Update ingredient quantities when the visitor changes the recipe yield.

### 8.2 Controls

Provide:

- Decrease button.
- Editable yield value.
- Increase button.
- Reset action.
- Visible original yield.

Use the recipe’s yield unit.

Examples:

- Servings.
- Pieces.
- Millilitres.

Not every recipe produces servings.

### 8.3 Calculation

For proportionally scalable ingredients:

displayed quantity =
original quantity × selected yield ÷ original yield

Always calculate from the original stored quantity.

Do not repeatedly scale already-rounded displayed values.

### 8.4 Display rules

- Use readable fractions where appropriate.
- Apply consistent locale-aware number formatting.
- Convert display units only where the conversion is defined.
- Avoid excessive decimal places.
- Preserve meaningful quantity ranges.
- Keep “to taste” and similar nonnumeric quantities as text.

Ingredient-specific scaling exceptions must be supported where necessary.

### 8.5 Behaviour

Changing yield must:

- Update quantities immediately when interactivity is available.
- Preserve ingredient checkbox state.
- Preserve the visitor’s reading position.
- Leave the stored recipe unchanged.
- Provide clear feedback for invalid input.

Reject zero, negative, and invalid yield values.

Any upper limit must be explicit rather than silently clamping input.

### 8.6 Limits of scaling

Changing ingredient quantities does not automatically change:

- Cooking temperatures.
- Cooking times.
- Equipment capacity.
- Cooking stages.
- Number of required batches.

Display recipe-specific batch-size guidance where relevant.

Some ingredients require practical guidance, such as fractional eggs or seasoning adjustments.

### 8.7 Instruction consistency

Avoid embedding fixed ingredient quantities in prose where doing so would conflict with scaling.

Prefer:

“Add the stock.”

If a step requires a specific portion of an ingredient, that allocation must remain consistent with the scaled recipe.

### 8.8 Noninteractive behaviour

The base recipe must remain readable if interactive features fail or are unavailable.

Do not present enabled-looking portion controls that cannot operate.

## 9. Ingredient checkboxes

Ingredient rows may include checkboxes for use during preparation.

Checkboxes must:

- Have clear accessible labels.
- Remain associated with the correct ingredient after scaling.
- Use more than colour to indicate completion.
- Support a reset action.
- Leave the underlying recipe unchanged.

Account synchronization is outside the initial scope.

## 10. Print layout

Provide a print-friendly version containing:

- Recipe title.
- Selected cooking method and its timings (planned cooking-options extension).
- Selected yield.
- Ingredient quantities matching that yield.
- Equipment.
- Instructions.
- Relevant safety and allergen notes.
- Recipe URL or other source identification.

Exclude:

- Main navigation.
- Interactive buttons.
- Administrative controls.
- Decorative sections that do not help cooking.

Printing must not silently revert scaled quantities to the original yield.

For cooking options, print only the selected method's equipment, applicable
ingredients, instructions, and common/method guidance. Keep the method name and
method URL in the output; exclude the selector and all inactive method panels.
Printing immediately after quantity input or method selection uses the current
DOM. Saved-draft warnings remain visible in print.

## 11. Accessibility and interaction

### 11.1 Baseline

Target WCAG 2.2 AA, with verification during implementation.

The design must provide:

- Semantic headings.
- Labelled form controls.
- Keyboard navigation.
- Visible focus indicators.
- Adequate contrast.
- Comfortable touch targets.
- Meaningful error messages.
- Support for zoom and text resizing.
- Reduced-motion support.

### 11.2 Dynamic updates

Portion changes should be understandable to assistive technology.

Avoid announcing every changed ingredient separately when a concise update would be clearer.

Do not move keyboard focus unexpectedly.

### 11.3 Motion

Keep motion restrained.

Avoid:

- Automatic carousels.
- Flashing effects.
- Decorative animation that interferes with reading.

### 11.4 Content resilience

Layouts must tolerate:

- Long original dish names.
- French text expansion.
- Missing photographs.
- Large ingredient quantities.
- Multi-line preparation notes.
- Different measurement units.

## 12. Administration interface

### 12.1 Purpose

Provide a focused workspace for creating, translating, reviewing, and publishing recipes.

Use the public visual identity with a more compact administrative layout.

### 12.2 Recipe list

Include:

- Search.
- Editorial-status filter.
- Cuisine filter.
- Translation-state filter.
- Create recipe action.
- Clear draft and published indicators.

### 12.3 Editor sections

- Overview.
- Ingredients.
- Cooking options (planned extension).
- Instructions.
- Translations.
- Media.
- Publishing.

### 12.4 Overview

Edit:

- Title and description.
- Cuisine or regional inspiration.
- Adaptation notes.
- Dish type.
- Base yield.
- Preparation, cooking, waiting, and total times.
- Equipment.

When cooking options are implemented, timing and equipment move from this current
single-method overview into each option. Title, description, shared yield and
scaling constraints, and recipe-wide guidance remain common.

### 12.5 Ingredient editor

Support:

- Ingredient groups.
- Quantity and optional upper quantity.
- Unit.
- Ingredient name or reference.
- Preparation.
- Optional status.
- Scaling rule.
- Row ordering.

The cooking-options extension labels each line **All methods** or its owning method.
Different method quantities are separate lines, not hidden overrides of a common
amount. Let the editor inspect each method's effective list and omit empty groups
in the reader. Explicitly resolve ingredient references when removing an option.

Provide keyboard-accessible alternatives to drag-and-drop reordering.

### 12.6 Instruction editor

Support:

- Adding and removing steps.
- Editing step text.
- Reordering steps.
- Translated instructions.
- Validation feedback.

For cooking options, edit the selected method's complete ordered sequence, including
common preparation and finishing steps where needed. Do not mix mutually exclusive
directions into one numbered list or infer an alternative from another method.

### 12.7 Translation editor

Make missing and outdated translations visible.

Associate translations with the recipe revision they represent.

Shared quantities and recipe identity must not be duplicated independently for each language.

With cooking options, show completeness per included method within the locale.
A locale requires all included methods to be complete and reviewed as one saved
revision. Do not silently show fewer methods in one language or fill missing text
from another language.

### 12.8 Primary actions

Keep these actions easy to locate:

- Save draft.
- Preview.
- Publish.
- Unpublish, when applicable.

Show:

- Current editorial status.
- Unsaved changes.
- Last successful save.
- Validation problems.
- Current published revision.

### 12.9 Preview

Preview should use the public recipe presentation.

It should support:

- Portion scaling.
- Cooking option selection, including labelled excluded/incomplete draft options once implemented.
- Language selection where available.
- Clear identification as a draft preview.

Side-by-side editing and preview may be introduced later.

### 12.10 Publishing behaviour

Editing a published recipe must create or modify a draft without immediately changing the public recipe.

Publishing must explicitly identify:

- Recipe revision.
- Language or translations being published.
- Missing required information.
- Any unresolved publication blockers.

The planned option extension also identifies the included method set and default,
unfinished excluded work, and any previously public methods being removed. Method
and language removal require explicit acknowledgment before publishing the saved
version. Save and preview continue to leave published content untouched.

### 12.11 Cooking option editor

Planned controls: add/copy, name, reorder, remove, choose default, and include in the
next publication. New draft options start excluded. Each has its own timing,
localized equipment text, instructions, notes, and source references. Copying creates
new option/step IDs; it does not imply cooking validation. At least one included
option and an included default are required to publish.

Offer keyboard buttons for ordering and clear field errors naming method and locale.
Keep the current explicit save, unsaved-change feedback, stale-edit handling,
saved-preview boundary, and server connection-loss guidance.

## 13. Initial reusable components

Candidate components include:

- Site header.
- Language selector.
- Recipe search.
- Filter controls.
- Recipe card.
- Quick-facts panel.
- Yield selector.
- Ingredient group.
- Ingredient row.
- Instruction list.
- Recipe note.
- Editorial-status indicator.
- Validation summary.
- Admin action bar.

Component boundaries may change after the first prototypes.

## 14. First-release scope

### Included

- Homepage.
- Recipe index.
- Search and basic filters.
- Responsive recipe pages.
- Portion scaling.
- Ingredient checkboxes.
- Print layout.
- EN and FR-CA presentation.
- Recipe administration.
- Draft preview and publishing states.
- Clear missing-content and validation states.

### Deferred

- Public accounts.
- Synchronized favourites.
- Personal recipe collections.
- Shared shopping lists.
- Meal planning.
- Community submissions.
- Comments and ratings.
- Focused cooking mode.
- Extensive technique and spice sections.
- Dark theme.
- Advanced editor layouts.

Deferred features remain candidates rather than commitments.

## 15. Design validation sequence

### Step 1 — Mobile recipe page

Validate:

- Reading order.
- Portion controls.
- Ingredient wrapping.
- Instruction readability.
- Long titles.
- Missing photograph.
- English and French layouts.

### Step 2 — Desktop recipe index

Validate:

- Search visibility.
- Filter behaviour.
- Card density.
- Image and text-only cards.
- Empty results.
- Responsive transitions.

### Step 3 — Ingredient editor

Validate:

- Structured quantity entry.
- Ingredient groups.
- Reordering.
- Optional and nonnumeric quantities.
- Validation.
- Preview consistency.

### Step 4 — Complete workflow

Validate:

Create draft → enter ingredients and steps → preview → scale portions →
publish → edit a new draft while the published revision remains unchanged.

## 16. Implementation selections and remaining design choices

- Exact colour palette.
- Font families and hosting.
- Publication in either EN or FR-CA is authorized.
- Public controls use the small local widget over Blazor SSR under accepted ADR-0004.
- Display rounding and unit-conversion rules.
- Whether selected yield persists between visits.
- Image dimensions and cropping conventions.
- Standard Blazor components and custom CSS are authorized.
- Default search ordering.
- Servings adjust initially; pieces, g, and ml display fixed yields.

These decisions should be resolved through prototypes and implementation planning.

## 17. Acceptance criteria

The first design is acceptable when:

- A visitor can find and open a recipe on mobile.
- Essential information is readable without interaction.
- Yield changes update quantities consistently.
- Scaling does not misrepresent cooking times.
- Ingredient selection survives yield changes.
- Printed quantities match the selected yield.
- Missing images do not break layouts.
- Language switching behaves explicitly.
- Keyboard users can operate public and admin controls.
- Administrators can distinguish drafts from published content.
- Editing a published recipe does not alter its public revision until publication.
