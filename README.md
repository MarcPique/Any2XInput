# Any2XInput

Use controllers from different brands as virtual Xbox 360 controllers on Windows. Includes per-controller profiles, button and axis remapping, combined inputs, RGB LED controls where supported, a responsive input tester, and a system tray mode.

[Download Windows x64](https://github.com/MarcPique/Any2XInput/releases/latest) · [Español](README.es.md)

![Any2XInput](docs/controllers.png)

## Run

1. Download and extract the release ZIP. Keep the entire folder together.
2. Run `app/Any2XInput.exe` on Windows 10/11 x64.
3. Connect a controller by USB or pair it over Bluetooth. Select it under Controllers, choose a profile and apply it.

The portable release includes .NET. Install [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) if missing. Virtual Xbox output requires [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases); drivers are installed separately. ViGEmBus is an archived dependency. [HidHide](https://github.com/nefarius/HidHide/releases) is optional for hiding physical controllers from games and avoiding double input. Allow Any2XInput in HidHide before hiding the physical controller.

## Languages

Choose **Settings → Language**: Español, English, Français, Deutsch, Italiano, Português, Русский, 简体中文, 日本語 or 한국어. Changes apply immediately and persist between launches, including the tray menu. Custom controller names, user profile names, mapping expressions and sensor values are preserved. Technical logs and operating-system errors retain their original text.

## Features

- Commercial controller names, optional nicknames, editable profiles and input capture.
- Dead zones, response scaling, axis inversion, Nintendo labels, vibration and accelerometer-to-stick mapping.
- Per-controller LED color and brightness when exposed by the current device and connection.
- No application limit on input controllers or groups. **XInput still exposes a maximum of four output slots per game.** Assign the same positive group number to combine inputs; group 0 is independent.
- Input tester with physical normalized input and profile output views. Animation uses a latest-value acknowledged channel synchronized with the display, without queuing stale frames.
- Closing with live controllers hides the window and keeps translation active. Click the tray icon to restore it; choose Exit to stop. Staying in the tray without controllers is optional.
- Local settings under `%LOCALAPPDATA%/Any2XInput`. Existing GameSirXInput settings are imported if needed.

## Controller support

| Family | Implementation and requirements |
| --- | --- |
| DualShock 3 / Sixaxis, DualShock 4, DualSense / Edge | SDL3 HIDAPI; suitable Windows driver and connection required. DS3 may need DsHidMini. |
| PlayStation Move ZCM1/ZCM2 | HID implementation from [MoveWindows](https://github.com/MarcPique/MoveWindows): buttons, trigger, sensors, battery and LED/vibration. Pair there first, close its controls, then press PS here. |
| PS1/PS2 and classic controllers | Compatible USB adapter exposing joystick input to Windows. |
| Switch Pro, Switch 2 Pro, Joy-Con 1/2 | SDL3 paths enabled; Joy-Con can be individual or combined. Support depends on revision and transport. |
| Wii, Wii U, GameCube | Compatible adapter/driver and SDL3 input path required. |
| GameSir, Backbone, 8BitDo and generic HID | Windows must expose controller input. Automatic SDL mapping or manual capture. Nova Lite Home+A has a dedicated axis correction and WinMM fallback. |
| Logitech, Razer, HORI, Nacon, PDP, PowerA, Flydigi, Mayflash | SDL3 input and commercial-name catalog; mode and driver dependent. |
| Stadia, Luna, NVIDIA SHIELD, Steam/Deck | SDL3 HIDAPI routes enabled; Windows driver and transport dependent. |
| Arcade, wheels/pedals, joysticks, HOTAS and USB retro | Editable base profiles. HID instruments can map buttons/axes; no instrument-specific emulation or full force feedback. |
| Native XInput | Used directly by default; optional profile translation in Settings. Virtual Xbox 360 sources are excluded to prevent feedback loops. |

Each hardware model, revision and connection needs physical verification. Enabled SDL routes are not a guarantee that every controller has been tested. Virtual Xbox 360 output does not carry audio, touchpad or adaptive triggers. Tilt uses the accelerometer, not optical tracking. RGB and vibration depend on what the device exposes.

## Build and test

Install .NET 8 SDK or later, then run:

```powershell
.\build.ps1
```

Or build directly:

```powershell
dotnet publish .\source\Any2XInput.csproj -c Release -r win-x64 --self-contained true -o .\app
```

The required SDL3 binary, ViGEm.NET client and selected Three.js modules are included with their licenses. NuGet restores the pinned WebView2 SDK.

```powershell
.\app\Any2XInput.exe --self-test C:\temp\self-tests.json
.\app\Any2XInput.exe --integration-test C:\temp\integration-tests.json
.\app\Any2XInput.exe --ui-test C:\temp\ui-validation
```

Close other emulators before integration tests to free XInput slots. Integration requires ViGEmBus and translates synthetic inputs only. UI tests require WebView2 and inspect connected devices in diagnostic mode without virtual outputs. Their animation/tray checks need a live controller. See [TEST_REPORT.md](TEST_REPORT.md) for results and limits.

## Credits and license

New code: MIT, Marc Piqué. [MoveWindows](https://github.com/MarcPique/MoveWindows) Core/HID at `e61069d82c4b7d821ddee422b4ff1673a494eae5` is vendored under MIT with small nullable/logger-path adjustments. SDL3 3.4.22 uses the zlib license; Three.js and ViGEm.NET use MIT. Notices are in `licenses/`. WebView2 SDK is distributed under its Microsoft license. The Windows release includes the .NET runtime and its notices.

The decorative controller was created from an original AI-generated reference using local TRELLIS Studio. The illustration is not a model of the selected device. Asset provenance is in `design/PROVENANCE.json`. No game assets or GTA logos are included. Unofficial project, unaffiliated with controller manufacturers.
