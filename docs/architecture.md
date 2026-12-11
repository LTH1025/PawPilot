# Architecture

PawPilot is a small WPF application targeting `net8.0-windows` / x64. All pet art is drawn with `DrawingContext` primitives; no image sprites or animation frameworks are used.

## Input pipeline

```text
Raw Input (RIDEV_INPUTSINK) ─┐
KeyboardHook / MouseHook ────┼──> InputHub ──> MainWindow.OnFrame ──> PetStage.OnRender
GetAsyncKeyState polling ────┘
XInputGetState polling ──────┘
```

1. `RawInputListener` registers keyboard and mouse with `RIDEV_INPUTSINK` on the pet window, so input is received while another app is focused.
2. `KeyboardHook` and `MouseHook` are fallbacks for environments where raw input registration is unavailable. State writes in `InputHub` are idempotent.
3. `InputHub.PollKeyboardAndMouse()` is a safety net for remote desktop / overlay environments that drop hooks. It also makes synthetic test input visible.
4. `GamepadMonitor` polls `XInputGetState` once per rendered frame and raises activities only on button/stick/trigger transitions.
5. `MainWindow.OnFrame` reads a consistent snapshot, updates the mode/morph state, and invalidates the stage.
6. `PetStage` renders on `CompositionTarget.Rendering`; the frame rate is capped at about 70 FPS.

## Mode switching

The switch rule is intentionally strict:

- Gamepad mode exits only on `ActivityKind.Keyboard`.
- Keyboard mode enters gamepad mode on any gamepad activity with `Strength >= 0.35`.
- `ActivityKind.Mouse` is ignored for mode changes. Mouse input only drives the eye, paw trail and click ripples.
- Controller disconnect does not switch the mode; the stage renders a “未连接” badge until the user presses a key.

This avoids the usual flapping caused by a nudged mouse, desk vibration, or a resting analog stick.

## Rendering

- The window is 440 × 234 design units, scaled by `AppSettings.Scale` (0.86 / 1.0 / 1.18).
- `MainWindow` is transparent, borderless and topmost by default.
- `WM_NCHITTEST` returns `HTTRANSPARENT` outside the pet's interactive regions so desktop icons remain clickable.
- The keyboard is drawn directly every frame. An earlier `RenderTargetBitmap` cache was removed because it cropped at non-default scale/DPI settings.
- Mouse movement is smoothed with an exponential filter; the ghost paw, trail and ripples are vector-drawn.
- The gamepad is a front-facing vector controller: top shoulder buttons, two grips, face plate, ABXY, sticks and D-pad. The pup lies behind/above it; arms are faded out in gamepad mode so the mapping stays readable.

## Settings

`SettingsStore` looks for a writable settings folder in this order:

1. `%APPDATA%\PawPilot`
2. `%LOCALAPPDATA%\PawPilot`
3. `<exe folder>\settings`
4. `%TEMP%\PawPilot`

The first writable location is used. Settings are JSON (`System.Text.Json`).

## Project structure

```text
src/PawPilot/
  App.xaml(.cs)             application startup, single instance, tray, exit
  Models/
    AppSettings.cs          persisted settings
    PetCatalog.cs           the five dogs
    PetProfile.cs           palette + id
    SettingsStore.cs        load/save, startup registry
  Input/
    RawInputListener.cs     RIDEV_INPUTSINK
    KeyboardHook.cs         WH_KEYBOARD_LL fallback
    MouseHook.cs            WH_MOUSE_LL fallback
    InputHub.cs             state, polling, snapshots, activities
    GamepadMonitor.cs       XInput
    KeyboardLayout.cs       key cap geometry
    KeyNames.cs             virtual-key labels
  UI/
    MainWindow.xaml(.cs)    transparent window, hover capsule, mode logic
    PetStage.cs             scene + animation
    DogArt.cs               reusable vector dog parts
    DogAvatar.cs            settings thumbnails
    SettingsWindow.xaml(.cs)
    ToggleSwitch.cs
    TrayIcon.cs
  Assets/                   icon + thumbnails
```
