# GameWheel architecture

- **GameWheel.App** hosts the WPF launcher, localized view models, panel, event viewer and diagnostics controls. InputController drives a single pending selection on the dispatcher thread. The input test displays at most 200 events routed to its own window.
- **GameWheel.Core** validates JSON, translates supported keys, defines preferences and preset timing, sequences input against an abstract target and formats diagnostic events.
- **GameWheel.Windows** manages foreground identity, hotkey registration, panel placement, keyboard layout and SendInput. No code is loaded into the game.
- **GameWheel.Tests** uses xUnit, a simulated clock and an in-memory input target. Automated tests never send desktop input.

## Profiles and preferences

The bundled demo.json, skyrim.json and dragon-age.json beside the executable provide each built-in profile. The Personal option reads %LocalAppData%\GameWheel\demo.json. Personal files are seeded only when missing. Use six ordered entries with short icon, en and de strings. Valid keys are A–Z, 0–9, Space and Esc. The Dragon Age keys are F, Space, E, M, I and Esc. Commands are single presses. A sustained ability-wheel action is outside this release.

Earlier installations keep settings.json and demo.json. Without preferences.json the launcher reads the legacy language (en/de) and hotkey (F1–F11, initially F9), and selects Personal when its commands differ from the demo. The first successful change creates %LocalAppData%\GameWheel\preferences.json by replacing a temporary file. This stores the last working profile, panel mode, preset, hotkey and language. It takes precedence over legacy settings on restart. To reset, close the app and rename preferences.json. The launcher warns if it cannot restore or save preferences.

The optional JSON `defaults` object specifies `mode`, `preset` and `hotkey` when switching profiles. Dragon Age selects Active and ScanCode and replaces F9 with F8. Other mapped keys are retained. Reloading a saved selection preserves mode, hotkey and preset changes, including a previously saved Compatible preset. Skyrim reserves F9 for Quickload and substitutes F8. Check game bindings before testing. No profile automatically identifies a game.

## Command layouts and navigation

The WPF launcher stores layout, placement, panel size, symbol and label sizes, wheel reach, opacity, contrast, grouping and confirmation in a separate %LocalAppData%\GameWheel\layout.json. Defaults are Grid, automatic placement, normal sizes and reach, opaque background and optional features off. Reset options restores these choices except the selected layout. Read errors fall back to the grid. Changes apply to every profile. High contrast forces solid panel colors. Wheel reach varies the inner radius so the user can adjust the travel needed from the center without changing Windows pointer settings.

Grid uses six buttons in two rows. Wheel uses six clipped annular buttons in clockwise order, starting at the top. The center cancels. Hover changes color. Selection requires a click. The panel scales uniformly to fit the target monitor work area. Automatic placement follows the panel mode. Screen center and At pointer override placement independently of focus behavior. Capture the pointer once and clamp the panel to that monitor without moving the pointer.

Both views use the same CommandMenu. A profile without categories requires exactly six actions. A grouped profile supports 6–30 commands and 2–6 categories. Each category has icon, en, de and slots. Its one to five one-based indices refer to the commands array. Use every index exactly once across categories. Direct access always shows the first six commands. Group commands opens categories if provided. Back returns one level. Cancel and the hotkey dismiss the whole panel. The optional confirm flag on a tile marks it for confirmation when Marked commands is selected. Dragon Age marks Pause. All commands can also be confirmed. No intermediate step submits input. See [dragon-age.json](../GameWheelApp/dragon-age.json) for a complete example.

## Focus and keyboard sequence

RegisterHotKey disables repeat. On WM_HOTKEY the app captures the foreground HWND, process ID and thread ID. Standard and Screen keep the target focused. With automatic placement, Standard and Active use the target rectangle and Screen uses the nearest monitor. Active temporarily focuses the panel, then requests focus for the original target only while the panel owns focus and the identity still matches. A 75 ms panel timer cancels on observed focus loss.

A preview never sends input. After a selection, focus verification and panel closure, the app can run exactly one command. A monotonic clock measures minimum delays, with the hold interval beginning at actual down submission. A dispatcher timer checks for completion at roughly 10 ms intervals. Normal scheduling can lengthen either delay.

| Preset | Method | Recovery | Hold |
| --- | --- | ---: | ---: |
| Original | Virtual key | 0 ms | Single down/up batch |
| Compatible | Virtual key | 150 ms | 80 ms |
| Scan code | Scan code | 150 ms | 80 ms |
| Extended | Scan code | 300 ms | 150 ms |

KeyboardTarget uses the target thread's keyboard layout and MapVirtualKeyExW for scan-code presets. Translation failure blocks the press. It retains the same scan code for key-up. A temporary out-of-process foreground event listener flags target changes during delivery. If registration fails, the timer still checks foreground identity. An already pressed command key or held modifier blocks input. The Windows boundary rechecks identity before every down or batch.

A second trigger, configuration change, focus loss or normal shutdown cancels pending input. Once a down event has been accepted, cancellation sends only its matching up, even if focus moved. An incomplete batch triggers immediate cleanup. Failed releases block new commands while retries occur. Shutdown makes bounded synchronous attempts. Windows may reject events across privilege boundaries, including cleanup. Forced process termination cannot guarantee release.

## Reading a report

Diagnostics are opt-in. The last 1,000 structured events remain in memory until exit. Stop pauses capture, restart appends and Save writes a local snapshot. Reports omit window titles, process names, arbitrary profile labels and typed text. Input-test contents are separate. Review reports before sharing.

- Configuration records profile category, mode, configured hotkey, preset, method and requested timing. HotkeyRegistered describes the current state. HotkeyReceived indicates delivery.
- TestWindow and ExternalWindow distinguish target categories. Rendered and Positioned describe local operations. Only the tester can confirm visibility.
- Layout logs the personal display options. Choice measures elapsed time from a ready panel through final selection or cancellation, including navigation. The launcher and report show a median and count per layout for external selections in the retained events. Preview, input test, focus loss before selection and cancellations are excluded. The summary includes any external window and combines different settings in one session. It measures choosing a command before focus restoration or key delivery. It cannot establish game response or accuracy.
- CommandSelected records an allowlisted action or Custom and the configured output key. KeyDown and KeyUp record accepted events, numeric virtual key, scan code (zero for virtual input) and elapsed milliseconds since sequence creation. A batch shares one submission.
- FocusLost, RestoreFailed, CommandCancelled and HeldKeyBlocked help explain missing commands. TapSubmitted means Windows accepted the events. It cannot establish an in-game result. ReleaseFailed warrants ending the test and reviewing the report.

## Limitations

Foreground checks and SendInput cannot be atomic. A very brief window switch can escape observation. A game can ignore simulated events, retain cursor capture, keep responding to controls or continue running while unfocused. GameWheel never pauses a game automatically. Test windowed or borderless games only. Neither layout tracks a moving window. Long labels scale down. Small screens and mixed DPI layouts require testing.
