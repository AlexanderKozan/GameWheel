GameWheel v0.2.0-alpha.1 | Skyrim Special Edition | 10 minutes

Goal: Can the panel open and close reliably? Even a missing panel is useful
evidence. Save a report before exiting, including if nothing appears.

1  Prepare
Close the previous GameWheel. Extract this entire ZIP into a new folder.
Start GameWheel.exe. It is unsigned. If Windows warns, stop and ask the
sender. No separate installation or JSON copying is needed.
Select Skyrim, Standard and F8. Use the mouse button mapped to F8. Check
that F8 is free in the game and mods. Avoid F9 (Quickload). Verify F8
appears in the launcher message. These choices last until the app closes.

2  Record a baseline
Click Start diagnostics. Keep this launcher running throughout the test.
If F8 is unavailable, skip to step 5.
Click Test command panel. Choose Jump. The preview sends no input.
Click Open input test. With that window active, press the F8 mouse button.
Select Jump. Look for KeyUp Space above KeyDown Space. KeyUp F8 is normal.
Close only the input test. If the panel or Space pair was missing, go to 5.
Optional: In a blank Notepad window, try the same button and click Cancel.
Record whether the panel appeared. Close Notepad.

3  Try each mode in Skyrim Special Edition
Use windowed or borderless mode. Make a separate manual save. Stand still
in a quiet area away from others. Close game menus and release movement.
Use these modes in order. Return to GameWheel to change the mode, then
click back into Skyrim before each attempt. Keep diagnostics running.
  A  Standard           Game keeps focus.
  B  Active overlay     Panel temporarily takes focus. The game may pause.
  C  Screen-centered    Panel uses the monitor center. Game keeps focus.

For each mode press the mapped button ONCE. Wait two seconds. Record
whether the panel stayed visible, flashed or never appeared.
If absent, do not click blindly. Return to the launcher and try the next mode.
If visible, move the mouse slightly. If the pointer is missing, snaps back
or the camera moves, press the mapped button again to cancel without clicking.
Otherwise click Cancel and check that normal control returns.
If control is lost or an unintended action happens, stop and go to 5.

4  Optional single-command test
Only in a mode where the pointer and Cancel worked, reopen and click Jump.
Expect exactly one jump and no attack. Stop at the first unwanted action.

5  Save before closing
Return to GameWheel. Click Stop diagnostics, then Save diagnostic report.
Choose a folder and Save. Keep the generated filename. Recording keeps the
last 1,000 app events in memory. The report includes times, mode, configured
hotkey, window dimensions and outcomes. No window titles or typed text.
Review the report and share it privately with Feedback.txt or a verbal
description. Nothing is uploaded automatically. Close GameWheel afterwards.
