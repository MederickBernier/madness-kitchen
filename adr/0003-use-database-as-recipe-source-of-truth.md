# ADR-0003 — Use the Database as the Recipe Source of Truth

- Status: Accepted
- Date: 2026-12-20
- Scope: Canonical recipe storage and content ownership

## Context

The existing recipe collection is stored in Markdown and conversation
source material.

Madness Kitchen will provide an administration interface for editing:

- Recipe descriptions.
- Structured ingredient quantities.
- Instructions.
- Translations.
- Drafts and publication state.

Portion scaling requires quantities, units, and yield to be represented
as structured data.

Maintaining independently editable Markdown and database copies would
introduce synchronization conflicts and uncertainty about which version
is current.

## Decision

Once recipes are entered into the application, PostgreSQL is the
authoritative store for their managed content.

Administrators edit canonical recipes through application operations.

Markdown remains useful for:

- Original source preservation.
- Project documentation.
- Human-readable exports.
- Content preparation before entry.
- Future import workflows.

Markdown exports are snapshots, not automatically synchronized working copies.

## Source preservation

Keep original source material unchanged where practical.

Each managed recipe retains references to its sources.

Normalization may correct, clarify, or adapt source material, but those
changes must not erase provenance.

Inclusion in a source collection does not establish publication readiness,
cooking validation, or permission to republish.

## Import behaviour

Bulk import tooling is deferred until the recipe model is validated.

If import is introduced later:

- Validate against an explicit format version.
- Create drafts rather than publish automatically.
- Preserve source references.
- Report missing or invalid information.
- Define identity matching before updating existing recipes.
- Detect stale updates.
- Avoid silent overwriting or duplication.

## Export behaviour

Exports should identify:

- Recipe ID.
- Content revision.
- Language.
- Export format version.
- Whether the exported content is draft or published.

A human-readable Markdown export does not automatically guarantee
lossless round-trip import.

A future lossless structured format must preserve the information
required to reconstruct the supported model.

## Alternatives considered

### Git-managed Markdown as the canonical store

Provides straightforward version history and file-based editing.

Not selected because the chosen administration workflow requires
structured editing, publication control, and related records.

### Bidirectional Markdown and database synchronization

Allows editing through either interface.

Not selected because conflict resolution and synchronization add
complexity without an initial requirement.

### Unstructured recipe documents in database fields

Simplifies initial storage.

Not selected for quantities and other operational data because parsing
free text would make scaling, filtering, and validation unreliable.

Descriptive text may still use Markdown where appropriate.

## Consequences

### Benefits

- One authoritative version of managed recipe content.
- Reliable structured quantity calculations.
- Clear draft and publication workflows.
- Consistent translation relationships.
- No mandatory file synchronization process.

### Costs and constraints

- Recipe edits are not automatically represented as Git commits.
- Database backup and restore become essential.
- Export tools are needed for portable copies.
- Original source files and current managed recipes may differ.
- Content changes require application-level revision history.

## Boundaries

This decision does not:

- Replace Git for source code and documentation.
- Require importing the entire existing collection.
- Define a final import/export schema.
- Permit direct database edits as the normal editorial workflow.
- Treat database migrations as recipe content version history.

## Reconsideration triggers

Revisit this decision if file-based collaboration becomes a primary
authoring requirement.

Any future synchronization capability must define ownership,
identity, version conflicts, and failure recovery before implementation.

## Related documents

- `0002-use-postgresql-and-ef-core.md`
- `../inventory-and-format.md`
- `../recipe-model.md`
- `../editorial-workflow.md`
- `../development-and-delivery.md`