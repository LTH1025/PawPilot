# 汪控 PawPilot

<img src="docs/icon.png" width="96" align="right" alt="PawPilot icon" />

一只住在 Windows 桌面上的透明小狗。它会跟着你敲键盘、移动鼠标；当你按手柄时，它会从身后把游戏手柄掏出来，趴在手柄上陪着你。

**A lightweight Windows desktop pet that visualizes keyboard, mouse and Xbox controller input.** Everything — the pup, keyboard, mouse, controller and animations — is original WPF vector art. No copied assets, no image sequence, no animation library.

> PawPilot is an **input visualizer**. It does not create a virtual gamepad, remap keys, or inject input into games. For keyboard-to-gamepad output you need a driver layer such as ViGEm.

![Keyboard mode](docs/preview-keyboard.png)

![Gamepad mode](docs/preview-gamepad.png)

## Features

- **Transparent, borderless pet** — no card, title bar or footer. Just the pup, keyboard/controller, key bubbles and mouse feedback.
- **Global input** — Raw Input with `RIDEV_INPUTSINK`, with low-level hooks and `GetAsyncKeyState` polling as fallbacks.
- **Keyboard mode** — full 60% keyboard, real key positions, keycaps light up, bubbles appear above the pressed key.
- **Gamepad mode** — Xbox/XInput controller drawn face-up; the pup lies behind it. ABXY, both sticks, D-pad, bumpers and triggers all react.
- **Mouse feedback** — a smoothed ghost paw, trail, click ripple and wheel chevrons.
- **Five dogs** — 柴柴 / 奶盖 / 二哈 / 芝麻 / 花卷, each with its own palette.
- **Small and light** — about 440 × 234 design size, single-file lite build around 450 KB.
- **Private by design** — input is used locally for animation only. No history, no clipboard, no network, no telemetry.

![Switch animation](docs/preview-switch.gif)

## Download

Use the **[Releases](https://github.com/<YOUR_GITHUB_USERNAME>/PawPilot/releases)** page (recommended). Each release provides:

| File | Description |
| --- | --- |
| `PawPilot-1.4.0-win-x64-lite.exe` | Single-file build. Requires **.NET 8 Desktop Runtime (x64)**. |
| `PawPilot-1.4.0-win-x64-portable.exe` | Self-contained build. No .NET install needed, ~66 MB. |
| `PawPilot-1.4.0.zip` | Full package: lite + portable + launcher + previews + notes. |

For the portable build, extract the whole folder and run `启动完整版.cmd` (it keeps the .NET bundle cache next to the exe). For the lite build, extract and run `PawPilot.exe` — do not run it directly from inside a zip.

Requirements: **Windows 10/11 x64**. Xbox/XInput controller for gamepad mode. A PlayStation controller needs an XInput wrapper such as DS4Windows.

## How mode switching works

This is deliberately simple and predictable:

- **Gamepad → keyboard:** only a **keyboard key** switches back. Mouse movement, clicks and wheel do **not**.
- **Keyboard → gamepad:** any real gamepad button, trigger, or stick input above the deadzone switches to gamepad.
- A tiny analog-drift guard (strength below `0.35`) prevents a resting stick from stealing the mode.
- A controller disconnect does not change the mode; the pup shows “未连接” until you press a key.

If Steam Input / DS4Windows is configured to emulate keyboard keys, those emulated keys count as keyboard input — disable keyboard/mouse emulation in the controller tool if the mode feels jumpy.

## Build from source

Requirements: **.NET 8 SDK**, Windows 10/11 x64.

```powershell
git clone https://github.com/<YOUR_GITHUB_USERNAME>/PawPilot.git
cd PawPilot

dotnet build src/PawPilot/PawPilot.csproj -c Release
dotnet run --project src/PawPilot/PawPilot.csproj -c Release
```

Or use the build script, which creates both release builds under `artifacts/`:

```powershell
pwsh ./scripts/build.ps1
```

Release upload steps (tag, assets, checksums) are in [docs/PUBLISHING.md](docs/PUBLISHING.md).

Manual publish commands:

```powershell
# Lite, framework-dependent single file
dotnet publish src/PawPilot/PawPilot.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -o artifacts/lite

# Portable, self-contained single file
dotnet publish src/PawPilot/PawPilot.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o artifacts/portable
```

## Project layout

```text
src/PawPilot/
  App.xaml(.cs)              startup, single instance, tray, settings window
  Input/
    RawInputListener.cs      RIDEV_INPUTSINK global keyboard/mouse (main path)
    KeyboardHook.cs          low-level keyboard hook (fallback)
    MouseHook.cs             low-level mouse buttons (fallback)
    InputHub.cs              input state, polling, snapshots
    GamepadMonitor.cs        XInput polling
  Models/                    pet profiles, settings, persistence
  UI/
    MainWindow.xaml(.cs)     transparent pet window, hover capsule, mode switch
    PetStage.cs              scene, keyboard, mouse, controller, transitions
    DogArt.cs                vector dog head, ears, paws
    SettingsWindow.xaml(.cs) settings panel
    ToggleSwitch.cs          custom toggle
    TrayIcon.cs              tray icon
  Assets/                    app icon and thumbnails

docs/                        screenshots and architecture notes
scripts/build.ps1            one-command build
.github/workflows/build.yml  Windows CI build + artifact
```

See [docs/architecture.md](docs/architecture.md) for the input pipeline and rendering notes.

## Dev flags

```powershell
PawPilot.exe --demo      # simulate keyboard/mouse/gamepad input
PawPilot.exe --preview   # loop the keyboard <-> gamepad transition
```

## Privacy

- Input is read locally and only used to draw the current animation.
- No key history, no clipboard or IME text, no network requests, no telemetry.
- Settings are stored in `%APPDATA%\PawPilot\settings.json`, with a local fallback next to the exe.
- The app does not run a service and does not require an account.

## Credits

Inspired by these excellent desktop-pet projects:

- [Clack-Clack](https://github.com/Chingyim/Clack-Clack) — a cat that types along with you.
- [BongoCat](https://github.com/ayangweb/BongoCat) — the classic keyboard/mouse desktop pet.

PawPilot's dog, controller, UI and animations are original vector drawings created for this project. No art or code from the projects above is included. Not affiliated with Microsoft, Xbox, Clack-Clack or BongoCat.

## License

[MIT](LICENSE) © 2026 PawPilot contributors

If you publish a fork, please keep the attribution and link back to this repository.
