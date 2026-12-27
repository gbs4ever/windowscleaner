# Windows Cleanup Utility

A small command-line tool that frees up disk space on Windows by clearing temporary files and old Windows Update downloads. Built with C# and .NET 9.

## What it cleans

Every full cleanup clears:

- Your temporary files
- Windows temporary files
- The Windows Update download cache

Files that are in use are skipped and reported.

Then a menu offers optional cleanup. It only shows what applies to your computer:

| Key | Action |
| --- | --- |
| `1` | Permanently empty the Recycle Bin |
| `2` | Shrink the Linux (WSL) disk (experimental) |
| `3` | Both |
| Any other key | Finish |

> **Warning:** Shrinking the Linux disk shuts down WSL, and any unsaved work in Linux could be lost. Save your work and close all WSL and Linux windows first, including VS Code. The tool asks you to confirm before it starts.

## Install

You need Windows 10 or 11 and the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0). In PowerShell, run:

```powershell
git clone https://github.com/gbs4ever/windowscleaner.git
cd windowscleaner
dotnet publish
.\scripts\create-shortcut.ps1
```

This builds `publish\WindowsCleanup.exe` and puts a **Windows Cleanup** icon on your desktop. The exe also runs on computers that don't have .NET installed.

- **"Running scripts is disabled on this system":** run `Set-ExecutionPolicy RemoteSigned -Scope CurrentUser` once, then run the icon script again.
- **"Access to the path is denied" when publishing:** close the cleanup window, then run `dotnet publish` again.
- **Moved the project folder?** Run the icon script again, because the icon points to the `publish` folder.

## Use

Double-click the desktop icon and approve the administrator prompt. It runs the full cleanup, then shows the menu.

You can also run a single task from a terminal:

```powershell
.\publish\WindowsCleanup.exe --temp
```

| Command | What it does | Needs administrator |
| --- | --- | --- |
| `--temp` | Clean your temporary files | No |
| `--windows-temp` | Clean Windows temporary files | Yes |
| `--update-cache` | Clean the Windows Update cache | Yes |
| `--all` | Run the full cleanup, then show the menu | Yes |
| `--version` | Show the version | No |
| `--help` | Show help | No |

To try changes without publishing, use `dotnet run -- --temp`.

## Roadmap

- [x] Recycle Bin cleanup
- [x] Shrink the Linux (WSL) disk (experimental)
- [ ] Disk space analysis
- [ ] Before/after cleanup report
- [ ] Dry-run mode
- [ ] Browser cache cleanup
- [ ] Windows repair tools
- [ ] Scheduled cleanup
- [ ] GUI application
- [ ] Windows installer package

## License

[MIT](MIT%20License)
