$exe = Join-Path $PSScriptRoot "..\publish\WindowsCleanup.exe" | Resolve-Path

$desktop = [Environment]::GetFolderPath("Desktop")
$shortcutPath = Join-Path $desktop "Windows Cleanup.lnk"

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exe.Path
$shortcut.WorkingDirectory = Split-Path $exe.Path
$shortcut.IconLocation = "$env:SystemRoot\System32\shell32.dll,31"
$shortcut.Description = "Run Windows Cleanup"
$shortcut.Save()

Write-Host "Desktop shortcut created: $shortcutPath"
