GameWheel v0.3.0-alpha.1  |  Dragon Age: The Veilguard on PC
One-handed input test  |  About 10–15 minutes

Use the existing F8 mouse button. Keep Feedback.txt handy, or give a verbal
report. Save the diagnostic report before closing, even if no action works.

1  Set up once
Close older versions. Extract ALL files into a new folder. Start GameWheel.exe.
This alpha is unsigned. If Windows warns, stop and check with the sender.
You need no separate kit, installer, .NET download or JSON edits.

Choose Dragon Age: The Veilguard, Active overlay, F8 and Compatible.
Check that the launcher confirms F8. If unavailable, close other copies
of GameWheel and retry. Keep your usual mouse and WASD setup.
Choose Test command panel. Check these six labels and keys.

  Jump        F          Dodge       Space        Interact   E
  Map         M          Inventory   I            Pause      Esc

Click any tile to close the preview. It sends nothing.
Close and reopen GameWheel once. Check that your selections remain.
If needed, reselect them and note the problem. Click Start diagnostics.
Keep GameWheel open for the rest of the test. Recording starts only on request.

2  Check input outside the game
Choose Open input test. While that window is active, press the F8 mouse
button once, then click Jump. Expect KeyUp F above KeyDown F (newest first).
KeyUp F8 is normal. Repeat separately for Map (M) and Inventory (I).
Close only the test window. In a blank Notepad tab, use F8 before each of
the same three tiles. Expect fmi, ignoring case. Do not save the text.
If the keys are wrong or missing, go to step 5. Skip Notepad if unavailable.

3  Compare presets in the game
Use borderless windowed mode, outside combat on safe, flat ground. Save
first. The game keeps running while the panel is open. Check that F8 is free
and Jump is F. If practical, verify one normal jump without GameWheel.
Use these presets in order. The two numbers mean wait after focus returns
and minimum time the key stays down. Only change Input preset.

  A  Compatible   Virtual key     150 ms / 80 ms
  B  Original     Virtual key     Immediate tap, as in the previous alpha
  C  Scan code    Scan code       150 ms / 80 ms
  D  Extended     Scan code       300 ms / 150 ms

For each preset:
  • Return to the game. Release movement buttons and stand still.
  • Press the mapped button. Check the free pointer, then click Cancel.
  • Open again, click Jump once and wait two seconds. Record the response.
  • If you can close the menus with your normal controls, try Map and
    Inventory separately. Close each menu before the next attempt.
  • Return to the launcher to change presets. Leave diagnostics on.

If the panel is missing, do not click blindly. If the pointer is trapped,
press the mapped button again to cancel. Stop on an unintended action,
stuck key, loss of control or an unsafe situation. Go to step 5.
A second F8 during a pending command cancels it. Give each action time.

4  Ten consecutive attempts
Choose the preset that worked best for Jump. Skip if none worked.
From a standstill, open the panel and click Jump once. Wait for landing
and normal control before the next attempt. Repeat up to ten times.
Stop at the first failure. A pass is ten consecutive single jumps with
no extra click, camera movement, stuck key or loss of control.

5  Save before exiting
Return to GameWheel. Choose Stop diagnostics, then Save diagnostic report.
Use the suggested name and save locally. Fill in Feedback.txt if convenient.
The report contains recent GameWheel actions, generated keys, timing, window
dimensions and results. It excludes typed text and window titles. No upload
is automatic. Review and share the report and observations privately.
To roll back, close GameWheel and run the previous version in its own folder.
