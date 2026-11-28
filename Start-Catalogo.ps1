param([switch]$NoDesktop, [switch]$NoBrowser, [switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) {
    $localDotnet = Join-Path $env:LOCALAPPDATA 'Microsoft/dotnet'
    if (Test-Path (Join-Path $localDotnet 'dotnet.exe')) { $env:PATH = "$localDotnet;$env:PATH"; $env:DOTNET_ROOT = $localDotnet }
}
foreach ($command in @('dotnet','npm.cmd')) { if (!(Get-Command $command -ErrorAction SilentlyContinue)) { throw "Instale $command e abra novamente o PowerShell. Consulte o README." } }
function Invoke-Checked([scriptblock]$Action) { & $Action; if ($LASTEXITCODE -ne 0) { throw "Falha ao executar: $Action" } }
function Test-Port([int]$Port) { $connection = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue; return $null -ne $connection }
foreach ($port in @(5080,5173)) { if (Test-Port $port) { throw "A porta $port está ocupada. Encerre a instância anterior antes de iniciar." } }
$processes = @()
try {
    if (!$SkipBuild) {
        Invoke-Checked { dotnet tool restore }
        Invoke-Checked { dotnet build Catalogo.sln -c Release }
        Push-Location src/Catalogo.Web
        try { Invoke-Checked { npm.cmd ci }; Invoke-Checked { npm.cmd run build } } finally { Pop-Location }
    }
    $logPath = Join-Path $PSScriptRoot 'artifacts/logs'
    New-Item -ItemType Directory -Force -Path $logPath | Out-Null
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $api = Start-Process dotnet -ArgumentList 'src/Catalogo.Api/bin/Release/net8.0/Catalogo.Api.dll --urls http://localhost:5080' -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput "$logPath/api.log" -RedirectStandardError "$logPath/api-error.log"
    $processes += $api
    $ready = $false
    for ($attempt=0; $attempt -lt 40; $attempt++) {
        if ($api.HasExited) { throw "A API encerrou. Consulte $logPath/api-error.log" }
        try { $null = Invoke-RestMethod http://localhost:5080/health; $ready = $true; break } catch { Start-Sleep -Seconds 1 }
    }
    if (!$ready) { throw 'A API não iniciou no tempo esperado.' }
    $web = Start-Process $env:ComSpec -ArgumentList '/d /c npm.cmd run dev --prefix src/Catalogo.Web' -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput "$logPath/web.log" -RedirectStandardError "$logPath/web-error.log"
    $processes += $web
    $webReady = $false
    for ($attempt=0; $attempt -lt 40; $attempt++) {
        try { $null = Invoke-WebRequest http://localhost:5173 -UseBasicParsing; $webReady = $true; break } catch { Start-Sleep -Seconds 1 }
    }
    if (!$webReady) { throw 'O Website não iniciou. Consulte artifacts/logs.' }
    if (!$NoDesktop) {
        # This visible window is the requested interactive Desktop application.
        $desktop = Start-Process dotnet -ArgumentList 'src/Catalogo.Desktop/bin/Release/net8.0-windows/Catalogo.Desktop.dll' -WorkingDirectory $PSScriptRoot -PassThru
        $processes += $desktop
    }
    if (!$NoBrowser) { Start-Process 'http://localhost:5173' }
    Write-Host "`nCatálogo pronto. Web: http://localhost:5173 | Swagger: http://localhost:5080/swagger" -ForegroundColor Green
    Write-Host 'Demonstração: admin / Catalogo@2026 (somente no primeiro início com banco vazio).'
    Write-Host 'Mantenha esta janela aberta. Pressione Enter para encerrar os serviços.'
    $null = Read-Host
} finally {
    foreach ($process in $processes) {
        # Terminate only this script's own process trees, including npm/Vite children.
        if (!$process.HasExited) { & taskkill.exe /PID $process.Id /T /F 2>$null | Out-Null }
    }
}
