# Any2XInput 2.1.0 validation

Validated on Windows x64 on 2026-12-05. Release compilation completed with zero warnings and errors.

| Check | Result | Evidence |
| --- | --- | --- |
| Logic and language catalog regression | 43/43 | `validation/self-tests.json` |
| SDL3 → mapping → ViGEmBus → real XInput API | 19/19 | `validation/integration-tests.json` |
| WebView2 layouts, languages, input animation and tray | 131/131 | `validation/ui-results.json` |

All 193 checks passed. Tests include ten complete language catalogs; language validation and settings serialization; immediate UI/tray switching without changing editor or preference drafts; canonical motion option values; five pages in all ten languages at 900 and 1320 CSS pixels; Spanish additionally at 1000 pixels; original TRELLIS model loading; removal of decorative branding; and native close-to-tray behavior with active devices.

The tester uses a single pending latest-value input message, separate from slower metadata updates. The animation measurement in the JSON report is message age at rendering, not total hardware-to-game latency. Independent stick indicators were checked in the browser. Nova Lite six-axis correction and four-axis fallback were also checked through the real XInput API.

Earlier physical Nova Lite capture confirmed duplicated SDL axes in Home+A mode: X,Y,Y,Z,R,R. The mapping uses a0/a1 for the left stick and a3/a4 for the right. The four-axis WinMM path retains its original mapping. The capture itself is private local diagnostic data and is not distributed.

Integration tests use synthetic input devices and include disconnection, pause, grouped input, six simultaneous sources and exclusion of virtual outputs. UI tests observed live DualSense Edge, DualSense and GameSir Nova Lite devices. This does not verify every supported controller model, transport, LED or rumble feature. XInput output slots remain limited to four per game.

The decorative model loads 1,507,888 triangles. It is a render illustration with imperfect generated topology, not a printable asset. Screenshots are generated in diagnostic mode and may show zero virtual outputs. No personal settings, raw input captures or Bluetooth identifiers are published.
