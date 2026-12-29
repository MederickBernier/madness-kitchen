# Rendering options after the mobile startup measurements

Status: SSR/widget alternative selected and implemented by the maintainer's
2026-12-29 instruction. [ADR-0001](../adr/0001-use-aspnet-core-and-blazor.md) is
explicitly amended and [ADR-0004](../adr/0004-select-blazor-rendering-and-interactivity.md)
is accepted. [Validation](ssr-portion-validation.md) records the resulting behavior
and about 1.6-second cold controls startup. The comparison below preserves the
reasoning at the time of the review.

The preceding WebAssembly client activated at about 14.82 seconds on the measured
Slow 4G / 4× CPU profile, while recipe content paints around 1.3 seconds.
See [the measurements](print-and-mobile-validation.md#startup-optimization-follow-up).
The user has rejected that interaction delay and requested review of other
rendering options, including an ASP.NET API and Blazor frontend.

## Separate rendering from application boundaries

An ASP.NET Core API can serve a Blazor frontend. If that frontend runs with
WebAssembly, it still downloads and starts the .NET runtime. Moving recipe
queries behind HTTP does not remove the current startup dependency, and may
add another request before data is available. Prerendering already makes this
application's recipe readable before browser startup.

Services and HTTP APIs are separate choices. `RecipeOperations` already owns
server use cases, authorization, concurrency checks, and publication
transactions. Server-rendered Blazor can call it directly. A thin API can call
the same use cases when there is an actual remote consumer, without duplicating
business rules or splitting deployments.

## Options

| Approach | Earliest interaction depends on | If connection drops on the initial visit | Fit with existing decisions |
| --- | --- | --- | --- |
| Standalone Blazor WebAssembly + ASP.NET API | Runtime and assemblies, then required API data | Local calculation works after startup | C# retained; API separation alone does not solve the delay |
| Interactive Server widget | Small bootstrap and server circuit establishment | Calculations stop; reading remains | C# retained; changes current disconnected interaction behavior |
| Interactive Auto widget | Usually server interactivity initially; cached browser execution on later visits | A server-selected instance still requires its circuit | C# retained; needs explicit acceptance of initial-visit connectivity trade-off |
| Blazor static SSR + small local JavaScript widget | Recipe HTML and a small module | Calculations/checks keep working once module and recipe load | Requires amending accepted ADR-0001's C# scaling requirement |
| C# server fallback followed by explicit same-visit browser handoff | Server interaction first, then WebAssembly | Local behavior becomes available after successful handoff | Requires a separate state-transfer prototype; Auto does not supply this handoff |

At review time, no timing was claimed for these alternatives. The selected SSR
implementation has since been measured; the other options remain unprototyped.

Interactive Auto chooses a renderer for each component instance. Downloading
WebAssembly in the background does **not** change an existing server instance
to browser execution. Cached runtime resources can benefit later instances or
visits. A connection-loss test must therefore cover both first-visit server
and later browser execution.

The current feature set to preserve includes exact decimal calculations,
both range endpoints, fixed/nonnumeric quantities, input limits and precision,
EN/fr-CA input/display, ingredient checks and reset, selected-yield printing,
static readable content, authorized draft previews, and published/draft
isolation. The already-loaded WebAssembly widget kept calculating
with its server stopped. That behavior cannot be silently discarded.

## Proposed service structure

Keep one ASP.NET Core deployment and a shared origin initially, as accepted in
ADR-0001. Organize responsibilities within it:

```mermaid
flowchart TD
    UI[Blazor public pages and administrator UI] --> Ops[C# application services / RecipeOperations]
    API[ASP.NET Core API routes when a remote caller needs them] --> Ops
    Ops --> Core[Core recipe, scaling and publication rules]
    Ops --> DB[EF Core / PostgreSQL]
```

This permits an API-facing backend and Blazor presentation without requiring
microservices. Separating source projects is compatible with one deployment;
separating frontend/backend processes is a further operational choice, and
would revisit the current deployment decision. A server Blazor frontend making
HTTP calls to another local backend does not by itself improve portion-control
startup.

If browser API consumers are introduced, use public recipe projections only,
keep decimal values lossless at the JSON boundary, and preserve all current
server authorization, exact revision/version checks, transactions, and stale
write errors. Administrator DTOs must remain behind authorization. A same-origin
setup can retain Identity cookies and antiforgery protections. Public reads
must explicitly select published content. Do not move EF access or credentials
into the browser, or add one endpoint for every internal method without a caller.

## Original decision criteria

The review identified a constraint: ADR-0001 specified ingredient scaling in C#.
The maintainer has now explicitly amended that requirement for the selected
browser widget. C# remains the authoritative server calculation/validation
reference and automated parity tests check the bounded JavaScript implementation.

- If C# scaling is the priority and initial-visit connection dependence is
  acceptable, prototype Interactive Auto using the existing widget and Core
  rules. Keep the API/service boundary independent of that experiment.
- If fast local operation and disconnected controls after loading must be
  retained, prototype a small decimal-safe JavaScript enhancement over Blazor
  SSR, after explicitly amending the C# scaling decision. Retain C# as the
  authoritative server calculation/validation reference and compare shared
  vectors; ordinary JavaScript floating-point arithmetic is insufficient.
- If both constraints are mandatory, assess a server-first fallback with an
  explicit same-visit WebAssembly handoff. That adds duplicate runtime/state
  coordination and should be tested before it becomes the production pattern.

The selected prototype targeted portion controls ready within **3 seconds**
on the same mobile profile. The measured 1.609/1.590-second samples meet that local goal.
Measure both readiness and response to an adjustment. Check a cold browser,
cached return, a blocked/failed runtime download, and connection loss. Recheck
quantity precision, both languages, check preservation, immediate printing,
and authorized saved-draft/public isolation. Document any accepted trade-offs
before changing the active renderer or accepting ADR-0004.

References: [Blazor render modes, including Auto's instance lifetime](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes?view=aspnetcore-10.0#automatic-auto-rendering),
[server and WebAssembly hosting trade-offs](https://learn.microsoft.com/en-us/aspnet/core/blazor/hosting-models?view=aspnetcore-10.0).
