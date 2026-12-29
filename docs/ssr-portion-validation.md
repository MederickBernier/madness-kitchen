# SSR portion widget validation

Date: 2026-12-29. Local implementation and review for the maintainer's explicit
SSR/widget selection, recorded in [ADR-0004](../adr/0004-select-blazor-rendering-and-interactivity.md).
No deployment, database reset, migration, source import, or push is part of this change.

## Implemented behavior

Public pages and administrator-authorized saved previews render their base recipe
with Blazor static SSR. `portions.mjs` enables servings, exact decimal quantities,
ranges, fixed/nonnumeric rules, checks/reset/clear, localized errors, and live-DOM
printing. It uses original decimal strings with BigInt arithmetic matching C#;
neither repeated display rounding nor JavaScript floating-point quantities are used.

ASP.NET Core application operations, PostgreSQL/EF Core, Identity, authorization,
revision/version checks, and Interactive Server administration are retained.
The WebAssembly client project/packages are removed. There is one deployment
and no new API, npm dependency, frontend bundler, or Node production service.
Node.js 22+ runs the parity test only.

## Automated checks

The Release solution build completed with zero warnings/errors, followed by
**36 passed, zero failed/skipped**: 26 Core tests and 10 PostgreSQL/HTTP tests.
The additional parity test compares the actual shipped module against C# using
15,050 parsing, 6,144 scaling/display, and 6,000 addition vectors (**27,194 total**),
plus explicit recipe-limit checks. Cases include 96-bit boundaries, extra decimal
precision, intermediate rounding, awkward fractions, localized input, tiny positive
quantities, and maximum supported yield. Existing tests retain range/fixed/text
rules, publication, translation, concurrency, rollback, authorization, and history
coverage. HTTP assertions check base quantities, initially disabled SSR controls,
the widget asset, no WebAssembly component marker, and no internal notes.

Commands run from the repository root:

```powershell
dotnet restore MadnessKitchen.slnx --force-evaluate -m:1
dotnet build MadnessKitchen.slnx -c Release --no-restore -m:1 -v:minimal
. ./scripts/Use-LocalEnvironment.ps1
dotnet test MadnessKitchen.slnx -c Release --no-build -m:1 -v:minimal
dotnet publish src/MadnessKitchen.Web -c Release --no-build --no-restore -o .local/publish-ssr-widget -m:1 -v:minimal
dotnet restore MadnessKitchen.slnx --locked-mode -m:1
dotnet build MadnessKitchen.slnx --no-restore -m:1 -v:minimal
dotnet format whitespace MadnessKitchen.slnx --no-restore --verify-no-changes
git diff --check
```

The locked restore, Debug build (zero warnings/errors), formatting verification,
and whitespace check also passed. `Start-Development.ps1 -NoBuild` restarted the
updated app successfully at port 5150 with the Compose database healthy; the final
browser check repeated enhanced EN → fr-CA navigation from a changed yield/check,
confirmed coherent base values on the new page, and one increment to five portions.

The Docker PostgreSQL 17.12 development/test service was used. Existing local
fixtures were preserved; integration tests used their isolated schemas.

## Browser, mobile, print, and connection checks

Checked in the in-app browser and native Microsoft Edge:

- EN eight servings: 800 g, both range endpoints 2–4 tbsp, unchanged “to taste.”
- Exact EN 4.004 / fr-CA 4,004 yield and localized 400.4 / 400,4 g; input updates
  before blur. Keyboard activation, decrease/increase/reset, and clear checks.
- Invalid zero and out-of-range input display errors while retaining the last
  valid yield and checks. Minimum yield shows positive quantities below precision
  as `< 0.01`; maximum 10,000 is accepted and an additional increase is rejected.
- Grouped couscous recipe scales both groups while its fixed bay leaf stays 1.
  Fixed-volume infusion has no serving selector, keeps its original quantities,
  and supports checks/clear. Missing French translations remain clearly identified.
- Enhanced recipe/language navigation initializes the new controls. Fragment
  navigation preserves the selected yield and checks. Locale-specific input works
  after navigation; an increment remains one increment.
- Narrow 320 px and 390 px recipe views remain usable. At 320 px the document's
  client and scroll widths were both 305 px (the remainder is the scrollbar).
- With JavaScript disabled in DevTools and the page reloaded, base ingredients,
  instructions, and the noscript explanation remain readable; controls are disabled.
  Re-enabling JavaScript and reloading restores the widget. A cached refresh also
  enables controls correctly. No app warnings/errors were captured by the in-app
  browser during functional checks.
- Existing local review administrator signs in; Interactive Server editor language
  switching works. An unsaved title edit shows “Unsaved changes.” The saved preview
  still uses the saved revision: 800 g at four servings / 1,600 g at eight, while
  the corresponding public recipe remains 400 g at four. No save/publication was
  performed by these checks.
- With the Release server stopped, the loaded public page calculates six servings /
  600 g and retains its check. The loaded saved preview calculates six / 1,200 g.
  The editor reports “Connection interrupted,” keeps the unsaved text visible, and
  explains that only a confirmed save is durable.
- Native Edge Microsoft Print to PDF: French input 4,004 immediately followed by
  Ctrl+P prints the exact selected yield, 400,4 g, range, nonnumeric text, and full
  instructions. Authorized preview at eight prints 1,600 g and the saved revision /
  unpublished-content warning. Both one-page Letter PDFs were rendered with
  `pdftoppm` and visually inspected for clipping, omissions, and spacing.

Local artifacts are ignored under `.local/print-mobile-validation/ssr-*.pdf` and
`.local/mobile-startup/ssr-cold-*.json.gz`. Traces/PDFs may contain browser or local
review metadata and are deliberately not committed. Earlier A5/responsive/keyboard
checks are preserved in the [historical print record](print-and-mobile-validation.md).

## Measured startup improvement

Published Release app on loopback port 5153; native Edge 159.0.4402.55,
390×844 responsive viewport, Slow 4G preset (180,000 bytes/s down, 84,375 up,
562.5 ms configured latency), 4× CPU slowdown, Disable cache checked.
DevTools Record and reload captured a cold resource-cache load. The local server
was already running; this does not measure a cold server/database start.

Readiness is the module's `madness-kitchen:ingredients-ready` performance mark,
emitted after listeners attach and controls enable. Transfer is the trace's sum
of `ResourceFinish.encodedDataLength`, including response overhead, for the same
recipe page and assets. The captured browser profile includes an existing content
blocker, so these are repeatable local diagnostics rather than a clean-device lab.

| Rendering | Controls ready | Transferred | Layout shifts |
| --- | ---: | ---: | ---: |
| Previous optimized WebAssembly sample | 14.820 s | 1,576,084 B | 0 |
| SSR/widget cold sample 1 | 1.609 s | 68,579 B | 0 |
| SSR/widget cold sample 2 | 1.590 s | 68,579 B | 0 |

The new samples are about **89% faster to enable controls** with **95.6% less
transfer** than that preceding sample. LCP was 1.58 / 1.57 seconds, so the controls
are now usable close to first content rather than about thirteen seconds later.
All eight captured responses were HTTP 200 without cache hits. The total includes
the small Blazor web bootstrap for enhanced navigation; there is no .NET runtime
or assembly download. The widget itself is 8,510 bytes source / **2,253 bytes Brotli**.
The captures include two browser requests for that small module, so the quoted
transfer does not exclude duplicate resource work. Functional adjustments were
immediate in the checked page; no production interaction-latency percentile is claimed.

The proposed three-second local review goal is met. Physical Android/iOS devices,
other browser engines/print engines, comprehensive accessibility, clean-checkout
setup, and production hosting latency remain unverified. The widget requires
modern BigInt/module support. Loaded disconnected interaction is preserved;
offline page loading and selections across visits remain outside scope.

Next bounded step: physical-device and second-engine accessibility/print review.
