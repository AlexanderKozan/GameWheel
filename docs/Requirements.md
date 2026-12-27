# GameWheel requirements

## Milestone 1

A player who can aim and click with one hand should be able to choose an action without remembering its key. A reachable mouse button mapped to F9 opens a rectangular panel over the active window. The launcher itself is excluded. The player clicks one of six large, labeled icons or cancels with a full-width button or another hotkey press.

GameWheel must close the panel before sending one key tap to the original foreground window. A changed target cancels the operation. Cancellation and shutdown must release any outstanding generated keys. A separate local event window allows testing without a game.

Use editable JSON for game commands and separate personal preferences for activation and English or German display. Run locally on Windows with standard APIs, without telemetry, cloud services, AI, proprietary SDKs, injection or memory modification. Target windowed and borderless applications.

## Launch in Visual Studio

1. Install Visual Studio with .NET desktop development and .NET 10 targeting support. Open **GameWheel.slnx**. If prompted about the renamed project, reload the solution.
2. Set **GameWheel.App** as the startup project. Build Solution, then choose **Debug → Start Without Debugging**. This avoids debugger shortcuts. Run the xUnit suite separately with **Test → Run All Tests**.
3. Select Demonstration, Standard, F9 and Original for the following baseline. Click **Open input test**. Leave the test window active. Map an accessible mouse button to F9 using the device's existing configuration, or use F9 directly for development. The hotkey is reserved globally while GameWheel runs.
4. Close the launcher to exit and release the registration.

## Manual acceptance checks

- Click in the test window and turn the wheel. Expect timestamped MouseDown, MouseUp and MouseWheel events. The newest event appears first.
- Trigger F9. Check that all six icons, labels and Cancel appear centered over the test window. Select Jump. Expect KeyDown Space followed by KeyUp Space, with no tile click passed through. Windows can also deliver KeyUp F9 from the physical trigger.
- Repeat for Interact (E), Inventory (I), Map (M), Crouch (C) and Light (F).
- Reopen and click Cancel, then repeat using F9 to dismiss. Neither should generate a command. Open again and switch to another window. The panel should disappear without typing. Close the test window with the panel open and check the same behavior.
- Select Deutsch and F8, then relaunch. Check German labels and the new trigger. Restore en and F9 afterwards.
- Temporarily change a key in the personal demo.json to an unsupported value. Select Personal and confirm the launcher reports a configuration error and no panel opens. Restore the profile and restart.
- Before trying any game, check its rules and bindings. Use only a windowed or borderless target where these actions are safe. The prototype can target ordinary desktop apps too.



## Milestone 2 acceptance

- Verify profile switching, including existing personal commands, without replacing personal files. Check German and English launcher labels.
- A preview selection must never generate input. In each mode verify cancellation, focus loss, a normal tap and closing the target. Active mode must suppress input if focus restoration fails.
- Check registration conflicts and missing configuration. Start diagnostics, test the trigger and save a report. Check that events stop when recording stops and that typed text, titles and paths are absent.

## Milestone 3 acceptance

- Select Dragon Age. Verify Active overlay, F8 when switching from F9, and the profile's preset (Compatible in v0.3, Scan code in v0.4). Check that profile, mode, hotkey, language and preset survive a restart. Confirm diagnostics stay off by default.
- Compare the four presets in the input test and in another application. For Jump, Map and Inventory expect F, M and I. Pause should produce Escape. Verify a single down/up pair per command.
- With Extended, trigger cancellation or switch focus during the recovery interval. No key-down should follow. During a hold the matching release must still run. Also check normal shutdown and modifier blocking.
- Save and inspect the diagnostic report. Follow the [English](tester/README-EN.txt) or [German](tester/README-DE.txt) Dragon Age guide. The gameplay goal is ten consecutive successful single jumps without unintended mouse actions, stuck keys or loss of control.

## Milestone 4 acceptance

- Use the [English](tester/README-EN.txt) or [German](tester/README-DE.txt) comparison guide. Grid and Wheel must share order, keys, mode and timing. Check that direct selection on both layouts submits one down/up pair in the input test. Hover, cancellation, focus loss and preview must send no command.
- Check pointer placement near screen edges, the center cancel target and the full grid cancel bar. Verify contrast, size, reach and opacity options. Restart to check persistence, then switch profiles. Check that a v0.3 preset override survives restart.
- Exercise groups, Back and confirmation on each layout. Test Pause with confirmation enabled only in preview or the input test. Check that a profile without categories still shows the six commands.
- Compare two rounds per layout with equal settings. Review the local timing summary separately from [accuracy and comfort](tester/Feedback.txt). Record which layout the player prefers and any unexpected actions. Avoid setting a speed threshold before the player has tried both.
