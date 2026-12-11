# PawPilot 1.4.0

A lightweight transparent Windows desktop pup that reacts to keyboard, mouse and Xbox controller input.

## Assets

| Asset | Notes |
| --- | --- |
| `PawPilot-1.4.0-win-x64-lite.exe` | Framework-dependent single file (~447 KB). Requires .NET 8 Desktop Runtime (x64). |
| `PawPilot-1.4.0-win-x64-portable.exe` | Self-contained single file (~66 MB). No .NET install required. |
| `PawPilot-1.4.0.zip` | Full package: lite + portable + launcher + previews + notes. |

## Highlights

- Front-facing gamepad: top shoulders, two grips, face plate, ABXY, both sticks and D-pad.
- The pup lies behind/above the controller in gamepad mode; the arm-holding animation is gone.
- Full keyboard restored with keycaps and key-position bubbles.
- Mouse feedback: smoothed ghost paw, trail, click ripples and wheel chevrons.
- Strict mode switching: only a keyboard key leaves gamepad mode; mouse never changes the mode; any real gamepad input enters gamepad mode.
- Five dogs: 柴柴 / 奶盖 / 二哈 / 芝麻 / 花卷.
- Transparent borderless 440 × 234 window, hover control capsule, click-through transparent regions.
- No telemetry, clipboard access or network requests.

## Fixes in this build

- Gamepad button activity is no longer swallowed by a 120 ms global throttle.
- The low-level mouse hook no longer raises a second wheel event alongside Raw Input.
- Removed unused demo-clock and dead input code.
- Clean GitHub repository: MIT license, build script, Windows CI.

## Requirements

- Windows 10/11 x64
- Xbox/XInput controller for gamepad mode (PlayStation controllers need an XInput wrapper such as DS4Windows)
- .NET 8 Desktop Runtime for the lite build; the portable build is self-contained

## Notes

PawPilot is an input visualizer. It does not create a virtual gamepad, remap keys or inject input into games.
