# Madness Kitchen

ASP.NET Core/Blazor recipe website with PostgreSQL, structured quantities, EN/FR-CA recipe content, and an administrator draft → preview → review → publish workflow.

The initial application is for local review. The included recipes are illustrative and explicitly not cooking-tested. No source collection was imported. See [implementation decisions and limitations](docs/implementation-milestone.md).

The [cooking-options design](docs/cooking-options.md) specifies sous vide and
traditional methods within one recipe, including method-specific ingredients,
instructions, timing, equipment, and printing. The [Core model and legacy reader](docs/cooking-option-model-validation.md)
and [option-aware server operations/projections](docs/cooking-option-operations-validation.md)
are implemented and validated. The [option-aware editor and visible local selector](docs/cooking-option-ui-validation.md)
complete the workflow. New recipes use cooking options; existing single-method
drafts keep their original editor until explicitly converted. Public/preview SSR
accepts `?method=<uuid>`, enhanced locally to retain servings and checks while
switching already loaded methods.

## Run locally (PowerShell)

Install .NET SDK **10.0.405** and Docker Desktop with the Linux engine running. Commands below run from the repository root. Ports **54329** (database) and **5150** (app) are loopback-only.

Install **Node.js 22+** to run the decimal parity test. Node is test tooling only;
the application has no npm packages, frontend bundler, or Node production service.
WebAssembly workloads/native packs are no longer required. Public pages and saved
previews use Blazor static SSR with a small local JavaScript portion widget;
administration remains Blazor Interactive Server. See [ADR-0004](adr/0004-select-blazor-rendering-and-interactivity.md).

PostgreSQL runs in the `madness-kitchen-db-1` Docker container, with data retained in the `madness-kitchen_postgres-data` volume. The application runs on the host through the .NET CLI and connects to `127.0.0.1:54329`, which Docker forwards to PostgreSQL's container port `5432`. A separate PostgreSQL installation is unnecessary.

For an already initialized checkout, start development with the command below.
Stop an existing app instance with Ctrl+C in its terminal before starting again.

```powershell
./scripts/Start-Development.ps1
# After a successful build, skip rebuilding on a subsequent start:
./scripts/Start-Development.ps1 -NoBuild
```

The startup script loads local credentials, starts the Compose database, waits for its health check, restores/builds the solution, and launches the app. It resolves repository paths from the script location, so it also works when invoked from another directory. Migrations, sample data, and administrator provisioning remain explicit setup steps below.

```powershell
# Creates an ignored .env with a random database password if missing.
# Sets Development and the development/test connection strings in this shell.
. ./scripts/Use-LocalEnvironment.ps1
docker compose up -d --wait
dotnet tool restore
dotnet restore MadnessKitchen.slnx --locked-mode -m:1
dotnet build MadnessKitchen.slnx --no-restore -m:1

# Explicit commands; ordinary startup never migrates or seeds.
dotnet run --project src/MadnessKitchen.Web --no-build --no-launch-profile -- --migrate
dotnet run --project src/MadnessKitchen.Web --no-build --no-launch-profile -- --seed-development

# Choose your own administrator. The command prompts for a hidden password.
$env:KITCHEN_ADMIN_EMAIL = 'your-local-email@example.invalid'
dotnet run --project src/MadnessKitchen.Web --no-build --no-launch-profile -- --provision-admin

dotnet run --project src/MadnessKitchen.Web --no-build --no-launch-profile --urls http://localhost:5150
```

Open [the recipe index](http://localhost:5150/en/recipes) or [administrator sign in](http://localhost:5150/Account/Login). Public registration is disabled. Passwords require at least 12 characters with upper/lowercase letters, a digit, and a non-alphanumeric character. Noninteractive provisioning accepts `KITCHEN_ADMIN_PASSWORD` from a secret environment variable; clear it afterward. Credentials never belong in command arguments or source control. Rerunning provisioning leaves an existing administrator's password unchanged and refuses to promote another existing account.

Rerunning the seed adds only missing fixture identities and preserves existing edits. Seed is refused outside Development. The fixtures include bilingual beans, an English-only grouped recipe with a newer draft, and a fixed-volume infusion with long waiting time. No default administrator is shipped.

For another shell, supply `ASPNETCORE_ENVIRONMENT=Development` and `ConnectionStrings__Kitchen` securely. The connection string must target the Compose service at `127.0.0.1:54329`, database `madness_kitchen_dev`, user `madness`, with the password in your ignored `.env`. The PowerShell environment helper also sets `POSTGRES_PASSWORD` to that same value so an older shell variable cannot configure a different Compose password. Keep the password out of browser configuration and tracked settings.

## Verify

In a second PowerShell window from the repository root:

```powershell
. ./scripts/Use-LocalEnvironment.ps1
./scripts/Initialize-TestDatabase.ps1
dotnet test MadnessKitchen.slnx --no-build -m:1
dotnet ef migrations has-pending-model-changes --project src/MadnessKitchen.Web --no-build
```

PostgreSQL integration/HTTP tests require `KITCHEN_TEST_CONNECTION`. They explicitly skip when it is absent and reject a non-loopback database or a name not ending in `_test`. Each test uses its own generated schema, applies the real migrations, and removes only that schema afterward. No database is dropped or reset. Unit tests need no database.

`--no-build` assumes the preceding build succeeded after the last code change. Package restore may need network access. In a restricted agent sandbox, restore, Docker, and local socket tests required execution outside the sandbox; this is an environment limitation, not an alternative application setup.

See [SSR portion validation](docs/ssr-portion-validation.md) for the current
functional, PDF, disconnected, and startup checks. Two cold Slow 4G / 4× CPU
samples activated controls at **1.609 and 1.590 seconds**, transferring about
68.6 kB for the page and its assets, compared with the previous WebAssembly
sample's 14.82 seconds and 1.58 MB. These are local diagnostic measurements.
The [earlier print/mobile record](docs/print-and-mobile-validation.md) retains
the original PDF/responsive checks and historical startup comparisons.

## Review the workflow

1. Sign in and create a recipe draft.
2. Enter the common overview and base yield. Add cooking options with localized names, timing, equipment and complete ordered steps. Assign each ingredient to All methods or one method; explicitly include complete methods and choose an included default. Choose EN or FR-CA text. Save explicitly; incomplete drafts are allowed. Legacy drafts keep their original editor until you select Enable cooking options.
3. Open the saved-draft preview. Change servings and check ingredients. Unsaved editor changes are excluded.
4. Review the saved preview and editorial checklist, then mark at least one complete translation reviewed. Resolve the displayed completeness errors.
5. Check the saved publication plan, then approve and publish its revision/version. Removing previously available methods or languages requires explicit confirmation.
6. Read the public recipe, choose a method, adjust servings, and print that method with the selected quantities.
7. Start a new revision draft and save edits. The public page stays on the previous frozen revision until publication.

The editor flags unsaved input and stale versions. After a conflict, preserve/copy your input and deliberately reload the saved version. Connection loss can interrupt an unsaved session; only a confirmed save is durable. Administration uses a server connection. Public and preview ingredient calculation executes locally from original decimal values, preserving EN/fr-CA formatting, ranges, fixed quantities, checks, and selected-yield printing. Base ingredients and instructions are present in the initial HTML with controls disabled until the module is ready. Loaded controls keep working if the server stops; offline page loading and selections across visits are not implemented.

See [cooking-option editor/reader validation](docs/cooking-option-ui-validation.md)
for the completed bilingual option workflow, method-specific printing and local
switching. A two-method cold mobile sample activated controls in **1.664 seconds**.
Method selection/checks remain page-local; ordinary method links also work without
JavaScript. Alternatives must be authored and reviewed, not generated from timing
or equipment fields.

## Database changes and stopping

```powershell
dotnet ef migrations add DescriptiveName --project src/MadnessKitchen.Web --output-dir Data/Migrations
# Review the migration, then explicitly apply it with --migrate as above.
docker compose stop
```

Stop the app with Ctrl+C. `docker compose stop` preserves its data volume. Do not delete the volume to fix a normal setup issue. Production migration, deployment, key persistence, backups, and recovery are separate work; the current repository is not a production deployment recipe.

The release plans remain in [docs](docs/) and accepted/provisional decisions in [adr](adr/). This milestone deliberately omits uploads, full catalog filters, cooking-test evidence entry, public accounts, and deferred planning/community features.
