# Madness Kitchen — Development and Delivery v0.1

Implementation checkpoint: local PostgreSQL, migrations, deterministic illustrative fixtures, controlled administrator provisioning, and tests are implemented. See README.md and the [first-workflow implementation record](implementation-milestone.md). Production hosting, keys, recovery, media, and CI are separate release work.

- Status: Local workflow implemented; production delivery draft
- Scope: Local development, configuration, testing, deployment, and recovery
- Related documents:
  - `mvp-scope.md`
  - `architecture.md`
  - `recipe-model.md`
  - `editorial-workflow.md`

## 1. Purpose

Define how developers run, verify, deploy, and recover Madness Kitchen.

The initial setup should:

- Be reproducible from a clean checkout.
- Keep credentials outside source control.
- Use PostgreSQL consistently.
- Support database migrations.
- Provide representative development content.
- Run meaningful automated checks.
- Preserve recipe data and uploaded media.
- Keep deployment manageable for one maintainer.

This document specifies requirements and proposed conventions.

Actual local commands are maintained in README.md; verified results and remaining operational checks are recorded in implementation-milestone.md.

## 2. Decision status

### Confirmed direction

- ASP.NET Core and Blazor.
- Entity Framework Core.
- PostgreSQL.
- Administrator authentication through ASP.NET Core Identity.
- One application deployment initially.

### Authorized first-workflow conventions (CI and release operations remain proposed)

- Pin the .NET SDK through `global.json`.
- Centralize package versions.
- Run local PostgreSQL through Docker Compose.
- Run the application directly through the .NET CLI during development.
- Use explicit database migration commands.
- Provision the first administrator through a controlled bootstrap operation.
- Use GitHub Actions for continuous integration.
- Keep production data outside Git.
- Perform a restore test before public launch.

### Implementation selections and remaining release choices

- Exact SDK and package versions: pinned in global.json, Directory.Packages.props, dotnet-tools.json, and lock files.
- PostgreSQL major version: 17, local image 17.12.
- Hosting provider.
- Production media storage.
- Backup storage provider.
- Recovery objectives.
- Production email delivery, if needed for account recovery.

## 3. Repository conventions

### 3.1 Tracked files

Track:

- Application source.
- Tests.
- Documentation.
- Database migrations.
- Docker Compose configuration.
- Nonsecret configuration defaults.
- Development seed definitions.
- Build and CI configuration.
- Package lock files where supported and enabled.

### 3.2 Untracked files

Exclude:

- Passwords and tokens.
- Local secret files.
- Database data directories.
- Database dumps.
- Uploaded production media.
- Build output.
- Test-result output.
- Machine-specific IDE state.

Provide safe example files when local configuration requires a file that
must remain untracked.

### 3.3 Line endings and formatting

Define shared editor conventions through `.editorconfig`.

Keep formatting changes separate from unrelated functional changes when practical.

### 3.4 Documentation accuracy

Do not document commands as working until they have been executed successfully.

Setup instructions should describe the actual repository rather than
a generic .NET application.

## 4. Toolchain

### 4.1 .NET SDK

Select a supported SDK compatible with the chosen Blazor and EF Core setup.

Record the exact SDK version in `global.json`.

Document the SDK update policy, including permitted roll-forward behaviour.

### 4.2 Package versions

Centralize package versions through `Directory.Packages.props`
if supported by the selected project setup.

Keep compatible versions of:

- ASP.NET Core-related packages.
- EF Core.
- PostgreSQL EF Core provider.
- Test libraries.
- UI component libraries, if selected.

Do not mix incompatible major versions.

### 4.3 PostgreSQL

Use the same PostgreSQL major version in:

- Local development.
- Database-dependent integration tests.
- Production.

Pin a deliberate image version rather than using an unrestricted `latest` tag.

### 4.4 Docker

Docker Compose manages local PostgreSQL.

Implemented local startup: `scripts/Start-Development.ps1` loads the ignored
`.env` credentials, starts the Compose `db` service, waits for its health check,
then restores/builds and starts the host application. `-NoBuild` skips restore
and build after a successful build. Both the app and integration tests connect
to Docker's IPv4 loopback mapping at `127.0.0.1:54329`; no separate PostgreSQL
installation is required. Script paths are resolved against the repository,
including when invoked from another working directory.

The local environment helper supplies the same password to Compose and .NET.
Database migrations, seeding, and administrator provisioning are still explicit.

Containerizing the application itself is optional for local development.

A production container image may be introduced once the hosting target
is selected.

## 5. Local configuration

### 5.1 Configuration categories

| Category | Examples | Storage |
|---|---|---|
| Public defaults | Page sizes, enabled locales | Tracked configuration |
| Local overrides | Local database host and port | Local configuration |
| Secrets | Database password, bootstrap credentials | Secret store or environment |
| Production settings | Public URL, storage configuration | Deployment environment |

### 5.2 Secrets

Use .NET user secrets or an equivalent local secret mechanism for development.

Use the hosting platform's secret mechanism in production.

Do not place production secrets in:

- `appsettings.json`.
- Dockerfiles.
- Source code.
- Browser configuration.
- CI output.
- Documentation examples.

### 5.3 Environment separation

Development, test, and production use separate:

- Databases.
- Credentials.
- Media locations.
- Administrator accounts.
- Authentication key storage.

Development must not default to production resources.

## 6. Local startup workflow

The final README must provide verified instructions for:

1. Installing the required SDK and Docker tooling.
2. Cloning the repository.
3. Configuring local secrets.
4. Starting PostgreSQL.
5. Applying database migrations.
6. Loading optional development data.
7. Provisioning a local administrator.
8. Starting the application.
9. Running tests.
10. Stopping local services.

The application should fail clearly when essential configuration is missing.

A developer should not need undocumented manual database edits.

## 7. Database migrations

### 7.1 Ownership

EF Core migrations are tracked in source control.

Every schema change includes its migration and any necessary data transition.

### 7.2 Local development

Developers apply migrations explicitly.

Destructive local reset commands must be clearly identified.

Reset tooling must verify that the target is a development database.

### 7.3 Production

Production migrations are a controlled deployment step.

Before applying them:

- Confirm the target environment.
- Review destructive operations.
- Confirm backup availability.
- Determine application compatibility during the change.

Do not assume every application instance should apply migrations on startup.

### 7.4 Data migrations

Data transformations must be:

- Explicit.
- Repeatable where possible.
- Reviewed for existing content.
- Tested against representative data.

Avoid migrations that depend on external services being available.

### 7.5 Rollback expectations

Database downgrade scripts are not assumed safe automatically.

For each production schema change, document whether recovery uses:

- Application rollback with a compatible schema.
- A corrective forward migration.
- Database restoration.

## 8. Development data

Provide a small deterministic development dataset.

Include examples covering:

- A simple recipe.
- A multi-component recipe.
- A long-cooking recipe.
- Numeric ingredient ranges.
- Nonnumeric quantities.
- Missing translations.
- A published revision with a newer draft.
- A recipe without an image.
- A fixed non-serving yield.

Seed data must not:

- Contain production credentials.
- Imply untested recipes were personally validated.
- Publish development content in production automatically.

Development seeding should be safe to run repeatedly without creating duplicates.

## 9. Administrator provisioning

### 9.1 Initial account

Provision the first administrator through an explicit, controlled operation.

Possible implementation:

- A server-side command that creates or promotes an identified account.

Implemented mechanism: explicit --provision-admin command through Identity APIs, hidden console password or a secret environment variable, and no default credentials. Reruns do not reset passwords or silently promote existing nonadministrators.

### 9.2 Requirements

Provisioning must:

- Use ASP.NET Core Identity account APIs.
- Avoid direct password-hash manipulation.
- Obtain credentials through a secret input mechanism.
- Avoid logging passwords.
- Be safe to rerun.
- Report whether an account was created, already existed, or required action.

### 9.3 Production access

Public registration is disabled in the MVP.

Define before launch:

- Account recovery procedure.
- Whether email delivery is required.
- How administrator credentials are rotated.
- How access is revoked.

Do not ship a permanent default administrator password.

## 10. Authentication key persistence

Persist the application's authentication-related data-protection keys
appropriately for the hosting environment.

Keys must survive ordinary application replacement when required to
preserve existing sessions and protected tokens.

Restrict access to the key location.

Include key management in deployment and recovery planning.

Do not commit keys to Git.

## 11. Media storage

### 11.1 Development

Store uploaded development media in an ignored application-controlled directory.

The directory must be outside tracked source content.

### 11.2 Production

Select one initial implementation:

- Persistent local storage.
- Object storage.

Do not use an ephemeral application filesystem for durable recipe images.

### 11.3 Upload policy

Define:

- Allowed formats.
- Maximum file size.
- Maximum image dimensions.
- Validation behaviour.
- Filename generation.
- Draft versus public access.
- Retention and deletion rules.

The application must not trust a client-supplied filename or media type alone.

### 11.4 Deployment behaviour

Application deployment must not erase uploaded media.

Image-storage configuration must remain independent of release directories.

## 12. Automated testing

### 12.1 Core tests

Cover meaningful recipe rules:

- Scaling from base quantities.
- Repeated yield changes without cumulative rounding errors.
- Quantity ranges.
- Fixed and nonnumeric quantities.
- Invalid yield values.
- Display rounding boundaries.

### 12.2 Application tests

Cover:

- Draft saving.
- Publication completeness.
- Published revision isolation.
- Translation eligibility.
- Stale-write conflicts.
- Authorization of management operations.
- Unpublishing behaviour.

### 12.3 Database integration tests

Use PostgreSQL when validating:

- Mapping constraints.
- Transactions.
- Concurrency.
- Query behaviour.
- Migration application.
- Search semantics.

Isolate test data and prevent tests from targeting production.

### 12.4 UI tests

Maintain a small set of end-to-end scenarios:

1. Find and read a published recipe.
2. Adjust quantities.
3. Preview and publish a draft.
4. Edit a new draft without changing public content.
5. Verify language availability.
6. Verify the print representation uses selected quantities.

### 12.5 Accessibility checks

Combine automated checks with manual verification of:

- Keyboard navigation.
- Focus order.
- Zoom and text resizing.
- Form labels and validation.
- Dynamic quantity feedback.
- Mobile reading.
- Print output.

Automated checks alone do not establish accessibility conformance.

## 13. Continuous integration

Proposed platform: GitHub Actions.

For pull requests and protected-branch changes, run:

1. Dependency restore.
2. Build.
3. Automated tests.
4. Formatting verification.
5. Relevant database integration checks.

Additional requirements:

- Use nonproduction credentials.
- Bound job execution time.
- Retain useful failure reports.
- Avoid exposing secrets in logs.
- Make required checks explicit in repository settings.

Publishing and deployment jobs should be separate from ordinary
pull-request verification.

## 14. Dependency maintenance

Record and review:

- Direct package dependencies.
- Framework support status.
- Provider compatibility.
- Known dependency advisories.

Apply updates through ordinary reviewed changes.

Re-run checks appropriate to the affected components.

Do not update dependencies blindly during unrelated feature work.

## 15. Logging and diagnostics

Use structured server-side logs.

Record enough information to diagnose:

- Startup failures.
- Database failures.
- Failed saves.
- Publication errors.
- Concurrency conflicts.
- Media upload failures.
- Authentication and authorization failures.

Do not log:

- Passwords.
- Tokens.
- Full secret-bearing connection strings.
- Sensitive account-recovery data.
- Entire administrative request bodies by default.

Keep editorial publication history separate from diagnostic logging.

## 16. Health checks

Provide health information appropriate to the deployment environment.

Distinguish:

- Process availability.
- Readiness to serve requests.
- Required dependency availability.

Do not expose configuration secrets or detailed internal errors through
public health responses.

Avoid expensive database work in frequent health probes.

## 17. Deployment workflow

Before selecting a provider, confirm support for:

- The chosen .NET runtime or container image.
- HTTPS.
- PostgreSQL connectivity.
- Required interactive server connections.
- Persistent authentication key storage.
- Durable media storage.
- Logs.
- Backup and restore access.

### 17.1 Release sequence

The deployment procedure should:

1. Build and verify a release artifact.
2. Confirm configuration.
3. Confirm backup readiness.
4. Apply approved database changes.
5. Deploy the application.
6. Run health and smoke checks.
7. Verify a representative published recipe.
8. Verify administrator login.
9. Record the deployed version.

Adjust sequencing when a migration requires downtime or staged compatibility.

### 17.2 Release identity

Associate a deployment with:

- Git commit.
- Application version or release tag.
- Database migration state.
- Deployment timestamp.

## 18. Backups

Back up:

- PostgreSQL data.
- Uploaded media.
- Required authentication key material.
- Configuration recovery instructions.

Store backups separately from the running application's storage.

Protect backup access and encryption keys appropriately.

### 18.1 Recovery objectives

Set explicit targets before launch:

- Recovery point objective: acceptable data loss.
- Recovery time objective: acceptable restoration time.
- Retention period.
- Backup frequency.

These values remain open decisions.

### 18.2 Consistency

Database backups and media backups must provide a coherent recovery point.

Document how to handle:

- Database references to missing images.
- Images uploaded after the database recovery point.
- Unreferenced files.

Do not assume independently copied files and database dumps are
automatically consistent.

### 18.3 Verification

A backup is not considered operationally verified until a restore has
been performed successfully.

## 19. Restore procedure

Document and test restoration into an isolated environment.

The procedure must cover:

1. Provisioning compatible infrastructure.
2. Restoring PostgreSQL.
3. Restoring media.
4. Restoring required key material.
5. Applying configuration.
6. Starting a compatible application release.
7. Verifying published and draft recipes.
8. Verifying image access.
9. Verifying administrator access.
10. Recording the result.

A restore test must not overwrite production unintentionally.

## 20. Operational smoke checks

After deployment, verify:

- Homepage loads.
- Recipe index loads.
- Search returns a known published recipe.
- A recipe displays correctly.
- Yield adjustment works.
- Language behaviour is correct.
- Images load where present.
- Administrator login works.
- Draft preview remains private.
- Published content remains unchanged by draft edits.

Use dedicated test content or controlled checks for operations that mutate data.

## 21. Required repository files

Proposed initial files:

    global.json
    Directory.Build.props
    Directory.Packages.props
    .editorconfig
    .gitignore
    compose.yaml
    README.md
    .github/workflows/ci.yml
    docs/development-and-delivery.md

Add deployment-specific files only after selecting the hosting approach.

## 22. First development checkpoint

A fresh checkout can:

1. Start local PostgreSQL.
2. Apply migrations.
3. Load sample data.
4. Provision a local administrator.
5. Run the application.
6. Run the initial automated tests.

Then implement the first complete recipe workflow.

Do not require full production automation before validating that workflow.

## 23. First-workflow decisions and remaining release decisions

- [x] .NET SDK 10.0.405 (roll-forward disabled).
- [x] EF Core 10.0.16 and Npgsql provider 10.0.3.
- [x] PostgreSQL 17 (local and integration image 17.12).
- [x] Docker Compose for local PostgreSQL.
- [x] Application startup through the .NET CLI during development.
- [x] Central package-version management and package lock files.
- [x] Explicit migration execution.
- [x] Explicit Identity administrator provisioning command.
- [ ] GitHub Actions checks.
- [ ] Production hosting approach.
- [ ] Production media storage.
- [ ] Authentication key persistence.
- [ ] Account recovery mechanism.
- [ ] Backup frequency and retention.
- [ ] Recovery objectives.

## 24. Release readiness checklist

- [ ] Clean-checkout setup instructions have been tested.
- [ ] Required SDK and package versions are pinned.
- [ ] Secrets are excluded from source control.
- [ ] Production configuration is documented.
- [ ] Migrations have been tested.
- [ ] Administrator provisioning and recovery work.
- [ ] Required automated checks pass.
- [ ] Representative accessibility checks pass.
- [ ] Media persists across deployments.
- [ ] Authentication keys persist appropriately.
- [ ] Logs are available without exposing secrets.
- [ ] Backup jobs are configured.
- [ ] An isolated restore test has succeeded.
- [ ] Deployment smoke checks are documented.
- [ ] Known limitations are recorded.
