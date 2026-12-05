# AI attribution: OpenAI ChatGPT, 20 October 2026.
# BEGIN AI-GENERATED CODE QUOTATION "
# Builds before requesting any password. Does not modify the normal app output.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $evidenceBuild = Join-Path $PSScriptRoot '.evidence-build'
    $appBuild = Join-Path $evidenceBuild 'app'
    $runnerBuild = Join-Path $evidenceBuild 'runner'
    dotnet build 'MusicFestival/MusicFestival.csproj' --configuration Release --no-restore --output $appBuild --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed; no database connection attempted.' }
    dotnet build 'MusicFestival.Evidence/MusicFestival.Evidence.csproj' --configuration Release --no-restore --output $runnerBuild --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw 'Evidence runner build failed; no database connection attempted.' }
    $appDll = Join-Path $appBuild 'MusicFestival.dll'
    $runnerDll = Join-Path $runnerBuild 'MusicFestival.Evidence.dll'
    dotnet $runnerDll --app $appDll --self-test
    if ($LASTEXITCODE -ne 0) { throw 'Offline self-test failed; no database connection attempted.' }
    dotnet $runnerDll --app $appDll --out (Join-Path $PSScriptRoot 'Evidence')
    if ($LASTEXITCODE -eq 0) { Write-Host 'Finished. Send the evidence folder name to your assistant.' }
    elseif ($LASTEXITCODE -eq 2) { Write-Host 'Cancelled. No live test was run.' }
    else { Write-Host 'STOPPED. Do not rerun or reset the database. Share the non-secret results.json for review.' }
}
finally {
    Pop-Location
    Read-Host 'Press Enter to close' | Out-Null
}
# END AI-GENERATED CODE QUOTATION "
