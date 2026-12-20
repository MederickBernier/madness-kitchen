# ADR-0002 — Use PostgreSQL and Entity Framework Core

- Status: Accepted
- Date: 2026-12-20
- Scope: Relational persistence

## Context

Madness Kitchen requires persistent storage for:

- Recipes and revisions.
- Structured ingredient quantities.
- Ordered instructions.
- Translations.
- Editorial and publication information.
- Administrator accounts.
- Media references.

These records have relationships and consistency requirements.

Publishing a revision requires coordinated changes that must not leave
partially published content.

The maintainer has experience with PostgreSQL.

The application uses ASP.NET Core and C#.

## Decision

Use PostgreSQL as the application's relational database.

Use Entity Framework Core with the Npgsql PostgreSQL provider for:

- Mapping application records.
- Querying and saving data.
- Managing schema migrations.
- Transactions.
- Optimistic concurrency.

Use the same PostgreSQL major version in local development,
database integration tests, and production.

Select compatible SDK, EF Core, provider, and database versions
during implementation preparation.

## Alternatives considered

### SQLite

Suitable for a recipe collection of this size and simpler to operate.

Not selected because PostgreSQL provides a familiar, consistent
environment for development and deployment.

Recipe count alone does not require PostgreSQL.

### SQL Server

A viable relational database with strong .NET integration.

Not selected because there is no identified requirement favouring it
over PostgreSQL, which the maintainer already knows.

### Document database

Could store recipes as documents.

Not selected because relational integrity, structured queries, and
transactional publication fit the current model.

### Direct SQL without EF Core

Offers explicit query control.

Not selected as the default because EF Core provides useful mapping,
migration, and change-tracking capabilities for the application.

Targeted SQL remains possible where a demonstrated need justifies it.

## Consequences

### Benefits

- Relational constraints support content consistency.
- Transactions support atomic publication.
- Structured data supports filtering and quantity calculations.
- Migrations preserve schema changes in source control.
- A consistent database engine reduces environment differences.

### Costs and constraints

- PostgreSQL requires configuration, operation, and backups.
- Queries and indexes require review.
- EF Core does not remove the need to understand SQL.
- Provider-specific behaviour requires PostgreSQL integration tests.
- Schema changes require deliberate deployment procedures.
- Database backups do not include uploaded image files automatically.

## Implementation constraints

- Database access remains server-side.
- Credentials remain outside source control.
- Database contexts are short-lived and scoped to operations.
- A context is not shared across concurrent operations.
- Public queries explicitly select published content.
- Publication updates execute atomically.
- Stale writes are detected rather than silently overwriting newer edits.
- Migrations are reviewed and applied through a controlled procedure.

Do not introduce a generic repository solely to wrap EF Core methods.

## Boundaries

This decision does not finalize:

- Tables and mappings.
- Revision and translation publication rules.
- PostgreSQL hosting.
- Backup frequency or retention.
- Search ranking.
- Production migration execution tooling.

Those details belong in the model, workflow, and delivery documents.

## Reconsideration triggers

Revisit this decision if demonstrated hosting constraints,
operational costs, or application requirements make PostgreSQL unsuitable.

Revisit individual EF Core queries or mappings before considering
replacement of the persistence approach.

## Related documents

- `0001-use-aspnet-core-and-blazor.md`
- `../architecture.md`
- `../recipe-model.md`
- `../development-and-delivery.md`