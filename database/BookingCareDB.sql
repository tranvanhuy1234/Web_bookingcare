IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE TABLE [Roles] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(50) NOT NULL,
        [Description] nvarchar(255) NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(255) NOT NULL,
        [NormalizedEmail] nvarchar(255) NOT NULL,
        [PasswordHash] nvarchar(512) NOT NULL,
        [PhoneNumber] nvarchar(20) NULL,
        [AvatarUrl] nvarchar(500) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [IsEmailVerified] bit NOT NULL DEFAULT CAST(0 AS bit),
        [FailedLoginAttempts] int NOT NULL DEFAULT 0,
        [LockoutEnd] datetime2 NULL,
        [LastLoginAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Users_FailedLoginAttempts] CHECK ([FailedLoginAttempts] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE TABLE [PasswordResetTokens] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [UsedAt] datetime2 NULL,
        [RevokedAt] datetime2 NULL,
        CONSTRAINT [PK_PasswordResetTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PasswordResetTokens_Expiration] CHECK ([ExpiresAt] > [CreatedAt]),
        CONSTRAINT [FK_PasswordResetTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [RevokedAt] datetime2 NULL,
        [ReplacedByTokenId] bigint NULL,
        [TokenFamilyId] uniqueidentifier NOT NULL,
        [IpAddress] nvarchar(45) NULL,
        [UserAgent] nvarchar(500) NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RefreshTokens_Expiration] CHECK ([ExpiresAt] > [CreatedAt]),
        CONSTRAINT [FK_RefreshTokens_RefreshTokens_ReplacedByTokenId] FOREIGN KEY ([ReplacedByTokenId]) REFERENCES [RefreshTokens] ([Id]),
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE TABLE [UserRoles] (
        [UserId] int NOT NULL,
        [RoleId] int NOT NULL,
        [AssignedAt] datetime2 NOT NULL,
        [AssignedByUserId] int NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_UserRoles_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]),
        CONSTRAINT [FK_UserRoles_Users_AssignedByUserId] FOREIGN KEY ([AssignedByUserId]) REFERENCES [Users] ([Id]),
        CONSTRAINT [FK_UserRoles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'Name') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] ON;
    EXEC(N'INSERT INTO [Roles] ([Id], [Description], [Name])
    VALUES (1, N''Quản trị viên'', N''Admin''),
    (2, N''Bác sĩ'', N''Doctor''),
    (3, N''Bệnh nhân'', N''Patient'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'Name') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PasswordResetTokens_TokenHash] ON [PasswordResetTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PasswordResetTokens_UserId] ON [PasswordResetTokens] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_ReplacedByTokenId] ON [RefreshTokens] ([ReplacedByTokenId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId_ExpiresAt] ON [RefreshTokens] ([UserId], [ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Roles_Name] ON [Roles] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserRoles_AssignedByUserId] ON [UserRoles] ([AssignedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserRoles_RoleId] ON [UserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_NormalizedEmail] ON [Users] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150023_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208150023_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    CREATE TABLE [Doctors] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [LicenseNumber] nvarchar(100) NULL,
        [Qualification] nvarchar(100) NULL,
        [ExperienceYears] int NOT NULL DEFAULT 0,
        [Biography] nvarchar(max) NULL,
        [ConsultationFee] decimal(18,2) NOT NULL,
        [Gender] int NULL,
        [DateOfBirth] date NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_Doctors] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Doctors_ConsultationFee] CHECK ([ConsultationFee] >= 0),
        CONSTRAINT [CK_Doctors_ExperienceYears] CHECK ([ExperienceYears] >= 0),
        CONSTRAINT [CK_Doctors_Gender] CHECK ([Gender] IS NULL OR [Gender] BETWEEN 0 AND 2),
        CONSTRAINT [FK_Doctors_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    CREATE TABLE [Patients] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [DateOfBirth] date NULL,
        [Gender] int NULL,
        [Address] nvarchar(500) NULL,
        [EmergencyContactName] nvarchar(100) NULL,
        [EmergencyContactPhone] nvarchar(20) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Patients] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Patients_Gender] CHECK ([Gender] IS NULL OR [Gender] BETWEEN 0 AND 2),
        CONSTRAINT [FK_Patients_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    CREATE TABLE [Specialties] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Slug] nvarchar(150) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [ImageUrl] nvarchar(500) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_Specialties] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    CREATE TABLE [DoctorSpecialties] (
        [DoctorId] int NOT NULL,
        [SpecialtyId] int NOT NULL,
        [IsPrimary] bit NOT NULL DEFAULT CAST(0 AS bit),
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [AssignedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_DoctorSpecialties] PRIMARY KEY ([DoctorId], [SpecialtyId]),
        CONSTRAINT [FK_DoctorSpecialties_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]),
        CONSTRAINT [FK_DoctorSpecialties_Specialties_SpecialtyId] FOREIGN KEY ([SpecialtyId]) REFERENCES [Specialties] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Doctors_LicenseNumber] ON [Doctors] ([LicenseNumber]) WHERE [LicenseNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Doctors_UserId] ON [Doctors] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DoctorSpecialties_DoctorId] ON [DoctorSpecialties] ([DoctorId]) WHERE [IsPrimary] = 1 AND [IsActive] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    CREATE INDEX [IX_DoctorSpecialties_SpecialtyId] ON [DoctorSpecialties] ([SpecialtyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Patients_UserId] ON [Patients] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Specialties_Name] ON [Specialties] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Specialties_Slug] ON [Specialties] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150049_AddMedicalProfiles'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208150049_AddMedicalProfiles', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150108_AddDoctorSchedules'
)
BEGIN
    CREATE TABLE [DoctorSchedules] (
        [Id] int NOT NULL IDENTITY,
        [DoctorId] int NOT NULL,
        [WorkDate] date NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [Note] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_DoctorSchedules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DoctorSchedules_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150108_AddDoctorSchedules'
)
BEGIN
    CREATE TABLE [TimeSlots] (
        [Id] int NOT NULL IDENTITY,
        [DoctorScheduleId] int NOT NULL,
        [StartTime] time(0) NOT NULL,
        [EndTime] time(0) NOT NULL,
        [IsBlocked] bit NOT NULL DEFAULT CAST(0 AS bit),
        [BlockReason] nvarchar(255) NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_TimeSlots] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TimeSlots_Duration] CHECK (DATEDIFF(SECOND, [StartTime], [EndTime]) = 1800),
        CONSTRAINT [CK_TimeSlots_StartAlignment] CHECK (DATEPART(MINUTE, [StartTime]) IN (0, 30) AND DATEPART(SECOND, [StartTime]) = 0),
        CONSTRAINT [CK_TimeSlots_TimeRange] CHECK ([EndTime] > [StartTime]),
        CONSTRAINT [FK_TimeSlots_DoctorSchedules_DoctorScheduleId] FOREIGN KEY ([DoctorScheduleId]) REFERENCES [DoctorSchedules] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150108_AddDoctorSchedules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DoctorSchedules_DoctorId_WorkDate] ON [DoctorSchedules] ([DoctorId], [WorkDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150108_AddDoctorSchedules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TimeSlots_DoctorScheduleId_StartTime] ON [TimeSlots] ([DoctorScheduleId], [StartTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150108_AddDoctorSchedules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208150108_AddDoctorSchedules', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    CREATE TABLE [Appointments] (
        [Id] int NOT NULL IDENTITY,
        [AppointmentCode] nvarchar(30) NOT NULL,
        [PatientId] int NOT NULL,
        [DoctorId] int NOT NULL,
        [SpecialtyId] int NOT NULL,
        [TimeSlotId] int NOT NULL,
        [Status] int NOT NULL DEFAULT 0,
        [Reason] nvarchar(1000) NULL,
        [ConsultationFee] decimal(18,2) NOT NULL,
        [CancellationReason] nvarchar(500) NULL,
        [RescheduledFromId] int NULL,
        [ConfirmedAt] datetime2 NULL,
        [CancelledAt] datetime2 NULL,
        [CompletedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Appointments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Appointments_ConsultationFee] CHECK ([ConsultationFee] >= 0),
        CONSTRAINT [CK_Appointments_Status] CHECK ([Status] BETWEEN 0 AND 6),
        CONSTRAINT [FK_Appointments_Appointments_RescheduledFromId] FOREIGN KEY ([RescheduledFromId]) REFERENCES [Appointments] ([Id]),
        CONSTRAINT [FK_Appointments_DoctorSpecialties_DoctorId_SpecialtyId] FOREIGN KEY ([DoctorId], [SpecialtyId]) REFERENCES [DoctorSpecialties] ([DoctorId], [SpecialtyId]),
        CONSTRAINT [FK_Appointments_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]),
        CONSTRAINT [FK_Appointments_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]),
        CONSTRAINT [FK_Appointments_Specialties_SpecialtyId] FOREIGN KEY ([SpecialtyId]) REFERENCES [Specialties] ([Id]),
        CONSTRAINT [FK_Appointments_TimeSlots_TimeSlotId] FOREIGN KEY ([TimeSlotId]) REFERENCES [TimeSlots] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    CREATE TABLE [AppointmentStatusHistories] (
        [Id] bigint NOT NULL IDENTITY,
        [AppointmentId] int NOT NULL,
        [OldStatus] int NULL,
        [NewStatus] int NOT NULL,
        [ChangedByUserId] int NULL,
        [ChangedAt] datetime2 NOT NULL,
        [Note] nvarchar(1000) NULL,
        CONSTRAINT [PK_AppointmentStatusHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AppointmentStatusHistories_NewStatus] CHECK ([NewStatus] BETWEEN 0 AND 6),
        CONSTRAINT [CK_AppointmentStatusHistories_OldStatus] CHECK ([OldStatus] IS NULL OR [OldStatus] BETWEEN 0 AND 6),
        CONSTRAINT [FK_AppointmentStatusHistories_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]),
        CONSTRAINT [FK_AppointmentStatusHistories_Users_ChangedByUserId] FOREIGN KEY ([ChangedByUserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Appointments_AppointmentCode] ON [Appointments] ([AppointmentCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_DoctorId_SpecialtyId] ON [Appointments] ([DoctorId], [SpecialtyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_DoctorId_Status] ON [Appointments] ([DoctorId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_PatientId_Status] ON [Appointments] ([PatientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Appointments_RescheduledFromId] ON [Appointments] ([RescheduledFromId]) WHERE [RescheduledFromId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    CREATE INDEX [IX_Appointments_SpecialtyId] ON [Appointments] ([SpecialtyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Appointments_TimeSlotId] ON [Appointments] ([TimeSlotId]) WHERE [Status] IN (0, 1, 2, 5)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    CREATE INDEX [IX_AppointmentStatusHistories_AppointmentId_ChangedAt] ON [AppointmentStatusHistories] ([AppointmentId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    CREATE INDEX [IX_AppointmentStatusHistories_ChangedByUserId] ON [AppointmentStatusHistories] ([ChangedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150133_AddAppointments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208150133_AddAppointments', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150149_AddNotifications'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Type] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Content] nvarchar(1000) NOT NULL,
        [AppointmentId] int NULL,
        [ReferenceType] nvarchar(50) NULL,
        [ReferenceId] nvarchar(100) NULL,
        [IsRead] bit NOT NULL DEFAULT CAST(0 AS bit),
        [ReadAt] datetime2 NULL,
        [ScheduledAt] datetime2 NULL,
        [PublishedAt] datetime2 NULL,
        [EmailStatus] int NOT NULL,
        [EmailSentAt] datetime2 NULL,
        [RetryCount] int NOT NULL DEFAULT 0,
        [DeduplicationKey] nvarchar(200) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Notifications_EmailStatus] CHECK ([EmailStatus] BETWEEN 0 AND 3),
        CONSTRAINT [CK_Notifications_RetryCount] CHECK ([RetryCount] >= 0),
        CONSTRAINT [CK_Notifications_Type] CHECK ([Type] BETWEEN 0 AND 9),
        CONSTRAINT [FK_Notifications_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]),
        CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150149_AddNotifications'
)
BEGIN
    CREATE INDEX [IX_Notifications_AppointmentId] ON [Notifications] ([AppointmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150149_AddNotifications'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Notifications_DeduplicationKey] ON [Notifications] ([DeduplicationKey]) WHERE [DeduplicationKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150149_AddNotifications'
)
BEGIN
    CREATE INDEX [IX_Notifications_UserId_IsRead_CreatedAt] ON [Notifications] ([UserId], [IsRead], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150149_AddNotifications'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208150149_AddNotifications', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150209_AddReviews'
)
BEGIN
    CREATE TABLE [Reviews] (
        [Id] int NOT NULL IDENTITY,
        [AppointmentId] int NOT NULL,
        [Rating] int NOT NULL,
        [Comment] nvarchar(2000) NULL,
        [DoctorReply] nvarchar(2000) NULL,
        [RepliedAt] datetime2 NULL,
        [ModerationStatus] int NOT NULL,
        [ModeratedByUserId] int NULL,
        [ModeratedAt] datetime2 NULL,
        [ModerationReason] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Reviews_ModerationStatus] CHECK ([ModerationStatus] BETWEEN 0 AND 3),
        CONSTRAINT [CK_Reviews_Rating] CHECK ([Rating] BETWEEN 1 AND 5),
        CONSTRAINT [FK_Reviews_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]),
        CONSTRAINT [FK_Reviews_Users_ModeratedByUserId] FOREIGN KEY ([ModeratedByUserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150209_AddReviews'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Reviews_AppointmentId] ON [Reviews] ([AppointmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150209_AddReviews'
)
BEGIN
    CREATE INDEX [IX_Reviews_ModeratedByUserId] ON [Reviews] ([ModeratedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150209_AddReviews'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208150209_AddReviews', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    CREATE TABLE [Conversations] (
        [Id] bigint NOT NULL IDENTITY,
        [Type] int NOT NULL,
        [AppointmentId] int NULL,
        [CreatedByUserId] int NOT NULL,
        [Title] nvarchar(200) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL,
        [LastMessageAt] datetime2 NULL,
        CONSTRAINT [PK_Conversations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Conversations_AppointmentRequired] CHECK ([Type] <> 1 OR [AppointmentId] IS NOT NULL),
        CONSTRAINT [CK_Conversations_Type] CHECK ([Type] BETWEEN 0 AND 2),
        CONSTRAINT [FK_Conversations_Appointments_AppointmentId] FOREIGN KEY ([AppointmentId]) REFERENCES [Appointments] ([Id]),
        CONSTRAINT [FK_Conversations_Users_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    CREATE TABLE [ConversationMembers] (
        [ConversationId] bigint NOT NULL,
        [UserId] int NOT NULL,
        [JoinedAt] datetime2 NOT NULL,
        [LeftAt] datetime2 NULL,
        [LastReadMessageId] bigint NULL,
        [IsMuted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [IsArchived] bit NOT NULL DEFAULT CAST(0 AS bit),
        CONSTRAINT [PK_ConversationMembers] PRIMARY KEY ([ConversationId], [UserId]),
        CONSTRAINT [CK_ConversationMembers_LeftAt] CHECK ([LeftAt] IS NULL OR [LeftAt] >= [JoinedAt]),
        CONSTRAINT [FK_ConversationMembers_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([Id]),
        CONSTRAINT [FK_ConversationMembers_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    CREATE TABLE [Messages] (
        [Id] bigint NOT NULL IDENTITY,
        [ConversationId] bigint NOT NULL,
        [SenderId] int NOT NULL,
        [ClientMessageId] uniqueidentifier NOT NULL,
        [MessageType] int NOT NULL,
        [Content] nvarchar(max) NULL,
        [AttachmentUrl] nvarchar(1000) NULL,
        [AttachmentName] nvarchar(255) NULL,
        [AttachmentSize] bigint NULL,
        [AttachmentContentType] nvarchar(100) NULL,
        [ReplyToMessageId] bigint NULL,
        [CreatedAt] datetime2 NOT NULL,
        [EditedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_Messages] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Messages_ConversationId_Id] UNIQUE ([ConversationId], [Id]),
        CONSTRAINT [CK_Messages_Attachment] CHECK ([MessageType] NOT IN (1, 2) OR ([AttachmentUrl] IS NOT NULL AND LEN(LTRIM(RTRIM([AttachmentUrl]))) > 0 AND [AttachmentName] IS NOT NULL AND LEN(LTRIM(RTRIM([AttachmentName]))) > 0 AND [AttachmentSize] IS NOT NULL AND [AttachmentSize] >= 0 AND [AttachmentContentType] IS NOT NULL AND LEN(LTRIM(RTRIM([AttachmentContentType]))) > 0)),
        CONSTRAINT [CK_Messages_AttachmentSize] CHECK ([AttachmentSize] IS NULL OR [AttachmentSize] >= 0),
        CONSTRAINT [CK_Messages_MessageType] CHECK ([MessageType] BETWEEN 0 AND 3),
        CONSTRAINT [CK_Messages_TextContent] CHECK ([MessageType] <> 0 OR ([Content] IS NOT NULL AND LEN(LTRIM(RTRIM([Content]))) > 0)),
        CONSTRAINT [FK_Messages_ConversationMembers_ConversationId_SenderId] FOREIGN KEY ([ConversationId], [SenderId]) REFERENCES [ConversationMembers] ([ConversationId], [UserId]),
        CONSTRAINT [FK_Messages_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([Id]),
        CONSTRAINT [FK_Messages_Messages_ConversationId_ReplyToMessageId] FOREIGN KEY ([ConversationId], [ReplyToMessageId]) REFERENCES [Messages] ([ConversationId], [Id]),
        CONSTRAINT [FK_Messages_Users_SenderId] FOREIGN KEY ([SenderId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    CREATE INDEX [IX_ConversationMembers_ConversationId_LastReadMessageId] ON [ConversationMembers] ([ConversationId], [LastReadMessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    CREATE INDEX [IX_ConversationMembers_UserId] ON [ConversationMembers] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Conversations_AppointmentId] ON [Conversations] ([AppointmentId]) WHERE [Type] = 1 AND [AppointmentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    CREATE INDEX [IX_Conversations_CreatedByUserId] ON [Conversations] ([CreatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    CREATE INDEX [IX_Messages_ConversationId_ReplyToMessageId] ON [Messages] ([ConversationId], [ReplyToMessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    CREATE INDEX [IX_Messages_ConversationId_SenderId] ON [Messages] ([ConversationId], [SenderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Messages_SenderId_ClientMessageId] ON [Messages] ([SenderId], [ClientMessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    ALTER TABLE [ConversationMembers] ADD CONSTRAINT [FK_ConversationMembers_Messages_ConversationId_LastReadMessageId] FOREIGN KEY ([ConversationId], [LastReadMessageId]) REFERENCES [Messages] ([ConversationId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150230_AddChat'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208150230_AddChat', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150254_AddAuditLogs'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] int NULL,
        [Action] nvarchar(100) NOT NULL,
        [EntityName] nvarchar(100) NULL,
        [EntityId] nvarchar(100) NULL,
        [OldValues] nvarchar(max) NULL,
        [NewValues] nvarchar(max) NULL,
        [IpAddress] nvarchar(45) NULL,
        [UserAgent] nvarchar(500) NULL,
        [RequestPath] nvarchar(500) NULL,
        [HttpMethod] nvarchar(10) NULL,
        [StatusCode] int NULL,
        [IsSuccess] bit NOT NULL,
        [CorrelationId] nvarchar(100) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AuditLogs_NewValuesJson] CHECK ([NewValues] IS NULL OR ISJSON([NewValues]) = 1),
        CONSTRAINT [CK_AuditLogs_OldValuesJson] CHECK ([OldValues] IS NULL OR ISJSON([OldValues]) = 1),
        CONSTRAINT [FK_AuditLogs_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150254_AddAuditLogs'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_EntityName_EntityId] ON [AuditLogs] ([EntityName], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150254_AddAuditLogs'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_UserId_CreatedAt] ON [AuditLogs] ([UserId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150254_AddAuditLogs'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208150254_AddAuditLogs', N'10.0.15');
END;

COMMIT;
GO

