# GameWheel roadmap

## Milestone 1 — Technical proof of concept

The prototype covers a configurable trigger, six JSON commands, a localized grid, cancellation, foreground verification and a local event viewer. See [manual acceptance checks](Requirements.md#manual-acceptance-checks).

## Milestone 2 — Compatibility and diagnostics

The second alpha adds manual profile selection, a harmless preview, three panel modes and opt-in export of local diagnostic events. The previous build's panel was not visible during a Skyrim Special Edition test. The cause remains unknown.

## Next validation work

Use the [tester guide](tester/README-EN.txt) with Skyrim Special Edition. Compare hotkey receipt, placement and focus across the three modes. If a panel is usable, test a single jump and check for an extra mouse action. Compare the report with what the tester actually saw. A recorded render does not establish visibility.

Investigate the earliest failed step before changing command timing or cursor handling. The original edition's keyboard issue is separate. Automatic game recognition, graphical profile editing, macros and controller emulation remain out of scope.
