using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BookingCare.Tests.IntegrationTests.Data;

[Collection("SqlServer")]
public sealed class SqlServerConstraintTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private AppDbContext _db = null!;
    private IDbContextTransaction? _transaction;
    private TestScenario _data = null!;

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(SqlServerFixture.EnvironmentKey))) return;
        _db = fixture.CreateContext();
        _transaction = await _db.Database.BeginTransactionAsync();
        _data = await TestScenario.CreateAsync(_db);
    }

    public async Task DisposeAsync()
    {
        if (_transaction is not null) await _transaction.DisposeAsync();
        if (_db is not null) await _db.DisposeAsync();
    }

    public static TheoryData<string, string, string> RejectedWrites => new()
    {
        { "DuplicateNormalizedEmail", "INSERT INTO Users (FullName, Email, NormalizedEmail, PasswordHash, CreatedAt) SELECT FullName,Email,NormalizedEmail,PasswordHash,CreatedAt FROM Users WHERE Id={0}", "IX_Users_NormalizedEmail" },
        { "DuplicateRole", "INSERT INTO Roles (Name) VALUES (N'Admin')", "IX_Roles_Name" },
        { "DuplicateUserRole", "INSERT INTO UserRoles (UserId,RoleId,AssignedAt) VALUES ({0},2,SYSUTCDATETIME())", "PK_UserRoles" },
        { "DuplicateDoctorUser", "INSERT INTO Doctors (UserId,ConsultationFee,CreatedAt) VALUES ({0},0,SYSUTCDATETIME())", "IX_Doctors_UserId" },
        { "DuplicatePatientUser", "INSERT INTO Patients (UserId,CreatedAt) SELECT UserId,SYSUTCDATETIME() FROM Patients WHERE Id={3}", "IX_Patients_UserId" },
        { "DuplicateRefreshHash", "INSERT INTO RefreshTokens (UserId,TokenHash,ExpiresAt,CreatedAt,TokenFamilyId) SELECT UserId,TokenHash,ExpiresAt,CreatedAt,TokenFamilyId FROM RefreshTokens WHERE UserId={0}", "IX_RefreshTokens_TokenHash" },
        { "DuplicateResetHash", "INSERT INTO PasswordResetTokens (UserId,TokenHash,ExpiresAt,CreatedAt) SELECT UserId,TokenHash,ExpiresAt,CreatedAt FROM PasswordResetTokens WHERE UserId={0}", "IX_PasswordResetTokens_TokenHash" },
        { "InvalidRefreshExpiry", "UPDATE RefreshTokens SET ExpiresAt=CreatedAt WHERE UserId={0}", "CK_RefreshTokens_Expiration" },
        { "InvalidResetExpiry", "UPDATE PasswordResetTokens SET ExpiresAt=DATEADD(SECOND,-1,CreatedAt) WHERE UserId={0}", "CK_PasswordResetTokens_Expiration" },
        { "NegativeFailedAttempts", "UPDATE Users SET FailedLoginAttempts=-1 WHERE Id={0}", "CK_Users_FailedLoginAttempts" },
        { "DuplicateDoctorSpecialty", "INSERT INTO DoctorSpecialties (DoctorId,SpecialtyId,AssignedAt) VALUES ({1},{2},SYSUTCDATETIME())", "PK_DoctorSpecialties" },
        { "TwoActivePrimarySpecialties", "INSERT INTO DoctorSpecialties (DoctorId,SpecialtyId,IsPrimary,IsActive,AssignedAt) VALUES ({1},{11},1,1,SYSUTCDATETIME())", "IX_DoctorSpecialties_DoctorId" },
        { "NegativeDoctorFee", "UPDATE Doctors SET ConsultationFee=-1 WHERE Id={1}", "CK_Doctors_ConsultationFee" },
        { "NegativeExperience", "UPDATE Doctors SET ExperienceYears=-1 WHERE Id={1}", "CK_Doctors_ExperienceYears" },
        { "InvalidGender", "UPDATE Doctors SET Gender=9 WHERE Id={1}", "CK_Doctors_Gender" },
        { "DuplicateScheduleDay", "INSERT INTO DoctorSchedules (DoctorId,WorkDate,CreatedAt) SELECT DoctorId,WorkDate,CreatedAt FROM DoctorSchedules WHERE Id={4}", "IX_DoctorSchedules_DoctorId_WorkDate" },
        { "DuplicateSlotStart", "INSERT INTO TimeSlots (DoctorScheduleId,StartTime,EndTime,CreatedAt) SELECT DoctorScheduleId,StartTime,EndTime,CreatedAt FROM TimeSlots WHERE Id={5}", "IX_TimeSlots_DoctorScheduleId_StartTime" },
        { "EndBeforeStart", "UPDATE TimeSlots SET EndTime='08:30:00' WHERE Id={5}", "CK_TimeSlots_" },
        { "DurationNot30Minutes", "UPDATE TimeSlots SET EndTime='09:45:00' WHERE Id={5}", "CK_TimeSlots_Duration" },
        { "StartMisaligned", "UPDATE TimeSlots SET StartTime='09:15:00',EndTime='09:45:00' WHERE Id={5}", "CK_TimeSlots_StartAlignment" },
        { "StartHasSeconds", "UPDATE TimeSlots SET StartTime='09:00:01',EndTime='09:30:01' WHERE Id={5}", "CK_TimeSlots_StartAlignment" },
        { "CrossesMidnight", "UPDATE TimeSlots SET StartTime='23:30:00',EndTime='00:00:00' WHERE Id={5}", "CK_TimeSlots_" },
        { "DuplicateAppointmentCode", "INSERT INTO Appointments (AppointmentCode,PatientId,DoctorId,SpecialtyId,TimeSlotId,Status,ConsultationFee,CreatedAt) SELECT AppointmentCode,PatientId,DoctorId,SpecialtyId,TimeSlotId,3,ConsultationFee,CreatedAt FROM Appointments WHERE Id={6}", "IX_Appointments_AppointmentCode" },
        { "InvalidAppointmentStatus", "UPDATE Appointments SET Status=7 WHERE Id={6}", "CK_Appointments_Status" },
        { "NegativeAppointmentFee", "UPDATE Appointments SET ConsultationFee=-1 WHERE Id={6}", "CK_Appointments_ConsultationFee" },
        { "DoctorSpecialtyMustExist", "UPDATE Appointments SET SpecialtyId={11} WHERE Id={6}", "FK_Appointments_DoctorSpecialties" },
        { "InvalidHistoryNewStatus", "INSERT INTO AppointmentStatusHistories (AppointmentId,NewStatus,ChangedAt) VALUES ({6},7,SYSUTCDATETIME())", "CK_AppointmentStatusHistories_NewStatus" },
        { "InvalidHistoryOldStatus", "INSERT INTO AppointmentStatusHistories (AppointmentId,OldStatus,NewStatus,ChangedAt) VALUES ({6},-1,0,SYSUTCDATETIME())", "CK_AppointmentStatusHistories_OldStatus" },
        { "RatingZero", "UPDATE Reviews SET Rating=0 WHERE AppointmentId={6}", "CK_Reviews_Rating" },
        { "RatingSix", "UPDATE Reviews SET Rating=6 WHERE AppointmentId={6}", "CK_Reviews_Rating" },
        { "DuplicateReview", "INSERT INTO Reviews (AppointmentId,Rating,ModerationStatus,CreatedAt) VALUES ({6},5,0,SYSUTCDATETIME())", "IX_Reviews_AppointmentId" },
        { "DeletedReviewStillUnique", "UPDATE Reviews SET IsDeleted=1 WHERE AppointmentId={6}; INSERT INTO Reviews (AppointmentId,Rating,ModerationStatus,CreatedAt) VALUES ({6},5,0,SYSUTCDATETIME())", "IX_Reviews_AppointmentId" },
        { "InvalidReviewModeration", "UPDATE Reviews SET ModerationStatus=4 WHERE AppointmentId={6}", "CK_Reviews_ModerationStatus" },
        { "DuplicateMember", "INSERT INTO ConversationMembers (ConversationId,UserId,JoinedAt) VALUES ({7},{0},SYSUTCDATETIME())", "PK_ConversationMembers" },
        { "DuplicateAppointmentConversation", "INSERT INTO Conversations (Type,AppointmentId,CreatedByUserId,CreatedAt) VALUES (1,{6},{0},SYSUTCDATETIME())", "IX_Conversations_AppointmentId" },
        { "AppointmentConversationRequiresAppointment", "INSERT INTO Conversations (Type,CreatedByUserId,CreatedAt) VALUES (1,{0},SYSUTCDATETIME())", "CK_Conversations_AppointmentRequired" },
        { "DuplicateClientMessage", "INSERT INTO Messages (ConversationId,SenderId,ClientMessageId,MessageType,Content,CreatedAt) SELECT ConversationId,SenderId,ClientMessageId,MessageType,Content,CreatedAt FROM Messages WHERE Id={8}", "IX_Messages_SenderId_ClientMessageId" },
        { "SenderMustBeMember", "UPDATE Messages SET SenderId={12} WHERE Id={8}", "FK_Messages_ConversationMembers" },
        { "ReplyMustBeSameConversation", "UPDATE Messages SET ReplyToMessageId={10} WHERE Id={8}", "FK_Messages_Messages" },
        { "ReadMustBeSameConversation", "UPDATE ConversationMembers SET LastReadMessageId={10} WHERE ConversationId={7} AND UserId={0}", "FK_ConversationMembers_Messages" },
        { "LeftBeforeJoined", "UPDATE ConversationMembers SET LeftAt=DATEADD(SECOND,-1,JoinedAt) WHERE ConversationId={7} AND UserId={0}", "CK_ConversationMembers_LeftAt" },
        { "EmptyText", "UPDATE Messages SET Content=N'   ' WHERE Id={8}", "CK_Messages_TextContent" },
        { "FileRequiresAttachment", "UPDATE Messages SET MessageType=2 WHERE Id={8}", "CK_Messages_Attachment" },
        { "NegativeAttachmentSize", "UPDATE Messages SET AttachmentSize=-1 WHERE Id={8}", "CK_Messages_AttachmentSize" },
        { "InvalidMessageType", "UPDATE Messages SET MessageType=4 WHERE Id={8}", "CK_Messages_MessageType" },
        { "InvalidNotificationType", "INSERT INTO Notifications (UserId,Type,Title,Content,EmailStatus,CreatedAt) VALUES ({0},10,N'Test',N'Test',0,SYSUTCDATETIME())", "CK_Notifications_Type" },
        { "InvalidEmailStatus", "INSERT INTO Notifications (UserId,Type,Title,Content,EmailStatus,CreatedAt) VALUES ({0},9,N'Test',N'Test',4,SYSUTCDATETIME())", "CK_Notifications_EmailStatus" },
        { "NegativeRetry", "INSERT INTO Notifications (UserId,Type,Title,Content,EmailStatus,RetryCount,CreatedAt) VALUES ({0},9,N'Test',N'Test',0,-1,SYSUTCDATETIME())", "CK_Notifications_RetryCount" },
        { "DuplicateNotificationKey", "INSERT INTO Notifications (UserId,Type,Title,Content,EmailStatus,DeduplicationKey,CreatedAt) VALUES ({0},9,N'Test',N'Test',0,N'dedup-test',SYSUTCDATETIME()),({0},9,N'Test',N'Test',0,N'dedup-test',SYSUTCDATETIME())", "IX_Notifications_DeduplicationKey" },
        { "InvalidAuditJson", "INSERT INTO AuditLogs (Action,OldValues,IsSuccess,CreatedAt) VALUES (N'Test',N'not-json',1,SYSUTCDATETIME())", "CK_AuditLogs_OldValuesJson" },
        { "DeleteDoctorWithHistory", "DELETE FROM Doctors WHERE Id={1}", "FK_" },
        { "DeleteAppointmentWithHistory", "DELETE FROM Appointments WHERE Id={6}", "FK_" },
    };

    [SqlServerTheory]
    [MemberData(nameof(RejectedWrites))]
    public async Task SqlServerRejectsInvalidWrites(string rule, string sql, string expectedConstraint)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() =>
            _db.Database.ExecuteSqlRawAsync(sql, _data.SqlParameters));
        Assert.True(exception.Number is 2601 or 2627 or 547, rule + ": " + exception.Message);
        Assert.Contains(expectedConstraint, exception.Message);
    }

    [SqlServerTheory]
    [InlineData(AppointmentStatus.Pending)]
    [InlineData(AppointmentStatus.Confirmed)]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.NoShow)]
    public async Task OccupyingStatusesPreventNewPendingAppointment(AppointmentStatus existingStatus)
    {
        var existing = await _db.Appointments.FindAsync(_data.AppointmentId);
        existing!.Status = existingStatus;
        await _db.SaveChangesAsync();
        _db.Appointments.Add(_data.NewAppointment());
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
        var sql = Assert.IsType<SqlException>(error.InnerException);
        Assert.True(sql.Number is 2601 or 2627);
        Assert.Contains("IX_Appointments_TimeSlotId", sql.Message);
    }

    [SqlServerTheory]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.Rejected)]
    [InlineData(AppointmentStatus.Rescheduled)]
    public async Task ReleasedStatusesAllowNewAppointment(AppointmentStatus existingStatus)
    {
        var existing = await _db.Appointments.FindAsync(_data.AppointmentId);
        existing!.Status = existingStatus;
        await _db.SaveChangesAsync();
        var next = _data.NewAppointment();
        _db.Appointments.Add(next);
        await _db.SaveChangesAsync();
        Assert.True(next.Id > 0);
    }

    [SqlServerFact]
    public async Task RescheduledAppointmentHasAtMostOneDirectReplacement()
    {
        var first = _data.NewAppointment(AppointmentStatus.Cancelled);
        first.RescheduledFromId = _data.AppointmentId;
        _db.Add(first);
        await _db.SaveChangesAsync();
        // Dùng SQL trực tiếp để kiểm tra DB, tránh EF tự fixup quan hệ one-to-one.
        var error = await Assert.ThrowsAsync<SqlException>(() => _db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO Appointments (AppointmentCode,PatientId,DoctorId,SpecialtyId,TimeSlotId,Status,ConsultationFee,CreatedAt,RescheduledFromId) VALUES ({Guid.NewGuid().ToString("N")[..30]},{_data.PatientId},{_data.DoctorId},{_data.SpecialtyId},{_data.SlotId},3,0,SYSUTCDATETIME(),{_data.AppointmentId})"""));
        Assert.Contains("IX_Appointments_RescheduledFromId", error.Message);
    }

    [SqlServerFact]
    public async Task NullableUniqueValuesAndInactivePrimarySpecialtyAreAllowed()
    {
        _db.Doctors.Add(new Doctor { UserId = _data.OutsiderId, ConsultationFee = 0, LicenseNumber = null });
        _db.DoctorSpecialties.Add(new DoctorSpecialty
        {
            DoctorId = _data.DoctorId, SpecialtyId = _data.OtherSpecialtyId,
            IsPrimary = true, IsActive = false, AssignedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        Assert.Equal(2, await _db.Doctors.CountAsync());
    }

    [SqlServerTheory]
    [InlineData("Appointment")]
    [InlineData("DoctorSchedule")]
    [InlineData("TimeSlot")]
    public async Task RowVersionChangesAfterUpdate(string entityName)
    {
        object entity = entityName switch
        {
            "Appointment" => (await _db.Appointments.FindAsync(_data.AppointmentId))!,
            "DoctorSchedule" => (await _db.DoctorSchedules.FindAsync(_data.ScheduleId))!,
            _ => (await _db.TimeSlots.FindAsync(_data.SlotId))!
        };
        var entry = _db.Entry(entity);
        var before = ((byte[])entry.Property("RowVersion").CurrentValue!).ToArray();
        var propertyName = entityName == "Appointment" ? "Reason" : entityName == "TimeSlot" ? "BlockReason" : "Note";
        entry.Property(propertyName).CurrentValue = "Synthetic update";
        await _db.SaveChangesAsync();
        Assert.False(before.SequenceEqual((byte[])entry.Property("RowVersion").CurrentValue!));
    }

    [SqlServerTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TimestampInterceptorUsesUtcAndPreservesCreatedAt(bool asynchronous)
    {
        var user = new User
        {
            FullName = "Timestamp test", Email = "timestamp@example.invalid",
            NormalizedEmail = Guid.NewGuid().ToString("N"),
            PasswordHash = "synthetic-hash", CreatedAt = DateTime.UnixEpoch
        };
        var before = DateTime.UtcNow;
        _db.Add(user);
        if (asynchronous) await _db.SaveChangesAsync(); else _db.SaveChanges();
        Assert.Equal(DateTimeKind.Utc, user.CreatedAt.Kind);
        Assert.InRange(user.CreatedAt, before, DateTime.UtcNow);
        var createdAt = user.CreatedAt;
        user.FullName = "Changed";
        user.CreatedAt = DateTime.UnixEpoch;
        if (asynchronous) await _db.SaveChangesAsync(); else _db.SaveChanges();
        await _db.Entry(user).ReloadAsync();
        Assert.Equal(createdAt.Ticks, user.CreatedAt.Ticks);
        Assert.NotNull(user.UpdatedAt);
        Assert.InRange(user.UpdatedAt!.Value, before, DateTime.UtcNow);
    }

    [SqlServerFact]
    public async Task SoftDeletedPrincipalsDoNotHideHistoricalAppointments()
    {
        (await _db.Users.FindAsync(_data.UserId))!.IsDeleted = true;
        (await _db.Doctors.FindAsync(_data.DoctorId))!.IsDeleted = true;
        (await _db.Specialties.FindAsync(_data.SpecialtyId))!.IsDeleted = true;
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        var appointment = await _db.Appointments.Include(x => x.Doctor).ThenInclude(x => x.User)
            .Include(x => x.Specialty).SingleAsync(x => x.Id == _data.AppointmentId);
        Assert.True(appointment.Doctor.IsDeleted);
        Assert.True(appointment.Specialty.IsDeleted);
    }

    [SqlServerFact]
    public async Task TwoContextsDetectStaleAppointmentRowVersion()
    {
        await _transaction!.CommitAsync();
        await using var first = fixture.CreateContext();
        await using var second = fixture.CreateContext();
        var a = await first.Appointments.SingleAsync(x => x.Id == _data.AppointmentId);
        var b = await second.Appointments.SingleAsync(x => x.Id == _data.AppointmentId);
        a.Reason = "First writer";
        b.Reason = "Stale writer";
        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [SqlServerFact]
    public async Task SimultaneousInsertsCannotOccupySameTimeSlot()
    {
        await _transaction!.CommitAsync();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<bool> InsertAsync()
        {
            await using var db = fixture.CreateContext();
            db.Appointments.Add(_data.NewAppointment());
            await gate.Task;
            try { await db.SaveChangesAsync(); return true; }
            catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 } sql)
            {
                Assert.Contains("IX_Appointments_TimeSlotId", sql.Message);
                return false;
            }
        }
        var first = InsertAsync();
        var second = InsertAsync();
        gate.SetResult();
        var results = await Task.WhenAll(first, second);
        Assert.Single(results, success => success);
        await using var verify = fixture.CreateContext();
        Assert.Equal(1, await verify.Appointments.CountAsync(x => x.TimeSlotId == _data.SlotId && x.Status == AppointmentStatus.Pending));
    }
}
