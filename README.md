# ForceTerminate

Some apps block Alt+F4 with confirmation pop-ups — this makes Alt+F4 actually work.

A tiny .NET 9 Windows tray app that intercepts Alt+F4 globally and force-terminates
the foreground window's process tree via TerminateProcess. No save dialogs. No pop-up defenses.

- Explorer windows close normally (your taskbar survives)
- Ctrl+Alt+F4 is left untouched
- Auto-registers itself at Windows startup on first run
- ~120 lines, no dependencies at all: publishing produces one self-contained .exe

## Build

```powershell
dotnet publish -c Release -o publish
```

The result is a single `publish\ForceTerminate.exe` (~48 MB, self-contained, win-x64)
that needs neither the .NET runtime nor any other file next to it.
