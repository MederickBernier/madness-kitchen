# Cooking options within one recipe

- Status: Core model, legacy compatibility, server operations/projections, and SSR query selection implemented; option editor/local selector pending.
- Authorization: Maintainer's documentation-first task, 2027-01-01.
- Confirmed scope: Sous vide and traditional options within the same recipe,
  each with appropriate instructions, timing, and equipment. The maintainer also
  selected shared ingredients plus method-specific ingredients or quantities.
- Decision: [ADR-0006](../adr/0006-cooking-options-within-one-recipe.md).

The product direction and model baseline were authorized by the maintainer's
implementation task. The [model checkpoint](cooking-option-model-validation.md)
records the implemented format-2 model, explicit legacy reader, rules, and tests.
The reader/editor interaction rules below remain the next implementation baseline;
the existing editor retains format 1. The [server checkpoint](cooking-option-operations-validation.md)
implements both-format operations, safe projections, and SSR method queries; new
option-editor and local-switching interactions remain pending.

## Recipe and option boundaries

One dish has one stable recipe ID, localized recipe URL, active draft, and current
published revision. A revision contains its cooking options, common content, and
translations. A cooking option is a complete, authored way to prepare that dish.

- Sous vide and skillet/oven instructions may be alternatives in that recipe.
- Sous vide followed by a skillet finish is one option containing both techniques,
  not two alternatives. Its equipment and timing include the finishing step.
- Recipes need not offer both options when only one is documented.
- Materially different dishes can still have separate recipe identities. A change
  in cooking technique or the necessary accompanying ingredient differences alone
  does not force a separate identity.

Each option has a stable UUID scoped to the recipe, retained through revisions
and translations. Copying an option creates a new ID and new step IDs. Reordering,
renaming, or translating an option does not change its ID. Do not reuse retired IDs
for a different preparation. One explicitly selected default is shared by locales.

Ingredient option references and step IDs must resolve inside that same revision.
Save-time validation rejects duplicate option/step IDs and dangling references;
drafts can still omit incomplete content such as timing or instruction text.

## Reader experience

Place a labelled **Cooking method** selector below the introduction and before
the quick facts. Use the editor's descriptive names, such as “Sous vide + skillet
finish” and “Skillet.” “Traditional” should identify the actual preparation rather
than imply cultural authenticity. A single-option recipe needs no selector.

Conceptual mobile order:

```text
Recipe title and introduction
Cooking method: [Sous vide + skillet finish] [Skillet]
Selected method: Skillet
Preparation / Cooking / Waiting / Total elapsed
Jump to ingredients / Print recipe
Equipment for this method
Servings and ingredients for this method
Numbered instructions for this method
Common guidance and relevant method notes
```

Selecting a method updates its label, all quick facts, equipment, applicable
ingredients, full instruction sequence, and method notes together. Never combine
one method's timing with another's instructions or equipment. Recipe-wide notes
remain visible. Method notes supplement them; contradictory guidance needs editorial
correction before publication. Temperatures, durations, and doneness cues stay in
the appropriate authored steps and are never calculated from another method.

Keep the selected servings through method changes and calculate applicable amounts
from their original quantities. Keep checks by ingredient UUID for the current page:
common checks remain visible; method-only checks are remembered when switching away
and back. Different method quantities use different ingredient IDs and independent
checks. Clear checks clears common and all method checks. Reset yield leaves the
selected method and checks intact. There is no persistence across visits.

Method links wrap on narrow screens, have visible focus and a selected indication
beyond color, and work with keyboard Enter. Use ordinary links inside labelled
navigation, with `aria-current` on the selection; do not apply tab semantics without
implementing the tab keyboard pattern. Keep focus on the activated link and announce
a short selection update. Hide inactive panels from visual and accessibility reading
order, with unique element IDs throughout. No required content depends on hover.

### URL and progressive enhancement

Keep the recipe's existing localized path. Use `?method=<option-id>` to select an
option for reloads, bookmarks, and language links. With no parameter, show the
editor-selected default. For an unknown, excluded, or removed option, show the
default with a localized explanation that the requested method is unavailable.
Do not reveal whether a supplied ID belongs to a draft or excluded option.

Render the chosen option's complete base recipe in initial SSR HTML. Method links
are normal GET links, so another option remains reachable if JavaScript fails.
After enhancement, switch between already-rendered published option panels locally,
update the current URL with `replaceState`, and retain yield/check state without
creating a history entry for every switch. Browser reload restores the method from
the URL. Ordinary new-page/language navigation retains the current base-yield startup
behavior; language links preserve recipe and method identity.

No .NET browser runtime, public server circuit, or selection API is introduced.
The small module must handle initial load and Blazor enhanced navigation without
duplicate listeners. Loaded method switching, portion adjustment, and checks remain
usable when the server disconnects. Offline loading of an unopened page remains
outside scope. Before enhancement, portion controls remain disabled as today.

### Printing and recipe cards

Print the selected method name, its timing, equipment, applicable ingredients at
the current yield, instructions, and relevant common/method guidance. Exclude other
methods and selector controls. Use the same live DOM, including unblurred decimal
input. Draft prints retain their saved-revision/unpublished warning. Include the
recipe URL with its method parameter so the preparation can be identified later.

Until richer discovery is implemented, cards use the default published option's
duration with its method label. They may indicate that another cooking option is
available. Do not present one unlabelled duration as applicable to every method.
Existing method classification applies per option; richer filters/tagging remain
separate work.

## Snapshot design

Continue the typed JSON revision snapshot in PostgreSQL `jsonb`; do not add a
separate publication store or independent option lifecycle. Implemented Core fields
(Core and server operations implemented; option editor/local selector pending):

| Location | Data |
| --- | --- |
| Recipe content | Content format version, existing identity-independent common fields, shared base yield/unit and scaling constraints, default option ID, ordered options, grouped ingredient lines, translations |
| Cooking option | Stable ID, include-in-publication flag, existing method classification, preparation/cooking/waiting/total minutes, ordered step IDs, source references |
| Ingredient line | Existing stable ID, original decimal amount/range/unit/scaling rule, optional cooking option ID |
| Locale content | Existing recipe title/slug/description, group and ingredient text, common guidance, option translations keyed by option ID |
| Option translation | Authored name, equipment text, step text keyed by that option's step IDs, method notes |

An ingredient line with no option ID applies to every option. A line with an option
ID applies only to that option. Preserve the existing group/line order when filtering
for the selection and omit empty groups. If an amount differs by method, represent
each method's amount as its own option-owned line; do not also include a common line
for that amount. Names alone do not establish ingredient identity, and the software
must not silently merge or sum lines. The editor must make scope explicit.

All options use one base yield, yield unit, and numeric scaling constraints. This
keeps the selected servings meaningful when switching methods. Option-specific
batch guidance belongs in method notes; different yield semantics require a later
decision. Decimal/range/fixed/nonnumeric behavior stays under the existing C# reference
and browser parity contract. No quantity override engine or unit conversion is added.

Each option owns a complete ordered instruction sequence, including preparation and
finishing. Repeating authored common steps is acceptable initially; there is no
branching step graph or executable recipe language. Use the current localized
multiline equipment field per option, with essential equipment/capacity and optional
items identified in the text. A structured equipment catalog is unnecessary.

Timing uses the existing nonnegative whole-minute fields on each option. Preparation,
cooking, and total elapsed are required for included options; waiting is optional
when inapplicable. Passive sous vide cooking is cooking time. Total elapsed is entered
and reviewed explicitly to account for overlaps, including finishing and rest where
applicable. Existing structural checks apply per option; no automatic time/temperature
conversion or culinary safety validation is inferred.

Core limits: at most eight options per revision; the existing overall limits of
200 ingredient lines, 100 instruction steps, and 200,000 serialized characters apply
across the complete snapshot, not separately to every option. Reassess limits only
against representative content and measured SSR startup cost.

## Editor, review, and publication

Keep title, description, classification unrelated to cooking method, base yield, and
recipe-wide guidance in the overview. Add a **Cooking options** section for add/copy,
rename, reorder, remove, default selection, and inclusion in the next publication.
Timing, equipment, and instruction editing belong to the selected option. Ingredient
rows show **All methods** or a specific method; the administrator can inspect the
effective list for each option. Provide buttons for keyboard reordering and explicit
handling of ingredient references when an option is removed.

New draft options begin excluded from publication, making unfinished work deliberate.
At least one complete option must be included, and the default must be included.
Removing an option with ingredient references requires reassignment or removal of
those draft lines; dangling IDs cannot be saved. Preserve their frozen history.
Saved preview can inspect included or excluded options, clearly identifying excluded
and incomplete content. Preview still requires server authorization and uses saved
content, not unsaved editor input. Missing draft fields are labelled rather than
borrowed from another option.

A draft may have no included option or valid default yet. Preview selects an
explicitly requested saved option, otherwise its saved default if present, otherwise
the first saved option. With no options, show an incomplete-draft message. This
preview behavior does not bypass the included-default requirement for publication.

Publish one coherent revision containing one shared set of included options across
all published locales. There is no separate option publication pointer. A locale
is eligible only when its common required text and **every included option** have
complete required names, equipment, instructions, and applicable ingredient text,
and the exact saved revision has been reviewed. Optional method notes may be absent.
Excluded-option content does not count toward completeness and never enters public
HTML, hidden panels, attributes, or browser data. The frozen snapshot may retain it
internally, as it already retains unavailable translation content.

For example, if English is complete for both included options and French is missing
sous vide steps, French is unavailable for that publication. Do not quietly show
only the skillet option in French or borrow English steps. Existing warnings and
confirmation for removal of a previously published language still apply. The editor
can instead finish the translation or explicitly exclude the unfinished option for
all locales before review.

Shared changes to options, inclusion, default, timing, steps, ingredient scope/order,
or quantities invalidate all translation reviews. Localized changes invalidate that
locale's review. Publication validates the exact saved version, all included options,
and eligible locales atomically under the existing concurrency rules. Confirmation
lists included options, the default, excluded work, languages, and any previously
public options being removed. Require explicit acknowledgment for option removal.

Sources and any cooking-test evidence identify the actual option and revision tested.
Testing sous vide does not establish that the skillet instructions were tested.
Missing method details remain editorial blockers; do not invent them or automatically
translate or derive the alternative. No cooking instructions or safety parameters
are supplied by this design document.

## Compatibility and implementation sequence

1. Implemented Core foundation: versioned snapshot reader and model/rule tests. Legacy single-method
   snapshots read as one included default option, preserving all current timing,
   equipment, steps, sources, locale availability, ingredient IDs, and quantities.
   Assign its option ID deterministically per recipe and preserve it when saving a
   new-format draft. Do not invent a sous vide or traditional alternative. Generic
   “Original method” labels for legacy data are interface localization, not recipe
   machine translation. New authored options require their own localized names.
   A missing format version identifies legacy content; an unknown future version
   must fail explicitly instead of being interpreted as an empty recipe.
2. Keep legacy frozen snapshots byte-for-byte unchanged. The explicit model adapter
   converts a copy in memory; the current editor continues saving legacy format 1.
   Server operations now support explicit format-2 saves, with translation reviews
   invalidated as required. The old editor presents new-format drafts read-only.
   No automatic startup data rewrite, database reset, or edit to applied migrations.
   Keep legacy reads supported while such published history is retained.
3. Implemented server follow-up: option-aware operations, publication plans/removal
   confirmation, safe public/preview projections, index filtering, and concurrency/
   HTTP tests. Merely reading content does not change persisted review state.
4. Add the option admin editor and local reader selector/enhancement. Saved preview
   and public SSR method-query selection are already integrated, retaining the
   decimal parity suite and current one-method flow.
5. Validate a representative, manually authored two-option fixture; review mobile,
   keyboard, no-JavaScript, disconnected, translation, and print behavior. Re-measure
   cold startup on the documented Slow 4G / 4× CPU profile against the three-second
   local goal before committing UI implementation. The current model milestone
   does not rewrite stored recipe content or introduce the reader/editor selector.

## Acceptance checks for implementation

- One recipe URL/identity offers both methods; switching changes all relevant content
  together and preserves yield and checks according to ingredient identity.
- Shared lines appear once, option-only lines do not leak across methods, and both
  endpoints, fixed/text rules, decimal boundaries, and reset/clear remain correct.
- Distinct methods cannot accidentally share step IDs or untranslated text. Invalid
  option references/defaults, empty included methods, and stale review/publication fail.
- The exact saved option set publishes atomically. Draft edits/excluded options do
  not change or leak into public pages, including hidden panels and URL requests.
- EN/fr-CA preserve method identity and use coherent eligible option sets. Language
  and method removal warnings identify what will disappear before confirmation.
- Query selection, invalid/retired IDs, reloads, enhanced navigation, no-JavaScript
  links, and server disconnection have the documented behavior.
- Each native print contains only the chosen method, correct equipment/times and
  selected decimal quantities; draft warnings and source identification are retained.
- Legacy public recipes and frozen history keep their original content and workflow;
  PostgreSQL transaction/authorization/concurrency checks still pass.

Core and PostgreSQL compatibility checks are recorded in the model checkpoint.
Server operations/projection/HTTP checks are recorded in the server checkpoint.
Option editor, local selector, native multi-method print review, and mobile UI
startup remeasurement remain pending.
