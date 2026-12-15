GameWheel | Windows x64 test build

First test without a game
1. Extract the entire ZIP into a new folder.
2. Double-click GameWheel.exe. The .NET runtime is included.
   This build is unsigned. If Windows displays a security warning,
   stop and check with the sender.
3. Click Open input test and leave that window active.
4. Press the mouse button mapped to F9, or use F9 for this test.
5. Click Jump. Look for KeyUp Space directly above KeyDown Space.
   The newest events appear first.
6. Open the panel again and click Cancel. No new command should appear.
   Seeing KeyUp F9 when you release the trigger is normal.
7. Close the main window to exit. Use Feedback.txt to share observations
   manually. Nothing is sent automatically.

F9 is global. The active window receives the command. Only test in windows
where the action is safe. Check game rules and bindings before testing
in a windowed or borderless game.

Settings and updates
Open %LocalAppData%\GameWheel in File Explorer. With GameWheel closed,
edit settings.json to select en or de. If F9 is unavailable, pick a free
key from F1 to F11 and update the mouse mapping to match. The six commands
are in demo.json. Files in the extracted folder are first-run defaults.
To update, close GameWheel and extract the new ZIP into a new folder.
Your personal files are kept.
