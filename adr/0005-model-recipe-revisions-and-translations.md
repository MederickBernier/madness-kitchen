# ADR-0005 — Model Recipe Revisions and Translations

- Status: Accepted
- Date: 2026-12-20
- Extended: 2027-01-01 by [ADR-0006](0006-cooking-options-within-one-recipe.md), at the maintainer's explicit request
- Scope: Recipe identity, content revisions, and multilingual publication

## Context

Madness Kitchen requires:

- Stable recipe identity.
- Editable drafts.
- Published content that remains unchanged during editing.
- English and French Canadian translations.
- Shared ingredient quantities and yield.
- Traceable publication history.

Translations describe the same preparation and must remain consistent
with its ingredients, quantities, equipment, and instructions.

Editing one language or shared content can make another translation outdated.

The initial workflow must remain manageable for one administrator.

## Decision

Use:

- One stable Recipe identity.
- At most one active draft per Recipe.
- Recipe revisions containing shared data and localized content.
- Immutable content after publication.
- One published revision pointer per Recipe.
- Explicit translation completeness and review states.
- Publication of eligible translations from the same revision.

Do not serve different historical revisions as the current recipe
in different languages.

## Recipe identity

The Recipe ID remains stable across:

- Title changes.
- Translation additions.
- Quantity corrections.
- New publications.
- URL changes.

A materially different preparation may receive a separate Recipe ID.

Alternative cooking methods for the same dish can instead be options in one
recipe revision, including method-specific ingredient differences. Method changes
alone do not require a new identity. This extension is recorded in ADR-0006;
its Core model/legacy reader and option-aware server workflow/projections are
implemented, while the option editor/local selector remain pending.

Translation alone does not create a new recipe.

## Revision boundary

A revision contains a coherent snapshot of:

- Yield and timing.
- Ingredient groups and quantities.
- Ordered instructions.
- Equipment.
- Classifications.
- Localized content.
- Media references.
- Source references.

The planned cooking-options extension keeps the complete option set inside this
same revision boundary. It does not add publication pointers per option or permit
different current revisions by method or locale.

Editorial metadata may be stored separately where it does not alter
the recipe content snapshot.

## Draft behaviour

Drafts are editable and may be incomplete.

When editing published content:

1. Copy the published revision into a new draft.
2. Apply changes to the draft.
3. Preserve the current public revision.
4. Review and publish explicitly.

Saving a draft does not publish it.

## Published content

Publication freezes the selected revision's content.

The Recipe points to that revision as its current public version.

Replacing or unpublishing it does not make its content editable.

Retain earlier published revisions for traceability.

## Translation structure

Shared data includes:

- Recipe identity.
- Yield.
- Ingredient quantities and units.
- Ingredient and instruction ordering.
- Timing.
- Scaling rules.

Localized content includes:

- Titles and descriptions.
- Ingredient names and preparation notes.
- Group headings.
- Instructions.
- Equipment labels.
- Supporting notes.
- Slugs and image alternative text.

Do not duplicate quantities independently by language.

## Translation readiness

Each locale tracks:

- Incomplete.
- Needs review.
- Reviewed.

Review applies to the current draft content.

Shared-content changes invalidate affected translation reviews.

For the MVP, conservatively invalidate all translation reviews after
shared-content changes unless a narrower rule is explicitly implemented
and tested.

Localized changes invalidate review of the edited locale.

## Publication policy

Publish one coherent revision containing its eligible translations.

A translation is eligible when:

- Required localized fields are complete.
- Review applies to the current draft.
- Its slug is valid.
- The approved launch language policy permits publication.

At least one eligible translation is required.

Incomplete or unreviewed translations are not exposed as current content.

## Previously available translations

If publication would remove a previously available language:

- Warn the administrator explicitly.
- Identify the affected language.
- Require confirmation.
- Retain historical content.
- Show the language as unavailable publicly.

Do not silently fall back to an older revision for that language.

## Approval and concurrency

Approval identifies the exact draft version and eligible translations.

Subsequent content changes invalidate approval.

Publication checks the draft version again.

Reject stale saves and stale publication attempts rather than silently
overwriting or publishing different content.

## Cooking validation

Cooking-test evidence remains separate from publication.

A test identifies the revision or captured draft content actually cooked.

Testing an earlier version does not automatically establish that a later
modified version was tested.

## Alternatives considered

### Edit published records directly

Simplifies storage initially.

Rejected because ordinary editing would immediately change public content
and could expose incomplete work.

### Independent recipe records per language

Makes each language easy to edit separately.

Rejected because quantities, yield, identity, and revision relationships
would be duplicated and could drift.

### Independent publication pointers per language

Allows each translation to advance separately.

Not proposed initially because visitors could see materially different
ingredient sets and methods under the same current recipe identity.

May be reconsidered if editorial requirements justify explicit
cross-language version management.

### Require all translations before every publication

Keeps language availability consistent.

Not required by this architecture because the launch language policy
remains a separate product decision.

### Full event sourcing

Could preserve every content operation.

Not selected because revision snapshots and a small publication history
meet the identified requirements with less implementation complexity.

## Consequences

### Benefits

- Draft work does not alter public content.
- Translations share structured recipe data.
- Published content is reproducible.
- Publication history remains understandable.
- Translation freshness is explicit.
- Concurrent edits cannot silently replace reviewed content.

### Costs and constraints

- Revision snapshots duplicate some content.
- Copying revisions requires deliberate handling of child records.
- Translation review adds editorial work.
- Publishing shared changes may temporarily reduce language availability.
- Media retention must account for historical references.
- Publication requires transactions and concurrency checks.

## Restoration

If restoration is introduced:

1. Copy an earlier revision into a new draft.
2. Review it against current requirements.
3. Publish a new revision.

Do not mutate historical published content or bypass validation.

A restoration interface is not required for the initial release.

## Acceptance condition

Accept this ADR after confirming:

- The shared revision boundary.
- The policy for missing and outdated translations.
- Explicit confirmation of reduced language availability.
- Retention of published revisions.
- One active draft per recipe.

Validate these rules through the first complete publishing workflow.

## Boundaries

This decision does not finalize:

- Database table mappings.
- Draft autosave.
- Detailed change comparison.
- Revision retention duration.
- Permanent deletion policy.
- Launch requirements for bilingual coverage.
- A rollback interface.

## Related documents

- `0003-use-database-as-recipe-source-of-truth.md`
- `../docs/recipe-model.md`
- `../docs/editorial-workflow.md`
- `../docs/mvp-scope.md`
## Authorization and validation

The first-workflow implementation brief explicitly authorizes this policy (2026-12-29). PostgreSQL integration tests validate one active draft, immutable snapshots, one publication pointer, translation-review invalidation, explicit language removal, retained history, and stale-operation rejection. See [the implementation record](../docs/implementation-milestone.md). Revision retention duration and restoration UI remain deferred.
