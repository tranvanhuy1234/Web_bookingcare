$ErrorActionPreference='Stop'
throw 'Disabled by project testing policy: no separate test databases or automatic test migrations. See docs/TestingGuide.md. Historical implementation below is retained for reference only.'

$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
New-Item -ItemType Directory -Force -Path backend/TestResults | Out-Null
if(Get-NetTCPConnection -LocalPort 5000,5173,1025,1026 -State Listen -ErrorAction SilentlyContinue) { throw 'E2E ports are occupied; verify and stop only owned test processes first.' }
$env:ASPNETCORE_ENVIRONMENT='Development'
$e2eDatabase='BookingCareDB_Tests_'+[guid]::NewGuid().ToString('N')
$env:ConnectionStrings__DefaultConnection='Server=localhost;Database='+$e2eDatabase+';Trusted_Connection=True;TrustServerCertificate=True;'
$randomBytes=New-Object byte[] 64
$generator=[System.Security.Cryptography.RandomNumberGenerator]::Create()
$generator.GetBytes($randomBytes)
$generator.Dispose()
$env:Jwt__SecretKey=[Convert]::ToBase64String($randomBytes)
$env:Email__EnableSsl='false'
$env:Email__Host='127.0.0.1'
$env:RateLimiting__PermitLimit='10000'
$env:RateLimiting__AccountPermitLimit='10000'
$env:FileStorage__AvatarDirectory='TestResults/e2e-avatars/'+[guid]::NewGuid().ToString('N')
$env:FileStorage__SpecialtyDirectory='TestResults/e2e-specialties/'+[guid]::NewGuid().ToString('N')
$env:VITE_API_BASE_URL='/api'
$env:Bootstrap__Email='phase5-admin-'+[guid]::NewGuid().ToString('N')+'@example.invalid'
$env:Bootstrap__Password='Bamboo river lantern 903!'
dotnet ef database update --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API --no-build
if($LASTEXITCODE -ne 0){throw 'E2E migrate failed'}
Push-Location backend/BookingCare.API
try {
 dotnet bin/Debug/net10.0/BookingCare.API.dll --bootstrap-admin --require-test-database
 if($LASTEXITCODE -ne 0){throw 'E2E bootstrap failed'}
} finally { Pop-Location }
$apiProcess=Start-Process -FilePath dotnet -ArgumentList 'bin/Debug/net10.0/BookingCare.API.dll','--urls','http://localhost:5000','--require-test-database' -WorkingDirectory "$projectRoot/backend/BookingCare.API" -WindowStyle Hidden -PassThru -RedirectStandardOutput "$projectRoot/backend/TestResults/phase5-api.log" -RedirectStandardError "$projectRoot/backend/TestResults/phase5-api.err"
$smtpProcess=Start-Process -FilePath node -ArgumentList 'e2e/smtp-server.mjs' -WorkingDirectory "$projectRoot/frontend" -WindowStyle Hidden -PassThru -RedirectStandardOutput "$projectRoot/backend/TestResults/phase5-smtp.log" -RedirectStandardError "$projectRoot/backend/TestResults/phase5-smtp.err"
$viteProcess=Start-Process -FilePath node -ArgumentList 'node_modules/vite/bin/vite.js','--host','localhost' -WorkingDirectory "$projectRoot/frontend" -WindowStyle Hidden -PassThru -RedirectStandardOutput "$projectRoot/backend/TestResults/phase5-vite.log" -RedirectStandardError "$projectRoot/backend/TestResults/phase5-vite.err"
@{Database=$e2eDatabase;AdminEmail=$env:Bootstrap__Email;ApiPid=$apiProcess.Id;SmtpPid=$smtpProcess.Id;VitePid=$viteProcess.Id} | ConvertTo-Json | Set-Content backend/TestResults/phase5-e2e-processes.json -Encoding UTF8
Write-Output 'Phase5 E2E services launched on a separate test database.'



