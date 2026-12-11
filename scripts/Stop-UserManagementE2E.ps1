$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$statePath=Join-Path $projectRoot 'backend/TestResults/phase5-e2e-processes.json'
if(!(Test-Path -LiteralPath $statePath)){return}
$state=Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
foreach($item in @(
 @{Id=$state.ApiPid;Match='*BookingCare.API.dll*--require-test-database*'},
 @{Id=$state.SmtpPid;Match='*e2e/smtp-server.mjs*'},
 @{Id=$state.VitePid;Match='*node_modules/vite/bin/vite.js*'}
)){
 $ownedProcess=Get-CimInstance Win32_Process -Filter ('ProcessId='+$item.Id)
 if($ownedProcess -and $ownedProcess.CommandLine -like $item.Match){Stop-Process -Id $item.Id -Force}
}
Write-Output 'Stopped recorded E2E processes; test database and artifacts retained.'

