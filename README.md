# Windows Cleanup Utility

A lightweight Windows command-line cleanup tool built with **C# and .NET 9**.

Windows Cleanup Utility helps remove unnecessary temporary files and Windows maintenance data to recover disk space and keep Windows systems clean.

## Built With

- C#
- .NET 9
- .NET CLI
- Windows APIs
- System.ServiceProcess.ServiceController

## Features

### Temporary File Cleanup

Removes:

- User temporary files
- Windows temporary files

### Windows Update Cleanup

Cleans:

- Windows Update download cache
- Background Intelligent Transfer Service (BITS) cache

### Recycle Bin Cleanup

After running all cleanup tasks, a menu offers to empty the Recycle Bin
on all drives. Press `1` to permanently delete its contents, or any other key to skip it.
If no keyboard is available, cleanup is skipped.

### Safe Execution

- Handles locked files gracefully
- Reports skipped files
- Requires administrator privileges for protected locations

---

# Getting Started

## Requirements

- Windows 10 or Windows 11
- .NET 9 SDK
- PowerShell

Verify your .NET installation:

```powershell
dotnet --version
```

## Clone Repository

```powershell
git clone <repository-url>
cd WindowsCleanup
```

Restore dependencies:

```powershell
dotnet restore
```

---

# Development

Run the application from source:

```powershell
dotnet run -- --help
```

## Commands

### Show Version

```powershell
dotnet run -- --version
```

### Clean User Temporary Files

```powershell
dotnet run -- --temp
```

### Clean Windows Temporary Files

Requires Administrator privileges.

```powershell
dotnet run -- --windows-temp
```

### Clean Windows Update Cache

Requires Administrator privileges.

```powershell
dotnet run -- --update-cache
```

### Run All Cleanup Tasks

Requires Administrator privileges.

```powershell
dotnet run -- --all
```

---

# Publishing

From the project folder, run:

```powershell
dotnet publish
```

This will:

- Build the application in Release mode
- Publish a self-contained Windows executable
- Create a portable output folder
- Copy the README with the executable

The output will be:

```
publish\
│
├── WindowsCleanup.exe
└── README.md
```

The published application is self-contained and does not require the .NET runtime to be installed.

---

# First Time PowerShell Script Warning

Windows may block PowerShell scripts by default.

If you receive:

```
running scripts is disabled on this system
```

enable locally created scripts by running:

```powershell
Set-ExecutionPolicy RemoteSigned -Scope CurrentUser
```

After confirming the change, close and reopen PowerShell.

This is a one-time setup for your development environment.

Then run the script again.

---

# Running the Published Application

After publishing:

```powershell
cd .\publish
```

Display help:

```powershell
.\WindowsCleanup.exe --help
```

Show version:

```powershell
.\WindowsCleanup.exe --version
```
Run all cleanup tasks:

> Requires Administrator privileges.

```powershell
.\WindowsCleanup.exe --all
```

---

# Desktop Icon

After publishing, you can create a desktop icon that runs all cleanup tasks with one double-click.

From the project folder, run:

```powershell
.\scripts\create-shortcut.ps1
```

This creates a **Windows Cleanup** shortcut on your desktop that points to `publish\WindowsCleanup.exe`.

When you double-click it:

1. Windows asks for administrator permission (UAC).
2. All cleanup tasks run, then a menu offers optional cleanup: press 1 to empty the Recycle Bin, 2 to shrink the Linux (WSL) disk (experimental), 3 for both, or any other key to finish.
   Shrinking the disk shuts down WSL, so save your work and close all Linux windows first.
3. The window stays open until you press a key.

Running `WindowsCleanup.exe` with no command behaves the same way.

> Don't move or delete the `publish` folder, or the shortcut will stop working. Re-run the script if you move it.

## Changing the Icon

Right-click the shortcut, choose **Properties**, then **Shortcut** > **Change Icon...**.

To change it permanently, edit the `IconLocation` line in `scripts\create-shortcut.ps1` and re-run the script.

---

# Project Structure

```
WindowsCleanup.CLI
│
├── Program.cs
│
├── scripts
│   └── publish.ps1
│
└── Services
    ├── CleanupService.cs
    ├── WindowsUpdateService.cs
    ├── ConsoleLogger.cs
    ├── AdminService.cs
    └── AppInfo.cs
```

---

# Versioning

The application version is managed through the project file:
Display the current version:

```powershell
.\WindowsCleanup.exe --version
```

---

# Roadmap

Future improvements:

- [ ] Disk space analysis
- [ ] Before/after cleanup report
- [ ] Dry-run mode
- [ ] Browser cache cleanup
- [x] Recycle Bin cleanup
- [x] Shrink the Linux (WSL) disk (experimental)
- [ ] Windows repair tools
- [ ] Scheduled cleanup
- [ ] GUI application
- [ ] Windows installer package

---

# License

MIT License