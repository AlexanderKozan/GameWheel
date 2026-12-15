# Milestone 1 architecture

- **GameWheel.App** retains the Visual Studio WPF application, original GameWheelApp directory, namespace and startup window. The launcher handles configuration and native window messages. PanelViewModel binds localized tiles and cancel to ICommand. Window code handles WPF lifecycle, positioning requests and event display. The test window keeps up to 200 events in memory and observes only its own routed events.
- **GameWheel.Core** is platform-independent .NET 10. System.Text.Json validates required fields and rejects unknown properties. Key translation uses a small allowlist of virtual-key values.
- **GameWheel.Windows** isolates user32 calls and native layout. The UI thread owns the hotkey and input lifecycle.
- **GameWheel.Tests** targets Core with xUnit and loads the same demo file as the app. It does not generate desktop input.

## Configuration

At startup the app copies each missing file from beside GameWheel.exe to %LocalAppData%\GameWheel. Edit the personal copies while the app is closed. Debug and packaged builds share these files. Existing files, including invalid ones, survive updates. To reset one file, rename its personal copy and restart. Back up any custom files from an older prototype before upgrading and copy them into the personal folder. The JSON files under GameWheelApp are distribution defaults.

| File | Fields |
| --- | --- |
| settings.json | hotkey is F1 through F11, default F9. language is en or de. |
| demo.json | commands is an ordered array of exactly six objects. Each needs nonblank icon, en and de text plus a key of A–Z, 0–9 or Space. |

Use short labels and a single supported symbol per icon. Names and values are case-sensitive. Activation keys are separate from command keys to prevent recursive activation. Registration conflicts disable the hotkey and appear in the launcher.

## Focus and input

RegisterHotKey disables auto-repeat. On WM_HOTKEY the launcher captures the foreground HWND, process ID and thread ID. The topmost panel uses ShowActivated=false, nonfocusable buttons and MA_NOACTIVATE so the target keeps focus. Positioning uses native window rectangles at opening. A 75 ms timer cancels on observed foreground loss.

Selection closes the panel, checks the captured identity, reasserts foreground with SetForegroundWindow and checks identity again immediately before SendInput. A held modifier or already pressed command key blocks the tap. The launcher reports failures. A single batch submits down and up. A partial insertion triggers an immediate release attempt, retried on cancellation, next send and shutdown. Cleanup releases only a pending generated key.

## Limitations

- Foreground verification and SendInput cannot be atomic. A very brief focus change can escape polling. Windows may block injection across privilege levels, including cleanup. An accepted input batch does not guarantee the game processed it.
- The focused game can keep responding to physical input. Cursor capture, raw input, exclusive fullscreen and games that ignore short virtual-key taps can prevent use. No cursor unlock or game pause is attempted.
- The fixed 646 × 460 WPF panel can extend beyond small or partly off-screen windows. It does not follow a moving window. Mixed-DPI layouts and long custom labels need testing.
- The application has no automatic game recognition. Use the trigger only when the intended target is active. Diagnostic event names and system error details may remain in English.


