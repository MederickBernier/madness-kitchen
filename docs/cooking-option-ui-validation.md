# Cooking-option editor and reader checkpoint

Status: Implemented and validated locally, 2027-01-01.

The maintainer authorized the option-aware editor and visible reader selector
after the [server checkpoint](cooking-option-operations-validation.md), following
[ADR-0006](../adr/0006-cooking-options-within-one-recipe.md) and the
[cooking-options specification](cooking-options.md). ASP.NET Core, the Interactive
Server admin, PostgreSQL, and static public/preview SSR remain in place. No new
API, browser framework, dependency, migration, or automatic data conversion was added.

## Implemented behavior

- New recipes use format 2. Legacy drafts retain the original editor until the
  administrator explicitly enables cooking options. Conversion uses the existing
  adapter on the current draft input, marks it unsaved, and requires save/review.
  Frozen snapshots and existing development recipes are not rewritten.
- Options support add, localized naming, copying, keyboard reorder buttons,
  removal, default selection and publication inclusion. Each has its own timing,
  equipment, complete ordered instructions, notes and internal sources. New and
  copied options start excluded. No alternative cooking directions are generated.
- Ingredient rows explicitly select All methods or one option. The selected
  method has an effective-ingredient inspection list. Copying duplicates only
  owned ingredient lines with fresh IDs and localized text; common lines remain
  shared. Copied steps get fresh IDs and independent text in both locales.
- Removal requires an explicit choice to delete owned draft lines or reassign
  them to All methods/a remaining option. Removing the default clears that choice;
  publication requires the administrator to select an included default again.
- The editor shows translation checks for the entire included set and the
  server's version-checked saved publication plan: included/excluded methods,
  default, reviewed languages, errors and option/language removals. Unsaved input
  labels that plan as the last saved plan. Method removal requires acknowledgment
  passed to the existing atomic publication operation. Dirty/conflict/reload
  behavior remains; a failed reload cannot pair new content with an old edit context.
- Public and authorized preview pages render all safely projected alternatives,
  with only the selected one visible and in the accessibility tree. Public HTML
  still excludes unfinished methods, private fields and unavailable translations.
  Ordinary method links select SSR content through `?method=<id>` without JavaScript.
- The small portion module switches the already rendered panels together, updates
  the URL with `replaceState`, language/jump links and printable source, retains
  servings and UUID-based checks, and announces the choice while focus stays on
  the link. A valid choice clears the unavailable-method fallback notice.
  Common checks synchronize across methods; separate owned lines keep
  independent checks. Reset retains method/checks; clear removes checks across all
  panels. Enhanced language/navigation loads initialize the replacement controls
  without duplicate handlers. Incomplete previews without a base yield do not
  offer unusable portion controls.
- Inactive panels stay hidden in print. Each panel's help/error IDs are unique,
  and the ingredient jump target follows the active method. Printing uses the live
  selected-yield DOM, including unblurred decimal input, and keeps draft warnings.

## Validation evidence

A new, manually authored **illustrative** recipe was created through the editor,
with a sous vide/finishing option and a skillet alternative. Its directions are
demonstration text, not cooking-tested instructions. Common beans use 400 g at
four servings; owned oil ranges are 1.25–2.5 and 2.5–5 tbsp. Bilingual names,
equipment and instructions were authored for this fixture only. Existing recipes
and administrator credentials were left unchanged.

Browser checks completed in the in-app Chromium browser and desktop Microsoft Edge:

- Create, edit, copy, explicitly save, preview, review EN/fr-CA and publish both
  methods. A later saved draft/excluded scratch option did not change the public
  method set. Removing the scratch option deleted only its owned draft line.
  Excluding a previously public method displayed the named removal acknowledgment;
  the fixture was restored to two included methods without publishing the test edits.
- Method switching retained 6.5 servings, common checks and remembered owned checks.
  Keyboard Enter retained link focus and updated the live announcement. Reset
  retained checks; clear removed them. Language navigation retained method identity
  and initialized working locale-specific portion controls. Canceling the reload
  confirmation preserved input; accepting restored the saved input.
- At 390 × 844, method links wrapped, portion controls were usable and document
  width equaled viewport width (no horizontal overflow).
- With JavaScript disabled in Edge DevTools, the French skillet page remained
  complete at original yield with disabled controls and a no-script explanation.
  Following the ordinary alternative-method link loaded the corresponding complete
  SSR content with JavaScript still disabled.
- After stopping the validation server, the loaded reader switched methods at
  7.25 servings, retained the common check and displayed 725 g beans and
  4.53–9.06 tbsp skillet oil. Opening new pages offline is outside scope.
- Native Microsoft Print to PDF produced one-page EN sous vide and FR skillet
  samples at unblurred 6.5/6,5 servings. Poppler-rendered pages were visually checked:
  only the selected method appeared, with correct equipment/times, 650 g beans,
  2.03–4.06 tbsp or 4,06–8,13 c. à soupe oil, and the method-specific source URL.

Release-publish cold startup was measured on the two-method French page at
390 × 844, Slow 4G and 4× CPU slowdown. The trace's ingredient-ready mark is
**1.664 seconds** after its matching navigation (one sample), below the local
three-second goal. Both panels were initialized before this mark. Trace metadata
confirms the profile, and finished resources have nonzero encoded transfer sizes.
This is a local diagnostic, not a physical-device or production network guarantee.
The earlier single-method 1.590/1.609-second measurements remain historical.

Ignored local evidence: `.local/mobile-startup/cooking-options-fr-cold-1.json.gz`,
`.local/print-mobile-validation/options-sous-vide-6-5.pdf`,
`options-skillet-fr-6-5.pdf` and their PNG renders. No credentials or browser
artifacts are committed.

Automated validation: 97 tests (77 Core, 20 PostgreSQL/HTTP), zero failed/skipped,
including the 27,194 C#/JavaScript decimal parity vectors. Added coverage exercises
copy/removal identities and reference integrity, both-format editor availability,
safe hidden panels, unique HTML IDs, selected query/language URLs and empty preview.
The affected HTTP/parity tests and the fallback/language browser smoke check
passed again after the final unavailable-notice fix. Locked restore, Release
build/publish, formatting, migration-drift and whitespace checks pass; build has zero warnings/errors. Docker PostgreSQL is healthy and
database tests use isolated schemas.

## Limits and next step

Selections/checks remain page-local. Full offline page loading, physical-device
testing, other browser engines and worst-case eight-option payload benchmarking
remain unverified. Admin input still needs the server connection and explicit
successful save; no new autosave/offline editor is introduced.

Next bounded step: editorial review of one real recipe with two fully authored
methods and complete EN/fr-CA content, using saved previews before publication.
The UI milestone does not supply or validate culinary instructions.
