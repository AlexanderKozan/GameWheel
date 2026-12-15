\# GameWheel — Development Instructions



\## Purpose

GameWheel is a Windows gaming accessibility application for users who can operate a mouse with one hand but struggle with numerous physical buttons and keyboard shortcuts.



Its purpose is to replace memorized keyboard commands with intuitive graphical commands.



\## Design Principles

\- Accessibility and simplicity take priority over feature count.

\- All normal user interactions must be possible with one hand.

\- Use large icons, readable labels and generous click targets.

\- Do not require voice commands or keyboard interaction during normal use.

\- Support existing mouse and gaming hardware without proprietary SDKs.

\- Support German and English localization.



\## Architecture

\- C# and .NET 10.

\- WPF with MVVM.

\- GameWheel.App: presentation layer.

\- GameWheel.Core: platform-independent application logic.

\- GameWheel.Windows: Windows-specific input and window management.

\- GameWheel.Tests: xUnit tests.

\- Game-specific behavior must be defined through JSON profiles wherever possible.

\- Separate game profiles from personal accessibility preferences.



\## Technical Constraints

\- Local execution only.

\- No cloud services, AI dependencies or telemetry.

\- No game process injection or memory modification.

\- Use standard Windows APIs for input simulation.

\- Verify the intended foreground window before sending input.

\- Release all application-generated held keys on cancellation or shutdown.

\- Initially support windowed and borderless-windowed games.

\- Avoid unnecessary external dependencies.



\## Development Rules

\- Keep implementations simple and maintainable.

\- Work in small, independently testable increments.

\- Build the solution after every implementation task.

\- Add unit tests for new core functionality.

\- Document architectural decisions and known limitations.

\- Do not silently change established requirements.

\- Do not commit changes without explicit approval.

\- Report build results, test results and outstanding issues.

\- Do not claim that interactive GUI or game tests passed unless actually performed.

