# Cooking-option operations and projection checkpoint

Status: Server operations, safe projections, and SSR query selection implemented.
This historical server checkpoint is followed by the implemented
[option editor and local reader controls](cooking-option-ui-validation.md).

The maintainer authorized this stage after the [Core model checkpoint](cooking-option-model-validation.md),
following [the cooking-options specification](cooking-options.md) and ADR-0006.
No framework/package upgrades, new HTTP API, schema migration, startup data rewrite,
or development-content import is introduced.

## Server operations

- `Create(actor)` retains the existing format-1 workflow. The explicit
  `cookingOptions: true` argument creates an incomplete format-2 draft for callers
  preparing the new workflow. New options still default to excluded.
- `Edit` reads either snapshot format and copies retained published JSON to a new
  draft without rewriting history or changing identities. `ListAdmin` also handles
  either format. Reads do not update content or review state.
- `SaveDraft` accepts structurally valid format 1 or 2, including incomplete work.
  An explicit 1 → 2 save invalidates reviews; a 2 → 1 downgrade is rejected before
  any write. No-op saves retain reviews, localized changes invalidate that locale,
  and shared changes invalidate all reviews. Every operation still checks current
  administrator membership/stamp and stale versions on the server.
- `Review` requires complete common content and every included method in the locale
  for the exact saved revision/version. A missing method translation cannot yield
  a smaller public option set for that locale.
- `GetPublicationPlan(actor, id, version)` returns the saved revision/version,
  ordered included/excluded options and localized names, default, eligible reviewed
  locales, removed methods/locales, and validation errors. It is an authorized,
  version-checked read using the recipe row lock, with no content/version mutation.
- `Publish` rebuilds that plan in its transaction. Existing language removal still
  needs confirmation; the additional `confirmOptionRemoval` defaults to false.
  Removing a previously public method requires explicit acknowledgment. The exact
  saved option/language set freezes atomically, or the previous publication remains.
  Approval/publication events identify the immutable revision holding the option set.
- `Unpublish`, concurrency checks, slug reservations/history, and frozen JSON
  protection remain in place. Rejected publication attempts do not reserve slugs,
  freeze the draft, or move the public pointer.

The current single-method editor stays usable for format 1. For format 2 it shows
a read-only explanation and saved-preview access, withholding its legacy edit/
review/publish form. Server support does not make the old UI a safe option editor.

## Public and preview projections

The separate Core factories `RecipeProjection.Create` and `CreatePreview` construct
typed presentation data. The server authorizes preview before calling its factory;
there is no public preview flag or endpoint accepting client publication state.

`GetPublic(locale, slug, method)` still queries only the current frozen revision
and its published locale set. Its projection:

- Contains included options only, including the ingredient lists and method data
  that future local switching can use. Excluded IDs, names, ingredients, steps,
  equipment, and notes never enter public DTOs or hidden browser data.
- Omits internal editorial notes, blockers, raw source references, and unused
  translated ingredient records. Ingredient groups/lines retain their original
  order, decimals, identity, range/fixed/text rules, and applicable ownership.
- Sets the existing flat presentation fields from one selected method, keeping
  timing, equipment, ingredient quantities, instructions, and method notes coherent.
- Selects a valid requested included ID or the saved default. Malformed, foreign,
  excluded, and retired requests have the same generic unavailable/default behavior;
  it does not reveal whether the requested ID belongs to unfinished work.
- Exposes only coherent eligible language links, without borrowing text from
  another method, language, or historical revision.

`Preview(actor, id, locale, method)` reads the saved active draft after authorization.
It may include/select excluded work, labels excluded/incomplete content, and uses
the same domain rules to determine incompleteness without persisting a modified
candidate. Missing names/equipment/times/steps are explicit placeholders, never
another method's text. With no options it returns an explicit empty state. Internal
editorial/source fields remain outside even this cooking presentation DTO.

The bounded recipe index searches only projected ingredient names from included
methods. Excluded ingredients and orphaned translation dictionary entries cannot
affect matches. A format-2 card uses the default method's name and duration; legacy
cards retain their existing method classification and timing.

## SSR integration and compatibility

Public and saved-preview pages pass the optional `?method=<uuid>` query to these
operations. Language links and slug redirects preserve method identity. Format-2
pages display the selected method name and matching notes/facts; print uses that
same selected DOM and identifies the method URL. Preview warnings remain printable.
The existing decimal widget and assets are unchanged.

This stage adds query selection and safe rendering, not the visible method picker
or local switching enhancement. Method GET navigation initializes the normal base
yield; preserving yield/checks during a local method switch belongs to the next UI
stage. Offline local method switching, native multi-method print review, and mobile
startup remeasurement for that UI remain pending. No new performance result is claimed.

## Verification

Core cases cover coherent selection, legacy compatibility, defensive public locale
eligibility, generic fallback behavior, empty/incomplete previews, copy isolation,
and excluded/internal content absence from serialized public DTOs.

PostgreSQL/HTTP cases cover creation/save/review/publication for format 2, no-op and
localized/shared review changes, upgrade/downgrade boundaries, stale plans/saves/
review/publication, concurrent writers, method/language removal confirmation,
transaction rollback, legacy identity, frozen-byte preservation, unpublishing,
public index privacy, real login/private preview, read-only old-editor handling,
query selection, language links, and redirect preservation. Existing single-method
workflow and decimal parity tests remain in the suite. Tests use isolated schemas
in the opted-in local Docker PostgreSQL test database.

Final checks passed:

```powershell
dotnet restore MadnessKitchen.slnx --locked-mode -m:1
dotnet build MadnessKitchen.slnx -c Release --no-restore -m:1 -v:minimal
. ./scripts/Use-LocalEnvironment.ps1
dotnet test MadnessKitchen.slnx -c Release --no-build -m:1 -v:minimal
dotnet format whitespace MadnessKitchen.slnx --no-restore --verify-no-changes
dotnet ef migrations has-pending-model-changes --project src/MadnessKitchen.Web --configuration Release --no-build
dotnet publish src/MadnessKitchen.Web -c Release --no-build --no-restore -o .local/publish-cooking-operations -m:1 -v:minimal
git diff --check
```

The full suite passed **92 tests, zero failed/skipped** (72 Core and 20 PostgreSQL/
HTTP), including the existing 27,194 C#/JavaScript decimal parity vectors. The HTTP
option-selection/private-preview test was repeated after refining the empty-state
message. Release build had zero warnings/errors. Locked restore, formatting, and
publish passed; EF reported no pending model changes. Documentation links/fences
and whitespace were checked. Tests used the healthy Docker PostgreSQL 17.12 service
and isolated test schemas; existing development recipes were not modified.

The subsequent [editor/reader checkpoint](cooking-option-ui-validation.md) implements
that UI follow-up and supersedes the read-only format-2 editor described above.
