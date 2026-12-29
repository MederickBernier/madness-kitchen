# Madness Kitchen

ASP.NET Core/Blazor recipe website with PostgreSQL, structured quantities, EN/FR-CA recipe content, and an administrator draft → preview → review → publish workflow.

The initial application is for local review. The included recipes are illustrative and explicitly not cooking-tested. No source collection was imported. See [implementation decisions and limitations](docs/implementation-milestone.md).

## Run locally (PowerShell)

Install .NET SDK **10.0.405** and Docker Desktop with the Linux engine running. Commands below run from the repository root. Ports **54329** (database) and **5150** (app) are loopback-only.

Install the matching WebAssembly native build tools from this checkout before
building or publishing. The SDK's workload manifest selects the runtime
packs; merely seeing `wasm-tools` in the installed list does not prove the
matching packs are present.

```powershell
dotnet workload install wasm-tools --skip-manifest-update --source https://api.nuget.org/v3/index.json
```

Release explicitly requires native runtime relinking. The validated packs are
**10.0.16**. The browser uses invariant globalization with explicit EN/fr-CA
decimal formats; localized recipe text still comes from the server. Adding
browser dates, currency, collation, or additional locales requires revisiting
that bounded choice. Server localization and administrator formatting retain
their normal culture support.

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

`--no-build` assumes the preceding build succeeded after the last code change. Package restore may need network access. In a restricted agent sandbox, restore, the WebAssembly build task host, Docker, and local socket tests required execution outside the sandbox; this is an environment limitation, not an alternative application setup.

See [print and mobile validation](docs/print-and-mobile-validation.md) for the
verified PDF cases, responsive checks, and commands to measure a published
Release bundle. The [startup optimization follow-up](docs/print-and-mobile-validation.md#startup-optimization-follow-up)
reduced cold transfer from 2.31 MB to 1.58 MB and activation from 19.15 to 14.82
seconds on Slow 4G with 4× CPU slowdown; content still painted around 1.3 seconds.
The remaining cold-start cost stays a product decision under ADR-0004.

## Review the workflow

1. Sign in and create a recipe draft.
2. Enter overview, grouped structured ingredients, and ordered steps. Choose EN or FR-CA text. Save explicitly; incomplete drafts are allowed.
3. Open the saved-draft preview. Change servings and check ingredients. Unsaved editor changes are excluded.
4. Review the saved preview and editorial checklist, then mark at least one complete translation reviewed. Resolve the displayed completeness errors.
5. Approve and publish the displayed saved revision/version. Omitted previously available languages require explicit confirmation.
6. Read the public recipe, adjust servings, and print with the selected quantities.
7. Start a new revision draft and save edits. The public page stays on the previous frozen revision until publication.

The editor flags unsaved input and stale versions. After a conflict, preserve/copy your input and deliberately reload the saved version. Connection loss can interrupt an unsaved session; only a confirmed save is durable. Administration uses a server connection; public ingredient calculation executes in the browser after startup. Base ingredients and instructions are present in the initial HTML with controls disabled until active.

## Database changes and stopping

```powershell
dotnet ef migrations add DescriptiveName --project src/MadnessKitchen.Web --output-dir Data/Migrations
# Review the migration, then explicitly apply it with --migrate as above.
docker compose stop
```

Stop the app with Ctrl+C. `docker compose stop` preserves its data volume. Do not delete the volume to fix a normal setup issue. Production migration, deployment, key persistence, backups, and recovery are separate work; the current repository is not a production deployment recipe.

The release plans remain in [docs](docs/) and accepted/provisional decisions in [adr](adr/). This milestone deliberately omits uploads, full catalog filters, cooking-test evidence entry, public accounts, and deferred planning/community features.
