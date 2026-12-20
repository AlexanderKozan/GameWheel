# GameWheel architecture

- **GameWheel.App** retains the Visual Studio WPF application, original GameWheelApp directory, namespace and startup window. The launcher handles configuration and native window messages. PanelViewModel binds localized tiles and cancel to ICommand. Window code handles WPF lifecycle, positioning requests and event display. The test window keeps up to 200 events in memory and observes only its own routed events.
- **GameWheel.Core** is platform-independent .NET 10. System.Text.Json validates required fields and rejects unknown properties. Key translation uses a small allowlist of virtual-key values.
- **GameWheel.Windows** isolates user32 calls and native layout. The UI thread owns the hotkey and input lifecycle.
- **GameWheel.Tests** targets Core with xUnit and loads the same demo file as the app. It does not generate desktop input.

## Configuration

At startup the app copies missing settings.json and demo.json files from beside GameWheel.exe to %LocalAppData%\GameWheel. Edit the personal copies while the app is closed. Debug and packaged builds share these files. Existing files, including invalid ones, survive updates. To reset one file, rename its personal copy and restart. Back up any custom files from an older prototype before upgrading and copy them into the personal folder. The JSON files under GameWheelApp are distribution defaults.

| File | Fields |
| --- | --- |
| settings.json | hotkey is F1 through F11, default F9. language is en or de. |
| demo.json | commands is an ordered array of exactly six objects. Each needs nonblank icon, en and de text plus a key of A–Z, 0–9 or Space. |

Use short labels and a single supported symbol per icon. Names and values are case-sensitive. Activation keys are separate from command keys to prevent recursive activation. Registration conflicts disable the hotkey and appear in the launcher.

## Session controls

The launcher loads Demonstration and Skyrim from demo.json and skyrim.json beside the executable. Personal reads the existing per-user demo.json, including older test-kit edits. A differing personal profile starts selected. The launcher never overwrites that profile. Selection, language, hotkey and panel mode changes apply to the running session. Choosing Skyrim replaces F9 with F8 to avoid Quickload. Check custom bindings before use. The hotkey is reserved globally and registration failure disables activation.

## Diagnostic report

Recording starts only on request. The UI thread appends timestamped structured events to a bounded in-memory queue (1,000 entries). Stop pauses capture. Restart appends until exit. Save writes a snapshot to a chosen text file. No process names, paths, window titles, keyboard events from the test window or typed text enter the log. The configured activation key, dimensions, mode, profile category and app version are included.

- HotkeyRegistered describes the configured state at recording start or a configuration change. Without HotkeyReceived after a reported attempt, check the mapping and hotkey delivery.
- ExternalWindow indicates a captured target outside the launcher and input test. No game is identified automatically.
- Rendered and Positioned describe WPF and window manager results. Check visibility with the tester. Bounds describes the target or monitor at each placement.
- FocusLost or RestoreFailed prevents sending input. TapSubmitted means Windows accepted the pair. Only the tester can verify the game's response.

## Focus and input

RegisterHotKey disables auto-repeat. On WM_HOTKEY the launcher captures the foreground HWND, process ID and thread ID. Standard and Screen use ShowActivated=false, nonfocusable buttons and MA_NOACTIVATE so the target keeps focus. Standard and Active center on the window. Screen uses the nearest monitor rectangle. Active takes focus after positioning and has its own taskbar entry. It attempts to restore the captured window only while the panel owns focus and the original identity still matches. A 75 ms timer cancels on observed foreground loss.

A preview never submits input. A real selection requires the expected foreground owner and verified target. After closing the panel the app verifies target identity again immediately before SendInput. A held modifier or already pressed command key blocks the tap. The launcher reports failures. A single batch submits down and up. A partial insertion triggers an immediate release attempt, retried on cancellation, next send and shutdown. Cleanup releases only a pending generated key.

## Limitations

- Foreground verification and SendInput cannot be atomic. A very brief focus change can escape polling. Windows may block injection across privilege levels, including cleanup. An accepted input batch does not guarantee the game processed it.
- The focused game can keep responding to physical input. Cursor capture, raw input, exclusive fullscreen and games that ignore short virtual-key taps can prevent use. No cursor unlock or game pause is attempted.
- The fixed 646 × 460 WPF panel can extend beyond small or partly off-screen windows. It does not follow a moving window. Mixed-DPI layouts and long custom labels need testing.
- The application has no automatic game recognition. Use the trigger only when the intended target is active. Diagnostic event names and system error details may remain in English.
