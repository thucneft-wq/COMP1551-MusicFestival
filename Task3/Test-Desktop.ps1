# AI-assisted implementation: OpenAI ChatGPT, 22 October 2026. See MusicFestival.Desktop/README.md.
# BEGIN AI-GENERATED CODE QUOTATION "
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $festivalEvidence = Join-Path $PSScriptRoot 'MusicFestival.Desktop/Evidence'
    New-Item -ItemType Directory -Force -Path $festivalEvidence | Out-Null
    dotnet build 'MusicFestival.Desktop/MusicFestival.Desktop.csproj' -c Release --no-restore 2>&1 | Tee-Object -FilePath (Join-Path $festivalEvidence 'build.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Build failed. No tests started.' }
    dotnet run --project 'MusicFestival.Checks/MusicFestival.Checks.csproj' -c Release --no-restore 2>&1 | Tee-Object -FilePath (Join-Path $festivalEvidence 'console-regression.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Console regression failed.' }
    $festivalExe = Join-Path $PSScriptRoot 'MusicFestival.Desktop/bin/Release/net8.0-windows/MusicFestival.Desktop.exe'
    $festivalTest = Start-Process -FilePath $festivalExe -ArgumentList @('--self-test', ('"' + $festivalEvidence + '"')) -PassThru -WindowStyle Hidden
    if (-not $festivalTest.WaitForExit(45000)) {
        Stop-Process -Id $festivalTest.Id
        throw 'GUI checks timed out; only the test process was stopped.'
    }
    if ($festivalTest.ExitCode -ne 0) { throw 'GUI checks failed. Inspect Evidence/results.json.' }
    $festivalResult = Get-Content -LiteralPath (Join-Path $festivalEvidence 'results.json') -Raw | ConvertFrom-Json
    if ($festivalResult.failure) { throw $festivalResult.failure }
    Write-Host ($festivalResult.checks.Count.ToString() + ' GUI fixture checks passed. No MySQL connection was made.')
} finally { Pop-Location }
# END AI-GENERATED CODE QUOTATION "
