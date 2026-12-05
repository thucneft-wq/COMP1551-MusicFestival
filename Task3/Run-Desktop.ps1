# AI-assisted implementation: OpenAI ChatGPT, 22 October 2026. See MusicFestival.Desktop/README.md.
# BEGIN AI-GENERATED CODE QUOTATION "
param([switch]$Demo, [string]$Database = 'comp1551_festival')
$ErrorActionPreference = 'Stop'
$festivalNames = @('MUSICFESTIVAL_DB_USER', 'MUSICFESTIVAL_DB_PASSWORD', 'MUSICFESTIVAL_DB_HOST', 'MUSICFESTIVAL_DB_PORT', 'MUSICFESTIVAL_DB_NAME')
$festivalPrevious = @{}
foreach ($festivalKey in $festivalNames) { $festivalPrevious[$festivalKey] = [Environment]::GetEnvironmentVariable($festivalKey, 'Process') }
$festivalSecret = $null
$festivalPointer = [IntPtr]::Zero
Push-Location -LiteralPath $PSScriptRoot
try {
    dotnet build 'MusicFestival.Desktop/MusicFestival.Desktop.csproj' --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'Build failed. No database connection was attempted.' }
    $festivalExe = Join-Path $PSScriptRoot 'MusicFestival.Desktop/bin/Release/net8.0-windows/MusicFestival.Desktop.exe'
    if ($Demo) {
        Start-Process -FilePath $festivalExe -ArgumentList '--demo' -Wait
    } else {
        Write-Host "MySQL mode: $Database on 127.0.0.1:3307. Confirmed Add/Edit/Delete operations change this database."
        if ((Read-Host 'Type OPEN to continue, or press Enter to cancel') -cne 'OPEN') { return }
        $env:MUSICFESTIVAL_DB_USER = Read-Host 'MySQL application username (not root)'
        $festivalSecret = Read-Host 'MySQL password (hidden; not saved)' -AsSecureString
        $festivalPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($festivalSecret)
        $env:MUSICFESTIVAL_DB_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($festivalPointer)
        $env:MUSICFESTIVAL_DB_HOST = '127.0.0.1'
        $env:MUSICFESTIVAL_DB_PORT = '3307'
        $env:MUSICFESTIVAL_DB_NAME = $Database
        Start-Process -FilePath $festivalExe -Wait
    }
} finally {
    foreach ($festivalKey in $festivalNames) { [Environment]::SetEnvironmentVariable($festivalKey, $festivalPrevious[$festivalKey], 'Process') }
    if ($festivalPointer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($festivalPointer) }
    if ($null -ne $festivalSecret) { $festivalSecret.Dispose() }
    Pop-Location
}
# END AI-GENERATED CODE QUOTATION "
