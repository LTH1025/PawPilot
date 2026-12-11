# Changelog

## 1.4.0 — 2026-12-11

- Redrew the gamepad as a front-facing controller: top shoulders, two grips, face plate and a visible lower shell.
- The pup lies behind/above the controller in gamepad mode; arm-holding animation is removed so the mapping stays readable.
- Fixed a gamepad input throttling bug that could swallow button presses immediately after another activity.
- Removed duplicate wheel events from the low-level mouse hook (Raw Input is the single wheel source).
- Removed unused demo-clock and dead input code.
- Added a clean GitHub repository layout, MIT license, build script and Windows CI.

## 1.3.0 — 2026-12

- Reworked only the gamepad presentation; keyboard mode and switching rules unchanged.

## 1.2.0 — 2026-12

- Restored the full keyboard drawing (removed a bitmap cache that could crop/scale the keyboard).
- Mode switching now follows the strict rule: keyboard key exits gamepad mode; mouse never changes mode.
- Reworked mouse/controller visuals and key bubbles.

## 1.1.0 — 2026-12

- Removed the card/box; transparent borderless 440 × 234 pet window.
- Added hover control capsule, click-through transparent regions, smooth ghost paw and key-position bubbles.
- Added five dogs and settings.

## 1.0.0 — 2026-12

- Initial release: transparent desktop pup, global keyboard/mouse input, XInput gamepad mode.
