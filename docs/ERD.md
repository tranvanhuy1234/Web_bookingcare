# ERD BookingCare

19 bảng nghiệp vụ; __EFMigrationsHistory là bảng kỹ thuật không vẽ ở đây. Mọi FK NoAction. Quan hệ User/Doctor và User/Patient là optional ở User, FK hồ sơ là required.

```mermaid
erDiagram
    Users {
        int Id PK
        nvarchar NormalizedEmail
    }
    Roles {
        int Id PK
    }
    UserRoles {
        int UserId PK,FK
        int RoleId PK,FK
        int AssignedByUserId FK
    }
    RefreshTokens {
        bigint Id PK
        int UserId FK
        bigint ReplacedByTokenId FK
    }
    PasswordResetTokens {
        bigint Id PK
        int UserId FK
    }
    Specialties {
        int Id PK
    }
    Doctors {
        int Id PK
        int UserId FK
    }
    DoctorSpecialties {
        int DoctorId PK,FK
        int SpecialtyId PK,FK
    }
    Patients {
        int Id PK
        int UserId FK
    }
    DoctorSchedules {
        int Id PK
        int DoctorId FK
        rowversion RowVersion
    }
    TimeSlots {
        int Id PK
        int DoctorScheduleId FK
        rowversion RowVersion
    }
    Appointments {
        int Id PK
        nvarchar AppointmentCode
        int PatientId FK
        int DoctorId FK
        int SpecialtyId FK
        int TimeSlotId FK
        int Status
        int RescheduledFromId FK
        rowversion RowVersion
    }
    AppointmentStatusHistories {
        bigint Id PK
        int AppointmentId FK
        int ChangedByUserId FK
    }
    Notifications {
        bigint Id PK
        int UserId FK
        int Type
        int AppointmentId FK
    }
    Reviews {
        int Id PK
        int AppointmentId FK
        int ModeratedByUserId FK
    }
    Conversations {
        bigint Id PK
        int Type
        int AppointmentId FK
        int CreatedByUserId FK
    }
    ConversationMembers {
        bigint ConversationId PK,FK
        int UserId PK,FK
        bigint LastReadMessageId FK
    }
    Messages {
        bigint Id PK
        bigint ConversationId FK
        int SenderId FK
        uniqueidentifier ClientMessageId
        bigint ReplyToMessageId FK
    }
    AuditLogs {
        bigint Id PK
        int UserId FK
    }
    Users ||--o{ UserRoles : "UserId"
    Roles ||--o{ UserRoles : "RoleId"
    Users |o--o{ UserRoles : "AssignedByUserId"
    Users ||--o{ RefreshTokens : "UserId"
    RefreshTokens |o--o{ RefreshTokens : "ReplacedByTokenId"
    Users ||--o{ PasswordResetTokens : "UserId"
    Users ||--o| Doctors : "UserId"
    Users ||--o| Patients : "UserId"
    Doctors ||--o{ DoctorSpecialties : "DoctorId"
    Specialties ||--o{ DoctorSpecialties : "SpecialtyId"
    Doctors ||--o{ DoctorSchedules : "DoctorId"
    DoctorSchedules ||--o{ TimeSlots : "DoctorScheduleId"
    Patients ||--o{ Appointments : "PatientId"
    Doctors ||--o{ Appointments : "DoctorId"
    Specialties ||--o{ Appointments : "SpecialtyId"
    DoctorSpecialties ||--o{ Appointments : "DoctorId_SpecialtyId"
    TimeSlots ||--o{ Appointments : "TimeSlotId"
    Appointments |o--o| Appointments : "RescheduledFromId"
    Appointments ||--o{ AppointmentStatusHistories : "AppointmentId"
    Users |o--o{ AppointmentStatusHistories : "ChangedByUserId"
    Users ||--o{ Notifications : "UserId"
    Appointments |o--o{ Notifications : "AppointmentId"
    Appointments ||--o| Reviews : "AppointmentId"
    Users |o--o{ Reviews : "ModeratedByUserId"
    Appointments |o--o{ Conversations : "AppointmentId"
    Users ||--o{ Conversations : "CreatedByUserId"
    Conversations ||--o{ ConversationMembers : "ConversationId"
    Users ||--o{ ConversationMembers : "UserId"
    Messages |o--o{ ConversationMembers : "ConversationId_LastReadMessageId"
    Conversations ||--o{ Messages : "ConversationId"
    Users ||--o{ Messages : "SenderId"
    ConversationMembers ||--o{ Messages : "ConversationId_SenderId"
    Messages |o--o{ Messages : "ConversationId_ReplyToMessageId"
    Users |o--o{ AuditLogs : "UserId"
```

Composite PK: UserRoles(UserId,RoleId), DoctorSpecialties(DoctorId,SpecialtyId), ConversationMembers(ConversationId,UserId).

Composite FK quan trọng:

- Appointments(DoctorId,SpecialtyId) → DoctorSpecialties.
- Messages(ConversationId,SenderId) → ConversationMembers(ConversationId,UserId).
- Messages(ConversationId,ReplyToMessageId) → Messages(ConversationId,Id).
- ConversationMembers(ConversationId,LastReadMessageId) → Messages(ConversationId,Id).

Alternate key Messages(ConversationId,Id) hỗ trợ toàn vẹn cùng phòng và đồng thời làm index truy vấn. Filtered unique index giới hạn một phòng loại Appointment cho mỗi lịch hẹn; sơ đồ biểu diễn quan hệ tổng quát một–nhiều vì các loại phòng khác vẫn được thiết kế.
