# GameWheel roadmap

## Milestone 1 — Technical proof of concept

Configurable activation, a grid of six localized JSON commands, foreground checks, cancellation and a local input window.

## Milestone 2 — Compatibility and diagnostics

Manual profile selection, three panel modes and optional local reports. Active overlay allowed a free pointer in Dragon Age: The Veilguard. The previous play test did not establish command delivery. Compatibility with Skyrim remains open.

## Milestone 3 — Reliable game input

Dragon Age bindings, saved settings, virtual-key and scan-code presets, generated command timing and cancellation during recovery or hold. See [architecture](Architecture.md) and [test instructions](tester/README-EN.txt).

The in-game milestone is pending validation. Compare each preset with a verified physical action in a quiet location. Use the best working preset for ten consecutive single jumps. Record extra clicks, missed actions and control loss. Do not infer in-game success from Windows submission alone.

## Later work

Review the earliest failing stage and the tester's preferred response speed before changing defaults. Automatic game detection, a graphical profile editor, sustained commands, macros and controller emulation remain outside this release.
