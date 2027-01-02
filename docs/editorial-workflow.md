# Madness Kitchen — Editorial Workflow v0.1

Implementation status: draft save, translation review, authorized preview, combined approval/publication, stale-version checks, and unpublishing are implemented. See the [first-workflow implementation record](implementation-milestone.md). Cooking-test records, restoration, and draft deletion remain outside this checkpoint.

- Status: First workflow accepted and implemented; extended editorial features draft
- Scope: Draft editing, translation review, preview, publication, and unpublishing
- Cooking options: [Server workflow and editor/reader implemented](cooking-option-ui-validation.md) under ADR-0006
- Related documents:
  - `inventory-and-format.md`
  - `mvp-scope.md`
  - `architecture.md`
  - `recipe-model.md`

## 1. Purpose

Define how recipe content moves from source material to a published page.

The workflow must:

- Permit incomplete drafts.
- Preserve published content during editing.
- Make publication explicit.
- Prevent stale edits from silently overwriting newer work.
- Represent translation and cooking-validation states truthfully.
- Remain practical for a single administrator.

No separate reviewer account or multi-stage approval system is required
for the first release.

## 2. Decision status

The implementation brief authorizes:

- One active draft per recipe.
- Editable drafts and immutable published revisions.
- Publication of one coherent revision containing its eligible translations.
- Missing translations permitted unless the launch policy requires both.
- Explicit confirmation when publication removes a previously available language.
- Retention of previously published revisions.
- Optimistic concurrency for saving and publication.
- Explicit saving rather than automatic saving in the MVP.

These first-workflow decisions were explicitly authorized by the implementation brief. ADR-0005 records acceptance.

## 3. Independent state dimensions

Do not represent every aspect of a recipe with one status field.

Track these dimensions separately:

| Dimension | Examples |
|---|---|
| Revision state | Draft, Frozen |
| Editorial readiness | Imported, Needs clarification, Ready for review, Approved |
| Public availability | Unpublished, Published |
| Translation readiness | Incomplete, Needs review, Reviewed |
| Cooking validation | Unknown, Not tested, Tested |

Public availability is determined by the Recipe's published revision pointer.

Cooking validation does not determine editorial approval automatically.

## 4. Editorial readiness

### 4.1 Imported

Source material has been captured.

It may contain:

- Missing quantities.
- Personal event notes.
- Inconsistent terminology.
- Unsupported claims.
- Incomplete translations.

Imported content is not assumed ready for publication.

### 4.2 Needs clarification

Known problems prevent approval.

Each blocker should explain:

- What is missing or conflicting.
- Why it matters.
- What would resolve it.

Do not invent missing quantities or safety guidance to make the record complete.

### 4.3 Ready for review

Required content has been assembled.

The draft is ready for the publication checklist.

This status does not itself authorize publication.

### 4.4 Approved

The current draft version has passed editorial review.

Approval records:

- Administrator.
- Date and time.
- Draft version reviewed.
- Eligible translations.

Any subsequent content edit invalidates approval.

### 4.5 Published

Published is a public-availability state rather than an editable
editorial-readiness state.

The interface may display a Published badge, but publication is represented
by the Recipe's pointer to a frozen revision.

A recipe may simultaneously have:

- A published revision.
- A separate draft awaiting review.

## 5. Creating a recipe

The administrator creates a recipe identity and its first draft.

Initial defaults:

- Editorial readiness: Imported.
- Public availability: Unpublished.
- Cooking validation: Unknown.
- No publication timestamp.
- No assumption of translation completeness.

A minimal draft may be saved before all recipe fields are complete.

The application assigns stable identifiers.

## 6. Editing drafts

### 6.1 Saving

Saving persists the current draft without publishing it.

Draft-save validation checks structural correctness, including:

- Valid field formats.
- Valid identifiers.
- Valid ordering.
- Valid numeric values where supplied.
- Consistent quantity kinds and scaling rules.

Missing publication-required content may remain in a draft.

### 6.2 Explicit save

The MVP uses an explicit Save draft action.

The editor distinguishes:

- Unsaved changes.
- Save in progress.
- Save succeeded.
- Save failed.

A success message appears only after the server confirms persistence.

### 6.3 Leaving the editor

Warn about unsaved changes when the application can detect navigation
away from the editor.

Do not imply that this warning can prevent every browser closure,
connection loss, or device interruption.

### 6.4 Editing approved content

Any content change:

- Increments the draft's concurrency version.
- Clears its approval.
- Updates affected translation-review states.
- Returns editorial readiness to an appropriate pre-approval state.

Changing an internal administrative note need not invalidate recipe-content
approval if that note is explicitly excluded from the content snapshot.

## 7. Editing a published recipe

When editing begins:

1. Load the current published revision.
2. Create a draft copy if no active draft exists.
3. Preserve the published revision unchanged.
4. Apply edits to the draft only.

The editor clearly identifies:

- Current published revision.
- Current draft revision.
- Whether the draft contains unpublished changes.

Public queries continue to return the published revision.

## 8. Translation workflow

### 8.1 Supported locales

Initial locales:

- `en`
- `fr-CA`

Interface localization and recipe translation are separate responsibilities.

### 8.2 Translation states

| State | Meaning |
|---|---|
| Incomplete | Required localized fields are missing |
| Needs review | Text exists but has not been reviewed against the current draft |
| Reviewed | Required text has been reviewed against the current draft |

### 8.3 Changes to shared content

Changes to shared content invalidate review of affected translations.

Examples:

- Ingredient added or removed.
- Quantity changed.
- Instruction added, removed, or reordered.
- Equipment requirement changed.
- Yield or timing changed.
- Cooking option structure, inclusion/default, or ingredient applicability changed.

For the MVP, conservatively invalidate all translation reviews after a
shared-content change unless the application has a clear, tested rule
for identifying unaffected translations.

### 8.4 Changes to localized content

Changing localized recipe content invalidates review of that locale.

It does not automatically invalidate another locale unless shared content
also changed.

### 8.5 Reviewing a translation

Before marking a translation Reviewed, verify:

- All required localized fields exist.
- Ingredient names and preparation notes match the shared ingredient lines.
- Instructions match the current step structure.
- Quantities embedded in prose do not contradict scaling.
- Equipment and timing descriptions remain accurate.
- Adaptation, storage, and allergen notes are consistent.

### 8.6 Missing translations

Do not silently fill missing localized fields from another language.

The public application identifies unavailable languages explicitly.

Whether every launch recipe must include both languages is controlled
by the approved MVP language policy.

## 9. Preview

Preview shows the saved draft through the public recipe presentation.

Requirements:

- Administrator authorization.
- Visible draft indicator.
- No appearance in public search or navigation.
- No public caching of draft content.
- No assumption that an unguessable URL is sufficient protection.
- Yield adjustment uses draft quantities.
- Language selection includes available draft translations.
- Cooking selection includes saved draft options with explicit excluded/incomplete labels.

If the editor has unsaved changes, explain that preview reflects the saved
version and offer to save first.

Preview does not publish content or mark it approved automatically.

## 10. Publication validation

Publication checks the exact saved draft version.

### 10.1 Required content

Verify:

- Title and description.
- Appropriate cuisine or inspiration classification.
- Dish type.
- Positive base yield.
- Required timing information.
- Equipment information.
- Ingredient quantities or valid nonnumeric quantity text.
- Ingredient and instruction consistency.
- Complete ordered instructions.
- Relevant ingredient and allergen checks.
- Storage and reheating guidance where offered.
- Source references.
- Required translation completeness.

### 10.2 Editorial checks

Verify:

- Cultural and adaptation wording.
- Unsupported health or safety claims.
- Relevant cooking safety guidance.
- Scaling limitations.
- Correct representation of cooking-validation evidence.
- Absence of unresolved publication blockers.

Automated field validation does not replace editorial judgment.

### 10.3 Translation eligibility

A translation is eligible when:

- Required localized fields are complete.
- Its review applies to the current draft version.
- Its slug is valid and available.
- The launch language policy permits the resulting language set.

At least one eligible translation is required.

### 10.4 Cooking option completeness

Core rules and option-aware save/review/publication/preview operations are implemented.
Publication plans identify the exact saved option/locale set and required removal
acknowledgments. The option editor now displays this saved plan and requires the
method-removal acknowledgment. See the [editor/reader checkpoint](cooking-option-ui-validation.md).

Follow [the cooking-options specification](cooking-options.md). At least one option
must be included, with an included default. Validate timing, step structure, and
ingredient applicability, then require localized names, equipment, instructions,
and applicable ingredient text for every included option in each eligible locale.
An incomplete/excluded option can remain in the saved snapshot, but must never
enter public projections, HTML, hidden panels, or browser data.

The included option set is shared across published locales. If English covers
both methods and French lacks one, French is ineligible for that publication;
do not silently publish a smaller method set or substitute English text. Existing
language-removal warning/confirmation still applies. Shared option changes invalidate
all translation reviews; localized option changes invalidate that locale's review.

Review each method's equipment, ingredients, timing including finishing, safety
instructions, sources, and any method-specific guidance. Automated completeness
does not establish culinary correctness or cooking validation. Evidence applies
only to the actual method and saved content tested. No auto-generated alternatives.

## 11. Approval

Approval applies to:

- One saved draft version.
- A specific set of eligible translations.

Approval does not persist across later content changes.

For the MVP, the same administrator may edit, review, approve, and publish.

The interface may combine approval and publication into one deliberate
action if it:

- Presents the review checklist.
- Identifies the exact draft version.
- Identifies the included languages.
- Records approval and publication accurately.

A separate approval screen is not mandatory.

## 12. Publication confirmation

Before publication, show:

- Recipe title.
- Revision number.
- Languages included.
- Whether this replaces an existing publication.
- Slug changes.
- Previously available languages that will become unavailable.
- Relevant warnings.

For option-aware content, also list included methods, the default, excluded draft
work, and previously public methods being removed. Require explicit acknowledgment
of option removals. Revalidate this exact option/language set and saved version in
the existing publication transaction; there is no independent method publication.

Do not display Publish as an ordinary save action.

Publication requires an explicit administrator action.

## 13. Publication transaction

The server:

1. Authorizes the administrator.
2. Confirms the draft still matches the reviewed version.
3. Revalidates publication requirements.
4. Freezes the revision.
5. Updates the published revision pointer.
6. Clears the active draft pointer.
7. Updates slug history.
8. Records the publication event.
9. Commits the transaction.

If any required step fails:

- Do not expose a partial publication.
- Preserve the draft where possible.
- Return a clear failure result.
- Do not report success.

Public queries must observe either the previous publication or the completed
new publication.

## 14. Language publication policy

Authorized and implemented initial policy:

- Publication selects one coherent revision.
- Eligible translations within that revision become public together.
- Incomplete or unreviewed translations remain unavailable.
- The public application does not fall back to an older revision for one
  language while showing a newer revision in another.

If a previously available translation is omitted:

- Show an explicit warning before publication.
- Require confirmation of the resulting language availability.
- Preserve its historical content.
- Do not expose it as current published content.

This policy was authorized in the implementation brief and is implemented.

## 15. Unpublishing

Unpublishing removes the Recipe's public publication pointer.

It does not delete:

- Recipe identity.
- Frozen revisions.
- Draft content.
- Sources.
- Cooking-test records.
- Publication history.

After successful unpublishing:

- Public recipe content is unavailable.
- Search and browse results exclude the recipe.
- Historical slugs do not bypass the unpublished state.
- Relevant application caches are invalidated, if caching exists.

The administrator receives a clear confirmation.

Previously downloaded or printed copies cannot be withdrawn by unpublishing.

## 16. Publishing history

Retain a minimal event history containing:

- Event ID.
- Recipe ID.
- Action.
- Revision ID, when applicable.
- Administrator ID.
- UTC timestamp.
- Optional reason.

Initial actions:

- Approved.
- Published.
- Unpublished.

This is an editorial history, not a replacement for operational logs.

## 17. Restoring earlier content

A direct rollback control is outside the initial required workflow.

If restoration is introduced:

1. Select a retained revision.
2. Copy it into a new draft.
3. Review current requirements and translations.
4. Publish it as a new revision.

Do not edit a frozen historical revision.

Do not bypass current publication validation.

## 18. Discarding a draft

Discarding an unpublished draft may be supported.

Before discarding:

- Identify the draft clearly.
- Warn that unsaved and saved draft changes will be lost.
- Require explicit confirmation.
- Verify that the draft is still the version displayed.

Discarding a draft must not change the current published revision.

Do not delete cooking-test evidence or other retained references silently.

If retained evidence references the draft, preserve a snapshot or block
destructive deletion until retention rules are defined.

## 19. Concurrency conflicts

### 19.1 Draft save conflict

If the draft changed after loading:

- Reject the stale write.
- Explain that newer changes exist.
- Preserve available local input.
- Offer a reload or comparison path.

Do not silently use last-write-wins behaviour.

### 19.2 Publication conflict

If the draft changed after review:

- Reject publication.
- Require a fresh preview and review.
- Do not publish a different version from the one confirmed.

### 19.3 Duplicate actions

Repeated clicks must not create duplicate revisions or publication events.

The server must distinguish an already-completed operation from a new request.

## 20. Cooking validation

Cooking validation is tracked independently.

### Unknown

Available evidence does not establish whether the recipe was cooked.

### Not tested

The preparation is explicitly identified as untested.

### Tested

A cooking test identifies the content actually cooked.

A test record includes:

- Date.
- Tester.
- Revision or captured draft version.
- Modifications made.
- Outcome.
- Notes.

Testing an earlier revision does not automatically validate a modified one.

A failed or inconclusive test remains part of the evidence.

Editorial approval must not silently replace or reinterpret test outcomes.

## 21. Source handling

When normalizing source material:

- Preserve the original source reference.
- Distinguish source instructions from editorial corrections.
- Record material adaptations.
- Separate personal schedules from canonical instructions.
- Identify missing details as blockers.
- Avoid asserting ownership or permission without evidence.

Importing source text does not imply approval for public publication.

## 22. Error handling

### Validation failure

Show actionable field-level errors and a summary.

### Authorization failure

Reject the operation server-side.

### Connection failure

Preserve available editor input and explain whether saving was confirmed.

### Unexpected failure

Provide a recoverable message and log diagnostic details server-side.

If the outcome of a save or publication is uncertain, reload current server
state before repeating the action.

## 23. Core invariants

1. Saving a draft does not publish it.
2. Draft edits do not modify frozen revisions.
3. Approval applies to an exact draft version.
4. Content edits invalidate approval.
5. Public content comes from the published revision only.
6. Draft preview requires authorization.
7. Publication is atomic.
8. Publication cannot silently omit a previously available language.
9. Translation review applies to current content.
10. Stale writes do not overwrite newer edits silently.
11. Unpublishing preserves historical content.
12. Cooking validation remains separate from editorial approval.
13. Failed operations are not reported as successful.
14. Public controls cannot invoke administrator operations without authorization.

## 24. Acceptance scenarios

### Scenario A — Incomplete draft

An administrator saves a recipe without complete timing information.

Expected:

- Draft save succeeds if supplied values are structurally valid.
- Missing timing appears as a publication requirement.
- Public visitors cannot access the draft.

### Scenario B — Published recipe edit

An administrator changes ingredient quantities in a new draft.

Expected:

- Public quantities remain unchanged.
- Draft preview shows the new quantities.
- Approval and affected translation reviews require renewal.

### Scenario C — Missing translation

A draft has reviewed English content and incomplete French content.

Expected:

- Publication follows the approved language policy.
- French is not silently assembled from English fields.
- Included languages are explicit before confirmation.

### Scenario D — Translation removed from current publication

The current publication supports both languages, but the new draft has only
one eligible translation.

Expected:

- Publication warns that a language will become unavailable.
- Confirmation is required.
- Historical translated content remains retained.

### Scenario E — Stale save

The draft changes in another editor session.

Expected:

- The stale save is rejected.
- Newer server content remains intact.
- The administrator can recover available local input.

### Scenario F — Stale publication

The administrator reviews a draft, but it changes before publication.

Expected:

- Publication is rejected.
- A fresh review is required.

### Scenario G — Unpublish

An administrator unpublishes a recipe.

Expected:

- Public content and discovery access are removed.
- Historical URLs do not expose the recipe.
- Revisions and editorial evidence remain available internally.

## 25. Authorized first-workflow decisions

- [x] One active draft per recipe.
- [x] Explicit saving in the MVP.
- [x] Approval tied to an exact draft version.
- [x] Content edits invalidate approval.
- [x] Publication selects one coherent multilingual revision.
- [x] Only complete, reviewed translations become public.
- [x] Removal of a published language requires explicit confirmation.
- [x] Previously published revisions are retained.
- [x] Unpublishing preserves recipe history.
- [x] Stale saves and publication attempts are rejected.
- [x] Same administrator may edit, approve, and publish.
- [x] Direct rollback UI is deferred.
