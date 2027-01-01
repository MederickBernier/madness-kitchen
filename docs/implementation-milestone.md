# First working recipe workflow

Status: Implemented locally. Current rendering uses Blazor SSR with a small local
portion widget, accepted under ADR-0004; see [current validation](ssr-portion-validation.md).
The initial milestone and earlier WebAssembly measurements below are historical.
This is a bounded implementation checkpoint, not approval of the entire public-release roadmap.

Current follow-up (2027-01-01): the maintainer selected sous vide and traditional
options within one recipe, including ingredient differences, and requested design
and documentation first. [The specification](cooking-options.md) and ADR-0006 record
that direction. The subsequent [Core foundation checkpoint](cooking-option-model-validation.md)
implements the model, explicit legacy reader, and validation rules/tests. The
single-method workflow is retained. The [server follow-up](cooking-option-operations-validation.md)
implements both-format operations, safe public/private preview projections, removal
confirmation, and SSR query selection. The option editor/local selector remain pending.

## Authorization and reconciliation

The implementation brief supplied on 2026-12-29 authorized the original three
production projects, PostgreSQL/EF Core, Identity, one deployment, explicit draft
saves and migrations, standard Blazor components with custom CSS, Docker Compose,
publication in either EN or FR-CA, servings adjustment, and ADR-0005. The later
explicit SSR/widget task amends ADR-0001 and accepts revised ADR-0004 after
validation. Production hosting remains deferred.

The repository's ADR directory is `adr/`, not `docs/adr/`. References are corrected accordingly. References to already-existing model/workflow/delivery documents as “planned” have been removed. The original documents describe a broader release; their remaining discovery, media, and operational proposals are not requirements to implement incidentally in this checkpoint.

## Implemented boundaries

- Core: recipe content contracts, publication completeness rules, translation completeness, public projections, decimal scaling and formatting. No ASP.NET Core or persistence dependency.
- Web: static public pages, Identity login/logout, server-authorized operations, PostgreSQL mappings/migrations, administrator editor and saved preview.
- Browser assets in Web: static SSR ingredients enhanced by a small local decimal-safe JavaScript module for quantities and checks, including authorized saved previews. The former Web.Client project has been removed; Core remains the C# calculation/validation reference.

Revision content is a typed structured JSON document stored as PostgreSQL `jsonb`. Decimal quantities, ingredient IDs, groups, steps, translations, and their list ordering are explicit fields, not parsed prose. Recipe pointers, revision identity/number, review/publication language sets, reserved slugs, Identity, and publication events are relational. This is a deliberate initial mapping, not an alternative publication model. The snapshot is bounded to 200,000 serialized characters, 30 groups, 200 ingredient lines, and 100 instructions.

## Editorial and persistence rules

One partial unique index permits one active draft per recipe. Published revisions are immutable, including at the database trigger boundary. A composite foreign key and pointer trigger require publication to reference a frozen revision of the same recipe. Slugs are lowercase ASCII, unique per locale, permanently reserved by the recipe; old URLs resolve to the current translated slug while public availability is checked again.

Operations use a context per call. Saves, review, new-draft creation, publication, and unpublishing briefly lock the recipe row within their transaction and check the loaded UUID version. EF also maps that version as a concurrency token. This prevents stale overwrites and coordinates all changes to one recipe. Publication freezes the saved revision, changes the pointer, reserves slugs, and records approval/publication in one transaction. Unpublishing retains all history.

Shared edits invalidate both translation reviews. Localized edits invalidate the edited language. Internal notes are excluded from the shared-content fingerprint and public projections. Copying published content creates an unreviewed draft. Only complete, reviewed translations become current; removing a previously public language requires explicit confirmation. The checklist and combined approval/publication action identify the saved revision, UUID version, and reviewed languages. Subsequent edits require review again.

Automated validation checks structure and completeness. The administrator must review ingredient/instruction agreement, quantities in prose, safety, allergens, storage where offered, sources, and scaling limitations. No cooking-test record or evidence is invented. Cooking-test evidence entry, media uploads, and restoration UI are deferred.

## Quantity and presentation decisions

- Decimal arithmetic uses original amount × selected servings ÷ base yield; both range endpoints scale. Fixed and text quantities stay fixed. Other yields and disabled scaling remain fixed.
- Numeric ingredient inputs are between 0.000001 and 1,000,000. Base/selected yield inputs are between 0.000001 and 10,000, with any explicit recipe limits additionally enforced. These are software input limits, not cooking-size guarantees. Together they bound decimal overflow/underflow.
- Ingredient display rounds to two decimals, midpoint away from zero. A positive result below display precision is shown as `< 0.01` (localized), never zero. Base and selected yields retain their entered decimal precision, including in the print DOM. No unit conversions or practical cooking adjustments are inferred.
- Household units mean teaspoon 5 ml, tablespoon 15 ml, cup 250 ml. Imported source units would require separate review; none were imported.
- Instructions use ingredient references or proportional wording rather than hardcoded scalable allocations. Times and temperatures are unchanged. Print CSS uses the same live ingredient DOM and selected-yield text.
- Lists preserve their order; checkbox identity is the stable ingredient UUID. Selections persist through yield changes within the page.
- Public UI supports EN and FR-CA. Recipe text is edited separately per language, with shared quantities. Administrative interface labels are English in this checkpoint.
- Typography uses installed system fonts; cards deliberately use text-led cookbook marks without external photographs or assets. All text is HTML-encoded; no Markdown/raw-HTML renderer or upload endpoint is enabled.
- Initial discovery is title/ingredient substring search over the latest 100 published recipes in the requested locale. No pagination or cuisine/method filters are claimed in this milestone.

## Toolchain selection

Pinned SDK: **10.0.405** with roll-forward disabled. Target **net10.0**; Microsoft ASP.NET Core/Identity/EF packages and EF tool **10.0.16**; Npgsql EF provider **10.0.3**. Test SDK **17.14.1**, xUnit **2.9.3**, runner **3.0.2**. Direct versions use central management and resolved graphs have lock files. Local PostgreSQL image: **17.12**; integration checks use the same Compose server. Use PostgreSQL major 17 when selecting hosting later.

Verified against official sources before scaffolding:

- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy): .NET 10 LTS, supported through November 14, 2028.
- [Npgsql 10.0.3 package dependencies](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL/10.0.3): targets .NET 10 and accepts EF Core >=10.0.4 and <11.0.0.
- [EF Core 10.0.16](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore/10.0.16).
- [Blazor render modes](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes?view=aspnetcore-10.0) and [prerendering](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/prerender?view=aspnetcore-10.0).
- [PostgreSQL version policy](https://www.postgresql.org/support/versioning/): major 17 remains supported.

## Verification and remaining limits

Initial milestone checks (2026-12-29; subsequent checks are linked above):

- `dotnet restore MadnessKitchen.slnx --locked-mode -m:1`: passed. `dotnet tool restore`: passed.
- `dotnet build MadnessKitchen.slnx --no-restore -m:1`: passed, zero warnings/errors.
- `dotnet test MadnessKitchen.slnx --no-build -m:1`: **23 passed, zero failed/skipped** (13 Core, 10 PostgreSQL/HTTP tests). Tests include French-only publication, language removal confirmation, both range endpoints, decimal bounds, exact selected-yield display, concurrency, authorization, slug collision rollback, and immutable history.
- `dotnet format whitespace MadnessKitchen.slnx --no-restore --verify-no-changes`: passed. `git diff --check`: passed.
- `dotnet ef migrations has-pending-model-changes --project src/MadnessKitchen.Web --no-build`: no pending model changes. Both migrations applied to development and isolated PostgreSQL test schemas. Reapplying migrations and seeding preserved existing state.
- `docker compose up -d --wait`, the local environment helper, and the idempotent test-database helper succeeded. Administrator provisioning created a generated local review account and a repeat invocation preserved its password. Password input uses Identity APIs and no credential is tracked.
- NuGet advisory query (`dotnet list MadnessKitchen.slnx package --vulnerable --include-transitive`) reported no vulnerable packages with the queried sources.
- Browser: sign in; create structured draft; explicitly save and reload text; authorized preview and servings; review exact saved version; publish; read public recipe; create/save a newer draft; verify public 400 g remains unchanged while preview shows 800 g. EN/FR-CA public formatting, nonnumeric/range quantities, invalid input, checkbox preservation, missing translation labels, fragment navigation, and narrow-screen reading were exercised. The final 390 px recipe view had no horizontal overflow. Entering 4.004 servings displayed that exact yield and 400.4 g.
- Stopping the application while pages remained open showed the editor's connection-loss warning with unsaved text still visible. Public WebAssembly controls continued calculating (6 servings / 600 g) and retained the checked ingredient with the server stopped.

Follow-up [print and mobile validation](print-and-mobile-validation.md) completed native Edge PDF review for EN, FR-CA, A5 pagination, and an authorized saved draft. It fixed sparse print pagination, preserved printed draft warnings, and made servings update while typing before Ctrl+P. Responsive reading was checked from 320 to 1280 px, with focused keyboard and localized decimal entry checks.

The original WebAssembly Release bundle transferred about 2.3 MB on the measured
cold Slow 4G / 4× CPU sample: content painted around 1.35 s and ingredient controls
activated at 19.51 s. Startup messages reserved their space; the trace captured
no layout shifts. This cost kept ADR-0004 provisional at that checkpoint and led
to the optimization and SSR follow-ups. Comprehensive accessibility, physical
mobile devices, other print engines, and a clean-checkout setup rehearsal remain
unverified. This checkpoint does not establish WCAG conformance or production
readiness. Hosting, durable authentication-key configuration, production recovery,
deployment, backup rehearsal, media, richer discovery, and review of real source
recipes remain future bounded work. No external deployment, source publication,
push, or merge was performed.

Next bounded implementation step: the option-aware editor and visible local reader
selector, following the completed server/projection foundation. Physical mobile
devices, another browser engine, accessibility, and printing remain release checks.

The subsequent [startup optimization](print-and-mobile-validation.md#startup-optimization-follow-up)
retains C# browser-local scaling, adds explicit EN/fr-CA decimal formats, removes
browser ICU/timezone data, and requires matching WebAssembly native packs for
Release relinking. A fresh comparison reduced cold transfer by 31.7% and
activation by 22.6% (19.15 to 14.82 seconds), with content painting around 1.3
seconds. All 35 tests passed, including 12 added parsing/round-trip cases;
Core also passed under invariant globalization. Server localization remains
fully supported. That historical 14.82-second result was rejected and superseded
by the accepted SSR/widget implementation; real-device coverage remains open.

## Docker Desktop startup follow-up

The Docker-backed development path is now explicit in `scripts/Start-Development.ps1`.
It loads the ignored local credentials, starts and waits for the Compose database,
then restores/builds and launches the host application. `-NoBuild` reuses a successful
build. The application and test database connections use `127.0.0.1:54329`, and the
local helper supplies the same password to Compose and .NET, overriding a stale
shell value. Startup and test-database helpers resolve paths from the repository
rather than the caller's working directory. Migrations and data setup stay explicit.

Verified both startup modes and the test-database helper from another working
directory. The container was healthy, the recipe index returned HTTP 200, and
PostgreSQL activity inside the container showed the application's connection.
The existing four recipes and two applied migrations were preserved. The rebuilt
solution passed all 23 tests, formatting verification, and the EF model/migration
consistency check. No separately installed PostgreSQL server is required.
