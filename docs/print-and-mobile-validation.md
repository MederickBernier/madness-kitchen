# Print and mobile validation

Historical record of the original WebAssembly implementation and its optimization.
The current SSR/widget rendering, PDF recheck, and about 1.6-second mobile startup
measurements are documented in [SSR portion validation](ssr-portion-validation.md).
ADR-0004 is now accepted for that explicitly selected alternative.

Validated locally on 2026-12-29 with Edge 159.0.4402.55 on Windows,
the pinned .NET 10 toolchain, and Docker PostgreSQL. This closes the earlier
unverified print-output and emulated mobile checks. It does not establish
physical-device coverage or production readiness.

## Changes resulting from review

- Servings update on input: typing a valid yield and immediately pressing
  Ctrl+P prints the selected quantities without requiring blur. Raw input is
  preserved while typing, including French decimal commas. Invalid input
  retains the last valid yield and displays an error.
- A dedicated print stylesheet uses 15 mm margins, compact readable typography,
  one column, and breaks between rows, steps, and notes. Controls, checkboxes,
  checked-item strike-through, and navigation are omitted. Printed saved drafts
  retain their revision and explicit unpublished warning.
- Startup and ready messages occupy the same reserved area, preventing the
  former startup paragraph's disappearance from shifting the ingredients.
- A local SVG favicon removes the observed missing-favicon request. No external
  media was added.

## Printed output

Used native Edge printing to **Microsoft Print to PDF**, rendered every page
to PNG with `pdftoppm`, and visually inspected it. Browser headers/footers were
enabled; default margins and portrait orientation were used.

| Case | Paper / pages | Observed result |
| --- | --- | --- |
| English beans, 8 servings, first ingredient checked | Letter / 1 | 800 g, 2–4 tbsp, “to taste”; check marks and strike-through absent |
| French beans, 4,004 portions | Letter / 1 | Exact selected yield, 400,4 g, localized range/unit and nonnumeric quantity |
| Same French recipe | A5 / 2 | Clean break before notes; no clipped text or orphaned headings |
| Authorized saved draft, revision 2 | Letter / 1 | Unpublished warning, revision, saved 800 g quantity, instructions, source URL |

English and French yields were typed in the focused field and printed with
Ctrl+P without leaving it. The saved-draft case also exercised the application's
Print recipe button. Equipment, complete steps, allergen checks, public notes,
source URL, and original timing remained visible. The short English recipe
previously occupied two unnecessarily sparse pages.

Evidence PDFs, rendered pages, sanitized HAR, and trace remain under ignored
`.local/print-mobile-validation/`; they are local review artifacts. Some final
Microsoft PDFs did not yield extractable text to the PDF reader, so visual
inspection was essential. Physical printers, other print engines, and very long
production recipes remain outside this sample.

## Responsive and keyboard checks

Checked recipe reading at 320 × 640, 390 × 844, 768 × 1024, and 1280 × 900
CSS-pixel viewports. Document scroll width equalled client width at each size
(the scrollbar reduces client width). English/French controls wrap with labels
and visible focus intact. Also checked the French index at 390 px and the fixed
750 ml infusion at 320 px.

Sequential typing of `4.004` and `4,004` preserved the yield and showed 400.4 g /
400,4 g. Zero was rejected without changing the prior valid quantity. Ingredient
checks survived invalid input, reset, and valid typing. Tab reached the increase
button; Enter adjusted the French yield and both range endpoints. The infusion
showed its original quantities, 480-minute waiting time, and no servings input.
Translation navigation kept recipe identity and reset visitor selections to
the translated base.

These are emulation and focused keyboard checks. Real iOS/Android, screen
readers, cross-browser zoom/text resizing, and full accessibility conformance
need separate coverage.

## Original mobile startup measurement

Published a trimmed **Release** bundle and served it locally on port 5151 with
`Development` hosting settings and Docker PostgreSQL. This measures published
client assets, not a production deployment. Native Edge DevTools used 390 × 844,
disabled cache, hard reload, **Slow 4G** and **4× CPU slowdown**, confirmed by
trace metadata. The installed profile includes extensions; these are diagnostic
samples rather than lab benchmarks.

| Measurement | Cold sample |
| --- | --- |
| Responses captured | 45, all HTTP 200, none from cache |
| Encoded bytes including response overhead | 2,294,991 bytes (about 2.3 MB) |
| Compression | 44 Brotli responses, 1 gzip response |
| First / largest contentful paint for recipe navigation | About 1.35 s |
| DOM content loaded for recipe navigation | About 1.71 s |
| Ingredient controls first interactive render | 19.51 s |
| Layout-shift events captured | 0 |

The component emits the local User Timing mark
`madness-kitchen:ingredients-ready` after its first interactive render; no
telemetry is sent. Its trace `startTime` is relative to recipe navigation.
Paint and DOM timings above use that same navigation. A short automatic
record-and-reload capture ended before activation, so an extended recording
was needed. Page `load` is not a proxy for interactive readiness.

Base ingredients and instructions were readable with disabled controls and
an explicit starting message; controls then enabled with the ready message.
Earlier offline verification established public calculations continue after
startup with the server stopped. Offline first-load support is not implemented.

The initial unmodified Slow 4G sample without CPU slowdown transferred about
2.3 MB and finished network requests in 15.89 s. The runtime dominates the
download. A 19.5-second cold interaction delay is a material limitation despite
earlier reading. ADR-0004 stays provisional pending an explicit startup budget
and product decision. This validation does not silently accept that cost or
change the authorized C# rendering approach. Revisit that bounded decision
before expanding the public interactive surface.

Temporary network/CPU throttling, cache disabling, device emulation, and viewport
overrides were restored after the checks.

## Reproduce

Run the README setup/build first, then:

```powershell
dotnet publish src/MadnessKitchen.Web -c Release --no-restore -o .local/publish-validation -m:1
. ./scripts/Use-LocalEnvironment.ps1
dotnet .local/publish-validation/MadnessKitchen.Web.dll --urls http://localhost:5151 --contentRoot "$PWD/.local/publish-validation"
```

Open `/en/recipes/lemony-white-beans` and the corresponding French recipe;
repeat the print cases. In DevTools Network, disable cache and choose Slow 4G;
in Performance settings choose 4× CPU slowdown. Record through activation and
inspect/export the readiness mark and responses. Restore temporary settings.
Do not migrate, reseed, or change recipes merely to repeat these checks.

After the fixes, Release publish and solution build succeeded; the build had
zero warnings/errors. All **23 tests passed, zero skipped** (13 Core and 10
PostgreSQL/HTTP), using isolated schemas on Docker PostgreSQL.

References: [Edge network tools](https://learn.microsoft.com/en-us/microsoft-edge/devtools/network/),
[device emulation](https://learn.microsoft.com/en-us/microsoft-edge/devtools-guide-chromium/device-mode),
[ASP.NET Core static assets](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/static-files?view=aspnetcore-10.0).

## Startup optimization follow-up

The subsequent optimization task authorized reducing the public widget's
startup cost within the existing C# / Interactive WebAssembly approach.
Server rendering, browser-local calculation, and Interactive Server
administration are retained. No application dependency version changed.

The installed workload manifest selected 10.0.16, but native packs were only
10.0.11. Consequently, the SDK considered the native toolchain unavailable
and earlier publishes used the larger stock runtime. Installing `wasm-tools`
with the existing manifest supplied the matching 10.0.16 packs. On this Windows
machine the installer also reconciled shared Visual Studio workload packs.
Release now explicitly sets `WasmBuildNative=true` and removes timezone data.
See the README prerequisite command; Release publishing takes longer than an
ordinary managed-only build.

Native relinking alone reduced the runtime by only about 100 KB. The larger
gain comes from invariant globalization in the browser, using shared explicit
English/French Canadian decimal formats. `NumberFormatInfo` providers are
read-only, use dot/comma respectively, and preserve the existing decimal
arithmetic, precision, rounding, signs, and rejection of grouped input.
SSR, authorized preview, and the browser use the same providers. Recipe text
and UI strings continue to use their explicit locale. Server culture transfer
is disabled through `Components:UseCultureFromServer=false`; the invariant
browser runtime does not create named cultures. The server still has full
localization support.

This is limited to the current numeric ingredient widget. Browser date,
currency, text-collation APIs, or additional locales require a deliberate
review of the formatting contract or restoring ICU. A separate experiment
with full managed trimming and size-oriented native linking saved only about
9 KB beyond basic relinking and was not retained.

Compared the unchanged previous publish at port 5151 with the final publish
at 5152, on the same Edge installation and 390 × 844 emulation. Cache was
disabled; all samples used Slow 4G and 4× CPU slowdown, confirmed in each trace.
Builds and workload installation had completed before the timed samples.

| Measurement | Unchanged baseline | Optimized first request | Optimized repeat |
| --- | --- | --- | --- |
| Encoded transfer including overhead | 2,308,188 B | 1,576,353 B | 1,576,084 B |
| First / largest contentful paint | 1.336 s | 2.359 s | 1.326 s |
| First interactive ingredient render | 19.149 s | 16.088 s | 14.820 s |
| HTTP responses | 46 × 200 | 45 × 200 | 45 × 200 |
| Cached responses | 0 | 0 | 0 |
| Layout-shift events | 0 | 0 | 0 |

The optimized first request includes server startup/JIT overhead; the repeat
still downloads every asset from the network, with the server warmed. Compared
with the warmed baseline, that repeat reduced activation by **22.6%** and
transfer by **31.7%**. These are local diagnostic samples, not a percentile or
real-device guarantee. The compressed native runtime decreased from 976,823
to 416,931 bytes (**57.3%**); the final published framework contains no ICU data
files. Runtime/framework initialization remains a substantial cost.

The invariant client was exercised in both languages after activation:
`4.004` / `4,004`, exact selected yield, 400.4 g / 400,4 g, both range endpoints,
nonnumeric quantities, check preservation, reset, rejection of the other
locale's decimal separator, and the 0.000001 lower display boundary. Mobile
width and HTML language remained correct; no browser errors were observed.
The same selected-yield DOM is used by printing.

With the optimized server stopped, the already-loaded English widget still
adjusted to 8 servings / 800 g / 2–4 tbsp and reset to its base quantities while
retaining the checked ingredient. Temporary viewport and profiler settings
were restored, and the separate validation window was closed.

Release publish and solution build passed with zero build warnings/errors.
All **35 tests passed, zero skipped** (25 Core and 10 PostgreSQL/HTTP).
The 25 Core tests also passed with `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`,
including new localized parsing/round-trip and grouping-rejection cases.
Artifacts remain ignored under `.local/mobile-startup/`; the final publish is
`.local/publish-mobile-final/`. Repeat the original procedure with that output
path and inspect the same readiness mark. Reset temporary browser settings.

ADR-0004 remains provisional: cold interaction around 15 seconds is improved,
but still needs a product budget and physical-device review before expanding
the interactive surface. A larger reduction would warrant a separate rendering
decision, rather than claiming this runtime-download cost has disappeared.

References: [runtime relinking](https://learn.microsoft.com/en-us/aspnet/core/blazor/performance/webassembly-runtime-performance?view=aspnetcore-10.0),
[download-size options](https://learn.microsoft.com/en-us/aspnet/core/blazor/performance/app-download-size?view=aspnetcore-10.0),
[server culture transfer](https://learn.microsoft.com/en-us/aspnet/core/blazor/globalization-localization?view=aspnetcore-10.0#client-side-prerendering-in-a-blazor-web-app-preserves-the-servers-culture).
