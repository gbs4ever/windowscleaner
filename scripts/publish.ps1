# Same as running "dotnet publish" in the project folder. The settings are in WindowsCleanup.CLI.csproj.
dotnet publish (Join-Path $PSScriptRoot "..")

if ($LASTEXITCODE -ne 0) {
    Write-Host "Publish FAILED. The first error above says why." -ForegroundColor Red
    exit 1
}

Write-Host "Publish complete: publish\WindowsCleanup.exe" -ForegroundColor Green
