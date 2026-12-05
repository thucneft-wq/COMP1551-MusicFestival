# AI-assisted verification, OpenAI ChatGPT, 23 October 2026.
# Every invocation creates a new evidence folder; historical results are untouched.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.dotnet-local'
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    $backstageEvidence = Join-Path $PSScriptRoot ('MusicFestival.Desktop/Evidence-Backstage/' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
    New-Item -ItemType Directory -Path $backstageEvidence | Out-Null
    dotnet build MusicFestival.Desktop/MusicFestival.Desktop.csproj -c Release --no-restore 2>&1 | Tee-Object -FilePath (Join-Path $backstageEvidence 'build.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    dotnet run --project MusicFestival.Checks/MusicFestival.Checks.csproj -c Release --no-restore 2>&1 | Tee-Object -FilePath (Join-Path $backstageEvidence 'console-regression.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Console regression failed.' }
    $backstageExe = Join-Path $PSScriptRoot 'MusicFestival.Desktop/bin/Release/net8.0-windows/MusicFestival.Desktop.exe'
    foreach ($backstageSuite in @(@('--self-test','original-checks'), @('--design-check','design-checks'))) {
        $backstageOutput = Join-Path $backstageEvidence $backstageSuite[1]
        $backstageProcess = Start-Process -FilePath $backstageExe -ArgumentList @($backstageSuite[0], ('"' + $backstageOutput + '"')) -PassThru -WindowStyle Hidden
        if (-not $backstageProcess.WaitForExit(45000)) {
            Stop-Process -Id $backstageProcess.Id
            throw 'Fixture checks timed out; only the owned test process was stopped.'
        }
        if (-not (Test-Path -LiteralPath (Join-Path $backstageOutput 'results.json'))) { throw "No result produced: $backstageOutput" }
        $backstageResult = Get-Content -LiteralPath (Join-Path $backstageOutput 'results.json') -Raw | ConvertFrom-Json
        if ($backstageResult.failure -or ($backstageResult.checks | Where-Object { -not $_.passed })) { throw $backstageResult.failure }
        Write-Host ($backstageSuite[1] + ': ' + $backstageResult.checks.Count + ' fixture checks passed')
    }
    Write-Host ('New evidence: ' + $backstageEvidence)
} finally { Pop-Location }
