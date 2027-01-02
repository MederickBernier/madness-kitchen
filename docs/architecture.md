# Madness Kitchen — Architecture v0.1

Implementation status: the first workflow is implemented. The brief authorizes the decisions recorded below; broader media, discovery, and hosting proposals remain deferred. See the [first-workflow implementation record](implementation-milestone.md).

- Status: First workflow implemented; SSR/widget rendering accepted; broader architecture draft
- Scope: Application boundaries, rendering, persistence, and deployment
- Cooking options: [Core, server operations and editor/reader implemented](cooking-option-ui-validation.md) under ADR-0006
- Related documents:
  - `mvp-scope.md`
  - `design.md`
  - `inventory-and-format.md`
  - `recipe-model.md`
  - `editorial-workflow.md`
  - `development-and-delivery.md`

## 1. Purpose

Define an architecture that supports:

- Public recipe discovery and reading.
- Interactive ingredient scaling.
- Administrator recipe editing.
- Draft previews and controlled publication.
- English and French Canadian content.
- Incremental feature development.

The initial architecture prioritizes a complete working application with
clear responsibilities and a manageable deployment.

## 2. Decision status

### Confirmed direction

- ASP.NET Core and Blazor.
- PostgreSQL.
- Entity Framework Core.
- ASP.NET Core Identity for administrator authentication.
- Database as the authoritative recipe store once administration is active.
- Structured ingredient quantities and recipe yield.
- Draft changes isolated from published content.
- One application deployment initially.

### Authorized for the first workflow

- Server-rendered public recipe content.
- Browser-side execution for public yield adjustment.
- Interactive server-side administration.
- Two production projects with feature-oriented organization.
- Application operations called directly by server components.
- Media storage remains a later proposal; no upload endpoint is enabled.

The implementation brief authorized direct application operations and the original
three-project structure. The maintainer's 2026-12-29 SSR/widget task supersedes the
WebAssembly client project and accepts the revised rendering choice under
[ADR-0004](../adr/0004-select-blazor-rendering-and-interactivity.md). Media storage remains deferred.

### Implementation selections and remaining choices

- Exact .NET SDK and package versions: selected and pinned; see the implementation record.
- Blazor component library: standard components and custom CSS authorized initially.
- Hosting provider.
- Production image-storage provider.
- Initial search implementation details.

## 3. Architecture style

Use a modular monolith deployed as one application.

Organize code around application capabilities:

- Recipes.
- Publishing.
- Discovery.
- Administration.
- Identity.
- Media.

These are organizational boundaries, not separate services.

Do not introduce:

- Microservices.
- A message broker.
- A distributed event bus.
- A separate public API for every internal operation.
- Generic repository abstractions over EF Core.
- A custom plugin framework.

Add infrastructure only when an implemented requirement needs it.

## 4. Implemented solution structure

    MadnessKitchen.slnx
    global.json
    Directory.Build.props
    Directory.Packages.props

    src/
      MadnessKitchen.Core/
      MadnessKitchen.Web/

    tests/
      MadnessKitchen.Core.Tests/
      MadnessKitchen.Web.Tests/

    docs/

The SSR/widget follow-up removes the former WebAssembly client project. Browser
enhancement lives in Web's static assets; there is no separate frontend build or deployment.

### 4.1 MadnessKitchen.Core

Contains framework-independent recipe behaviour and shared contracts:

- Recipe and revision concepts.
- Yield and quantity value types.
- Ingredient-scaling calculations.
- Scaling rules.
- Shared presentation contracts needed by interactive components.

Constraints:

- No EF Core dependency.
- No ASP.NET Core dependency.
- No database access.
- No authentication implementation.
- No storage credentials.
- No requirement to create an interface for every class.

Only genuinely shared or domain-relevant code belongs here.

### 4.2 MadnessKitchen.Web

Contains the server application:

- Public pages and server-rendered layouts.
- Administrator pages.
- Application operations.
- EF Core persistence and migrations.
- Identity integration.
- Publication authorization.
- Image upload handling.
- Search queries.
- Server configuration.

Organize application operations and components by feature where practical.

Keep persistence configuration separate from recipe business rules, even
when they reside in the same project.

### 4.3 Browser assets

`MadnessKitchen.Web/wwwroot/js/portions.mjs` enhances SSR ingredient markup for
yield adjustment, scaled quantities, and ingredient checks. Public pages expose
only the ingredient projection. Saved drafts use the same widget after server
authorization. The module receives lossless decimal strings, contains no secrets,
and makes no data requests. A small standard Blazor initializer handles enhanced
navigation. C# remains the calculation/validation reference, with automated parity
checks for the browser's exact decimal implementation.

### 4.4 Dependencies

Allowed project references:

- `MadnessKitchen.Web` → `MadnessKitchen.Core`
- Test projects → relevant production projects

The Core project does not reference Web. Neither project's .NET assemblies are
delivered to visitors. All browser assets and DOM data must still be treated as public.

## 5. Rendering and interactivity

### 5.1 Public content

Accepted approach (ADR-0004):

- Render public recipe content on the server.
- Return meaningful recipe HTML in the initial response.
- Add interactivity to the recipe controls where needed.

A visitor must be able to read the original recipe before interactive
features finish loading.

Search engines and assistive technology must receive useful semantic content.

### 5.2 Public yield adjustment

Accepted approach (ADR-0004):

Use static SSR ingredients with a small local JavaScript widget for the yield
selector, ingredient quantities, and checkboxes, including authorized saved previews.

Reasons:

- Quantity changes can execute in the browser.
- Repeated adjustments do not require a server round trip.
- Controls do not wait for a browser .NET runtime.
- Exact decimal calculation is checked against C# independently of the UI.

Trade-offs:

- A bounded JavaScript decimal implementation must stay consistent with C#.
- Controls require a successfully loaded module and BigInt-capable browser.
- Server rendering and enhancement must preserve localized content and print state.

During initialization:

- Display the base recipe.
- Do not expose enabled-looking controls that cannot operate.
- Preserve the displayed yield and checkbox state during activation.

The measured Release module is 2,253 bytes Brotli-compressed. Two cold Slow 4G /
4× CPU samples reached usable controls at about 1.6 seconds. See
[SSR validation](ssr-portion-validation.md) for conditions, behavior checks, and limits.

### 5.3 Administration

Accepted approach (ADR-0004):

Use Interactive Server components for the recipe editor.

Reasons:

- Administrative operations already require the server.
- Database and authentication responsibilities remain server-side.
- The initial editor does not need a separate client API.

Trade-offs:

- Editing depends on the connection to the server.
- Connection loss and failed saves require explicit UI handling.

Do not imply that unsaved editor state is durable.

### 5.4 Authentication pages

Use the supported Identity integration for the selected framework version.

Do not assume that every authentication operation should execute inside
an interactive component.

### 5.5 Cooking option selection

Follow [the cooking-options design](cooking-options.md) within the existing Core/Web
modular monolith. Core owns option identity, applicability, completeness, and
publication rules. Server application operations build safe public or authorized
preview projections; persistence retains versioned JSON revision snapshots.

The Core model/rules, compatibility reader, both-format server operations, publication
planning/removal confirmation, safe projections, and SSR query selection are
implemented. New recipes use the option-aware format-2 editor; legacy drafts retain
format-1 editing until explicitly converted. No startup migration rewrites recipe content.

SSR selects the requested/default method using a validated method query parameter.
Only included content from the current published revision enters public HTML,
including inactive panels. The visible selector uses ordinary SSR method links,
enhanced locally to switch already-rendered methods while preserving servings/checks
and matching print state. Current query GET navigation
initializes base yield as a normal page load. No WebAssembly runtime,
public server circuit, new API, or separate deployment is introduced.

The admin editor remains Interactive Server. One revision publishes its included
option set coherently across eligible locales. Legacy reads become one option in
the projection; frozen snapshots are not rewritten. Validate compatibility and
see the [editor/reader validation](cooking-option-ui-validation.md): a two-method
page activated controls in 1.664 s on the documented cold mobile profile. Earlier
single-method startup measurements remain historical.

## 6. Application operations

Server components call explicit application operations.

Examples:

- Create recipe draft.
- Save draft.
- Load draft preview.
- Publish revision.
- Unpublish recipe.
- Get published recipe.
- Search published recipes.

Each operation owns the relevant:

- Input validation.
- Authorization checks.
- Business rules.
- Database transaction.
- Result or error reporting.

Components handle presentation and user interaction.

Avoid embedding publication rules or database queries directly into
large UI components.

A separate HTTP API is introduced only when a caller requires it.

## 7. Recipe persistence

### 7.1 Authoritative store

PostgreSQL stores authoritative recipe content.

Markdown remains useful for:

- Original source material.
- Editorial documentation.
- Human-readable exports.
- Future import preparation.

Do not independently edit database and Markdown versions of the same
canonical recipe without an explicit synchronization workflow.

### 7.2 EF Core

Use EF Core for:

- Entity mapping.
- Database queries.
- Persistence.
- Schema migrations.
- Optimistic concurrency handling.

Keep the provider and EF Core versions compatible.

Do not treat provider replacement as an initial requirement.

### 7.3 Context lifetime

Use short-lived database contexts per operation.

For interactive server components, avoid holding a shared context for the
entire user session or circuit.

Do not execute concurrent operations through the same context instance.

### 7.4 Transactions

Use transactions where an operation must update several related records
atomically.

Publishing must not expose partially updated recipe content.

Detailed revision relationships and constraints belong in
`recipe-model.md` and `editorial-workflow.md`.

## 8. Publication boundary

Public queries must retrieve published content explicitly.

They must not depend on UI filtering to hide drafts.

Requirements:

- Draft edits leave the published revision unchanged.
- Preview requires administrator authorization.
- Publication is an explicit operation.
- Unpublishing removes public access to recipe content.
- Search results do not expose unpublished revisions.

Public recipe projections should contain only information needed by the
public page.

Internal notes and cooking-test evidence are excluded unless deliberately
selected for publication.

## 9. Localization

Separate:

1. Application interface localization.
2. Recipe content translation.

Examples of interface localization:

- Buttons.
- Navigation.
- Validation messages.
- Measurement display labels.

Examples of translated recipe content:

- Title.
- Description.
- Ingredient names and preparation.
- Instructions.
- Supporting notes.

Recipe identity and shared quantities remain associated across translations.

The launch language policy and publication relationship between translations
are defined in the scope and editorial-workflow documents.

Number formatting follows the selected locale.

Recipe URLs identify language explicitly; the exact route and slug rules
remain to be defined.

## 10. Media storage

### 10.1 Storage boundary

Store image files outside recipe database rows.

Store database metadata such as:

- Image identifier.
- Storage key.
- Alternative text.
- Attribution.
- Display order.
- Relevant dimensions.

Resolve storage keys to URLs through the application.

### 10.2 Initial implementation

Proposed starting implementation:

- Local file storage for development.
- An application-controlled storage directory.
- A storage boundary that permits a production implementation later.

Production local storage is acceptable only when the hosting environment
provides persistent storage and an appropriate backup process.

### 10.3 Upload handling

Administrator image uploads require:

- Server-side authorization.
- Explicit size and format limits.
- Validation of actual file content.
- Application-generated storage names.
- Controlled storage locations.
- Defined handling of rejected or failed uploads.

Draft media must not become publicly accessible merely because it was uploaded.

Deletion and orphan cleanup rules will be specified before enabling
destructive media operations.

## 11. Search

Start with database-backed search over published recipe content.

Initial searchable fields:

- Localized recipe title.
- Ingredient names.

Initial filters:

- Cuisine or regional inspiration.
- Dish type.
- Cooking method.

Requirements:

- Parameterized queries.
- Bounded result sizes.
- Stable ordering.
- Appropriate indexes.
- Explicit language behaviour.

Do not introduce an external search service initially.

Accent handling, case matching, and relevance rules remain implementation
decisions to validate against representative EN and FR-CA content.

## 12. Authentication and authorization

Use ASP.NET Core Identity for administrator authentication.

Initial access model:

- Anonymous public visitors.
- Authorized administrators.

No public account registration is included.

Authorization is enforced by server application operations as well as
administrative navigation and page access.

Never rely on hiding buttons or trusting browser-provided state.

Administrator provisioning, account recovery, and production configuration
belong in `development-and-delivery.md`.

## 13. Concurrency and errors

### 13.1 Concurrent edits

Use optimistic concurrency to detect stale updates.

If a draft changed after an administrator loaded it:

- Reject the stale save.
- Explain the conflict.
- Preserve available editing input.
- Offer a deliberate reload or reconciliation path.

Do not silently overwrite newer changes.

### 13.2 Validation

Separate:

- Input-format validation.
- Recipe business-rule validation.
- Publication completeness checks.

Draft saving and publication may have different validation requirements.

### 13.3 Error presentation

Public errors should provide useful recovery actions without exposing internals.

Administrative errors should distinguish:

- Validation failures.
- Authorization failures.
- Conflicts.
- Connection failures.
- Unexpected server failures.

## 14. Deployment

Initial deployment contains:

- One ASP.NET Core application.
- PostgreSQL.
- Image storage.
- Configuration and secrets.
- Logging.

The application may contain both server and browser assets while remaining
one deployed application.

Hosting must support the connection requirements of the selected
interactive server configuration.

Database schema changes must use a controlled migration procedure.

Do not assume that every application instance should automatically apply
migrations during startup.

## 15. Testing boundaries

### Core tests

Cover:

- Yield scaling.
- Quantity ranges.
- Nonnumeric ingredient behaviour.
- Precision and rounding rules.
- Yield validation.

### Application and integration tests

Cover:

- Draft persistence.
- Published revision isolation.
- Publication validation.
- Translation relationships.
- Concurrency conflicts.
- Authorized management operations.
- Public-query exclusion of drafts.

Use PostgreSQL for tests whose correctness depends on PostgreSQL behaviour.

### UI tests

Use a small number of meaningful end-to-end checks:

- Read a recipe.
- Adjust yield.
- Preview and publish a recipe.
- Edit a new draft without changing published content.

Avoid duplicating every unit test through browser automation.

## 16. Architectural constraints

- Public recipe reading must not depend on successful interactive startup.
- Browser code contains no secrets.
- Public operations cannot mutate recipe content.
- Administrators cannot bypass server publication rules through UI state.
- Quantity calculations use original stored values.
- Draft content remains separate from published content.
- Shared recipe rules remain independent of EF Core and UI frameworks.
- Database contexts are scoped to operations.
- Image files and database records both require recovery planning.
- New abstractions require a concrete responsibility.

## 17. First implementation checkpoint

Implement one complete workflow:

1. Create a recipe draft.
2. Enter structured ingredients and instructions.
3. Save and reload the draft.
4. Preview it.
5. Adjust yield in the preview.
6. Publish the recipe.
7. Read the public page.
8. Edit a new draft.
9. Verify that the published page remains unchanged.

Review the project boundaries after this checkpoint.

Refine the architecture based on demonstrated friction before building
additional modules or importing the full collection.

## 18. First-workflow decisions authorized by the implementation brief

- [x] Accept SSR with a small local decimal-safe portion widget (ADR-0004, explicit 2026-12-29 amendment).
- [x] Retain interactive server-side administration and static Identity pages.
- [x] Replace the original three-project structure with Core/Web and static browser assets.
- [x] Pin .NET SDK 10.0.405, Microsoft packages 10.0.16, and compatible Npgsql provider 10.0.3.
- [x] Implement the authorized ADR-0005 policy.
- [x] Servings adjustment; other yield units remain fixed.
- [x] Standard Blazor components and custom CSS.
- [x] PostgreSQL 17.12 through Docker Compose with ignored local secrets and explicit migrations.

Record approved major choices in short ADRs.
