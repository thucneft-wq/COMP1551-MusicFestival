# AI attribution: OpenAI ChatGPT, 19 October 2026. See MusicFestival/LEARNING.txt.
# BEGIN AI-GENERATED CODE QUOTATION "
# Run in a local PowerShell terminal; do not send the password through chat.
$ErrorActionPreference = 'Stop'
$festivalNames = @('MUSICFESTIVAL_DB_USER', 'MUSICFESTIVAL_DB_PASSWORD',
    'MUSICFESTIVAL_DB_HOST', 'MUSICFESTIVAL_DB_PORT', 'MUSICFESTIVAL_DB_NAME')
$festivalPrevious = @{}
foreach ($festivalKey in $festivalNames) {
    $festivalPrevious[$festivalKey] = [Environment]::GetEnvironmentVariable($festivalKey, 'Process')
}
$festivalSecret = $null
$festivalPointer = [IntPtr]::Zero
Push-Location -LiteralPath $PSScriptRoot
try {
    # Build BEFORE requesting credentials; package/build processes do not need them.
    dotnet build 'MusicFestival/MusicFestival.csproj' --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'Build failed. Database connection was not attempted.' }

    $env:MUSICFESTIVAL_DB_USER = Read-Host 'MySQL application username (not root)'
    $festivalSecret = Read-Host 'MySQL password (hidden; not saved)' -AsSecureString
    $festivalPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($festivalSecret)
    # Only this PowerShell process and its child receive the temporary credentials.
    # Process memory/env is not a secret vault; use a private local session.
    $env:MUSICFESTIVAL_DB_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($festivalPointer)
    $env:MUSICFESTIVAL_DB_HOST = '127.0.0.1'
    $env:MUSICFESTIVAL_DB_PORT = '3307'
    $env:MUSICFESTIVAL_DB_NAME = 'comp1551_festival'
    & (Join-Path $PSScriptRoot 'MusicFestival/bin/Release/net8.0/MusicFestival.exe')
}
finally {
    # Restore the caller's process environment; never persist with setx or a file.
    foreach ($festivalKey in $festivalNames) {
        [Environment]::SetEnvironmentVariable($festivalKey, $festivalPrevious[$festivalKey], 'Process')
    }
    if ($festivalPointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($festivalPointer)
    }
    if ($null -ne $festivalSecret) { $festivalSecret.Dispose() }
    Pop-Location
}
# END AI-GENERATED CODE QUOTATION "
