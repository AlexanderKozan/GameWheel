# GameWheel roadmap

## Milestone 1 — Technical proof of concept

Configurable activation, a grid of six localized JSON commands, foreground checks, cancellation and a local input window.

## Milestone 2 — Compatibility and diagnostics

Manual profile selection, three panel modes and optional local reports. Active overlay allowed a free pointer in Dragon Age: The Veilguard. The previous play test did not establish command delivery. Compatibility with Skyrim remains open.

## Milestone 3 — Reliable game input

Dragon Age bindings, saved settings, virtual-key and scan-code presets, generated command timing and cancellation during recovery or hold. See [architecture](Architecture.md) and [test instructions](tester/README-EN.txt).

The v0.3 tester reported ten consecutive successful jumps and working Map and Inventory in Dragon Age using Active overlay and preset C, Scan code at 150 ms / 80 ms. Extended also worked. Both virtual-key presets failed in that game. This is evidence for that setup only.

## Milestone 4 — Accessible command wheel

Compare the familiar grid with a clickable wheel using the same six commands, bindings and scan-code timing. Include optional categories, confirmation, personal presentation controls and per-layout selection timing. The English and German guides cover practice and matched rounds in Dragon Age. In-game comparison is pending.

## Later work

Use the tester's comfort, accuracy, pointer visibility, fatigue and selection times to choose a preferred layout. Automatic game detection, a graphical profile editor, sustained commands, macros and controller emulation remain outside this release.
