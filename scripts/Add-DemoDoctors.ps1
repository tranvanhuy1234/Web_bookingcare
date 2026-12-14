# Explicit operator seed, authorized by the user. Not a test or automatic startup seed.
# Inserts only the three manifest entries. No migrations, deletes, updates or schedules.
param([switch]$Apply)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$manifest = Get-Content (Join-Path $projectRoot 'image/demo-doctors.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($manifest.Count -ne 3) { throw 'Expected exactly three demo doctors.' }
if (-not $Apply) { $manifest | Select-Object name,specialty,email,avatarFile; return }
$avatarDir = Join-Path $projectRoot 'backend/BookingCare.API/wwwroot/uploads/avatars'
Add-Type -AssemblyName System.Drawing
foreach ($entry in $manifest) {
    if ($entry.email -notlike 'demo.doctor.*@bookingcare.invalid' -or $entry.avatarFile -notmatch '^[a-f0-9]{32}\.png$') { throw 'Invalid demo manifest.' }
    $pngPath = Join-Path $avatarDir $entry.avatarFile
    if (-not (Test-Path -LiteralPath $pngPath)) {
        $sourcePath = Join-Path $avatarDir ('sample-doctor-pexels-' + $entry.photoId + '.jpg')
        $photo = [Drawing.Image]::FromFile($sourcePath)
        try {
            if ($photo.Width -gt 512 -or $photo.Height -gt 512) { throw 'Avatar exceeds size limit.' }
            $clean = New-Object Drawing.Bitmap $photo.Width,$photo.Height
            $graphics = [Drawing.Graphics]::FromImage($clean)
            try { $graphics.DrawImage($photo,0,0,$photo.Width,$photo.Height); $clean.Save($pngPath,[Drawing.Imaging.ImageFormat]::Png) }
            finally { $graphics.Dispose(); $clean.Dispose() }
        } finally { $photo.Dispose() }
    }
}
# Identity V3 hash, compatible with the application's PBKDF2-SHA512/210000 policy.
# A random password is never persisted or printed. These are display-only demo accounts.
function New-DemoPasswordHash {
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    $salt = New-Object byte[] 16; $secret = New-Object byte[] 48
    try { $rng.GetBytes($salt); $rng.GetBytes($secret) } finally { $rng.Dispose() }
    $derive = [Security.Cryptography.Rfc2898DeriveBytes]::new([Convert]::ToBase64String($secret),$salt,210000,[Security.Cryptography.HashAlgorithmName]::SHA512)
    try { $subkey=$derive.GetBytes(32) } finally { $derive.Dispose(); [Array]::Clear($secret,0,$secret.Length) }
    $payload = New-Object byte[] 61; $payload[0]=1
    $offset=1
    foreach($number in @(2,210000,16)) { $networkBytes=[BitConverter]::GetBytes([int]$number); [Array]::Reverse($networkBytes); [Array]::Copy($networkBytes,0,$payload,$offset,4); $offset+=4 }
    [Array]::Copy($salt,0,$payload,13,16); [Array]::Copy($subkey,0,$payload,29,32)
    return [Convert]::ToBase64String($payload)
}
$connection = New-Object Data.SqlClient.SqlConnection 'Server=localhost;Database=BookingCareDB;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=10'
$transaction = $null
function Invoke-DemoScalar([string]$sql,[hashtable]$values) {
    $command=$connection.CreateCommand(); $command.Transaction=$transaction; $command.CommandText=$sql
    foreach($key in $values.Keys){ [void]$command.Parameters.AddWithValue('@'+$key,$values[$key]) }
    try { return $command.ExecuteScalar() } finally { $command.Dispose() }
}
try {
    $connection.Open()
    if ((Invoke-DemoScalar 'SELECT DB_NAME()' @{}) -ne 'BookingCareDB') { throw 'Unexpected database.' }
    $transaction=$connection.BeginTransaction([Data.IsolationLevel]::Serializable)
    $roleId=Invoke-DemoScalar "SELECT Id FROM Roles WHERE Name='Doctor'" @{}
    if (-not $roleId) { throw 'Doctor role missing. No role changes allowed.' }
    $result=@()
    foreach($entry in $manifest) {
        $normalized=$entry.email.ToUpperInvariant()
        $existing=Invoke-DemoScalar 'SELECT Id FROM Users WHERE NormalizedEmail=@email' @{email=$normalized}
        if ($existing) {
            $existingDoctor=Invoke-DemoScalar 'SELECT d.Id FROM Doctors d JOIN Users u ON u.Id=d.UserId WHERE u.Id=@id AND u.FullName=@name AND u.IsDeleted=0 AND d.IsDeleted=0' @{id=$existing;name=$entry.name}
            if (-not $existingDoctor) { throw 'Existing email conflicts with demo manifest. No overwrite performed.' }
            $result += [PSCustomObject]@{DoctorId=$existingDoctor;Name=$entry.name;Specialty=$entry.specialty;Created=$false}
            continue
        }
        $specialtyId=Invoke-DemoScalar 'SELECT Id FROM Specialties WHERE Slug=@slug AND Name=@name AND IsActive=1 AND IsDeleted=0' @{slug=$entry.slug;name=$entry.specialty}
        $specialtyCreated=$false
        if (-not $specialtyId) {
            $specialtyId=Invoke-DemoScalar 'INSERT INTO Specialties(Name,Slug,Description,IsActive,IsDeleted,CreatedAt) OUTPUT INSERTED.Id VALUES(@name,@slug,NULL,1,0,SYSUTCDATETIME())' @{name=$entry.specialty;slug=$entry.slug}
            $specialtyCreated=$true
        }
        $avatar='/uploads/avatars/'+$entry.avatarFile
        $userId=Invoke-DemoScalar 'INSERT INTO Users(FullName,Email,NormalizedEmail,PasswordHash,AvatarUrl,IsActive,IsEmailVerified,FailedLoginAttempts,IsDeleted,CreatedAt) OUTPUT INSERTED.Id VALUES(@name,@email,@normalized,@hash,@avatar,1,0,0,0,SYSUTCDATETIME())' @{name=$entry.name;email=$entry.email;normalized=$normalized;hash=(New-DemoPasswordHash);avatar=$avatar}
        [void](Invoke-DemoScalar 'INSERT INTO UserRoles(UserId,RoleId,AssignedAt) VALUES(@user,@role,SYSUTCDATETIME())' @{user=$userId;role=$roleId})
        $bio='DEMO / STOCK PHOTO: This is a fictional sample profile created with user permission. The name, specialty and sample fee do not describe the person pictured. Not a real healthcare provider.'
        $doctorId=Invoke-DemoScalar 'INSERT INTO Doctors(UserId,Qualification,ExperienceYears,Biography,ConsultationFee,IsActive,IsDeleted,CreatedAt) OUTPUT INSERTED.Id VALUES(@user,@qualification,0,@bio,@fee,1,0,SYSUTCDATETIME())' @{user=$userId;qualification='DEMO - Sample profile';bio=$bio;fee=[decimal]$entry.fee}
        [void](Invoke-DemoScalar 'INSERT INTO DoctorSpecialties(DoctorId,SpecialtyId,IsPrimary,IsActive,AssignedAt) VALUES(@doctor,@specialty,1,1,SYSUTCDATETIME())' @{doctor=$doctorId;specialty=$specialtyId})
        $audit=@{sample=$true;operatorSeed=$true;userId=$userId;doctorId=$doctorId;specialtyId=$specialtyId;specialtyCreated=$specialtyCreated;photoSource=('https://www.pexels.com/photo/'+$entry.photoId+'/')} | ConvertTo-Json -Compress
        [void](Invoke-DemoScalar "INSERT INTO AuditLogs(Action,EntityName,EntityId,NewValues,IsSuccess,CorrelationId,CreatedAt) VALUES('DemoDoctor.Created','Doctor',@id,@json,1,'operator-demo-doctors-20261212',SYSUTCDATETIME())" @{id=[string]$doctorId;json=$audit})
        $result += [PSCustomObject]@{DoctorId=$doctorId;Name=$entry.name;Specialty=$entry.specialty;Created=$true}
    }
    $transaction.Commit(); $transaction=$null
    $result | Format-Table -AutoSize
} catch {
    if ($transaction) { try { $transaction.Rollback() } catch {} }
    throw
} finally { $connection.Dispose() }
