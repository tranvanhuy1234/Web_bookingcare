# One explicitly authorized operator case; existing DB only, no migration/reset/deletion.
# Preserves populated patient fields and all security/role/password fields.
param([switch]$Apply)
$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$taskJournalPath=Join-Path $taskRoot 'docs/BookingLiveVerification.json'
$taskJournal=Get-Content -Raw -Encoding UTF8 $taskJournalPath | ConvertFrom-Json
if($taskJournal.appointmentAttempted -or $taskJournal.scheduleAttempted){throw 'A business write attempt is already recorded. Reconcile by reads; do not repeat.'}
$taskToday=[TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTime]::UtcNow,'SE Asia Standard Time').Date
if([DateTime]'2026-12-14' -lt $taskToday){throw 'Approved date has passed.'}
if(-not $Apply){[pscustomobject]@{UserId=16;PatientId=10;DoctorId=1;WorkDate='2026-12-14';Time='09:00-09:30';Fee=200000;OnlyMissingFields=@('DateOfBirth=2000-01-01 (test)','Gender=2 (test)')};return}
$taskJournal.scheduleAttempted=$true
$taskJournal | Add-Member -Force -NotePropertyName dataPreparationSource -NotePropertyValue 'Explicitly authorized SQL operator setup; Appointment will be created through authenticated API.'
$taskJournal | ConvertTo-Json -Depth 8 | Set-Content -Encoding UTF8 -LiteralPath $taskJournalPath
$taskConnection=New-Object Data.SqlClient.SqlConnection 'Server=localhost;Database=BookingCareDB;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=10'
try{
 $taskConnection.Open()
 $taskCommand=$taskConnection.CreateCommand()
 $taskCommand.CommandText=@'
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN TRANSACTION;
IF DB_NAME()<>N'BookingCareDB' THROW 51000,'Unexpected database.',1;
IF NOT EXISTS(SELECT 1 FROM Patients p WITH(UPDLOCK,HOLDLOCK) JOIN Users u ON u.Id=p.UserId WHERE p.Id=10 AND p.UserId=16 AND u.IsActive=1 AND u.IsDeleted=0 AND p.IsActive=1) THROW 51000,'Approved patient missing/ineligible.',1;
IF NOT EXISTS(SELECT 1 FROM Doctors d WITH(UPDLOCK,HOLDLOCK) JOIN Users u ON u.Id=d.UserId WHERE d.Id=1 AND d.IsActive=1 AND d.IsDeleted=0 AND d.ConsultationFee=200000 AND u.IsActive=1 AND u.IsDeleted=0) THROW 51000,'Approved doctor changed.',1;
IF EXISTS(SELECT 1 FROM DoctorSchedules WITH(UPDLOCK,HOLDLOCK) WHERE DoctorId=1 AND WorkDate='2026-12-14') THROW 51000,'An existing schedule must not be overwritten.',1;
UPDATE Patients SET DateOfBirth=COALESCE(DateOfBirth,CONVERT(date,'2000-01-01')),Gender=COALESCE(Gender,2),UpdatedAt=SYSUTCDATETIME() WHERE Id=10 AND UserId=16 AND (DateOfBirth IS NULL OR Gender IS NULL);
DECLARE @profileRows int=@@ROWCOUNT;
INSERT INTO DoctorSchedules(DoctorId,WorkDate,IsActive,Note,CreatedAt) VALUES(1,'2026-12-14',1,N'Khung giờ kiểm chứng đặt lịch được người dùng cho phép',SYSUTCDATETIME());
DECLARE @scheduleId int=CONVERT(int,SCOPE_IDENTITY());
INSERT INTO TimeSlots(DoctorScheduleId,StartTime,EndTime,IsBlocked,CreatedAt) VALUES(@scheduleId,'09:00:00','09:30:00',0,SYSUTCDATETIME());
DECLARE @slotId int=CONVERT(int,SCOPE_IDENTITY());
COMMIT TRANSACTION;
SELECT @scheduleId AS ScheduleId,@slotId AS TimeSlotId,@profileRows AS ProfileRowsSupplemented;
'@
 $taskReader=$taskCommand.ExecuteReader()
 if(-not $taskReader.Read()){throw 'No setup receipt. Do not repeat without reconciliation.'}
 $taskResult=[pscustomobject]@{ScheduleId=[int]$taskReader['ScheduleId'];TimeSlotId=[int]$taskReader['TimeSlotId'];ProfileRowsSupplemented=[int]$taskReader['ProfileRowsSupplemented']}
 $taskReader.Close();$taskCommand.Dispose()
 $taskJournal | Add-Member -Force -NotePropertyName scheduleId -NotePropertyValue $taskResult.ScheduleId
 $taskJournal | Add-Member -Force -NotePropertyName timeSlotId -NotePropertyValue $taskResult.TimeSlotId
 $taskJournal | Add-Member -Force -NotePropertyName profileTestData -NotePropertyValue @{patientId=10;onlyMissingDateOfBirth='2000-01-01';onlyMissingGender=2;existingPhoneAndOtherFieldsPreserved=$true}
 $taskJournal | ConvertTo-Json -Depth 8 | Set-Content -Encoding UTF8 -LiteralPath $taskJournalPath
 $taskResult | ConvertTo-Json -Compress
}finally{$taskConnection.Dispose()}
