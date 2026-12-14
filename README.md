# ForceTerminate

Some apps block Alt+F4 with confirmation pop-ups — this makes Alt+F4 actually work.

A tiny .NET 11 Windows tray app that intercepts Alt+F4 globally and force-terminates
the foreground window's process tree via TerminateProcess. No save dialogs. No pop-up defenses.

- Explorer windows close normally (your taskbar survives)
- Ctrl+Alt+F4 is left untouched
- Auto-registers itself at Windows startup on first run
- ~100 lines, no dependencies beyond the .NET runtime
