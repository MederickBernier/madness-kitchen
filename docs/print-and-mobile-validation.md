# Print and mobile validation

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

## Mobile startup measurement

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
