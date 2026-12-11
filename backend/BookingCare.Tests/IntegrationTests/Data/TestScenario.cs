using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Data;

internal sealed record TestScenario(
    int UserId, int DoctorId, int SpecialtyId, int PatientId, int ScheduleId, int SlotId,
    int AppointmentId, long ConversationId, long MessageId, long OtherConversationId,
    long OtherMessageId, int OtherSpecialtyId, int OutsiderId)
{
    public object[] SqlParameters =>
        [UserId, DoctorId, SpecialtyId, PatientId, ScheduleId, SlotId, AppointmentId,
         ConversationId, MessageId, OtherConversationId, OtherMessageId, OtherSpecialtyId, OutsiderId];

    public Appointment NewAppointment(AppointmentStatus status = AppointmentStatus.Pending) => new()
    {
        AppointmentCode = Guid.NewGuid().ToString("N")[..30],
        PatientId = PatientId, DoctorId = DoctorId, SpecialtyId = SpecialtyId,
        TimeSlotId = SlotId, Status = status, ConsultationFee = 100_000m
    };

    public static async Task<TestScenario> CreateAsync(AppDbContext db)
    {
        User NewUser() => new()
        {
            FullName = "Synthetic test user", Email = "test@example.invalid",
            NormalizedEmail = Guid.NewGuid().ToString("N").ToUpperInvariant() + "@EXAMPLE.INVALID",
            PasswordHash = "synthetic-not-a-real-password-hash"
        };
        var user = NewUser();
        var patientUser = NewUser();
        var outsider = NewUser();
        var specialty = new Specialty { Name = Guid.NewGuid().ToString("N"), Slug = Guid.NewGuid().ToString("N") };
        var otherSpecialty = new Specialty { Name = Guid.NewGuid().ToString("N"), Slug = Guid.NewGuid().ToString("N") };
        db.AddRange(user, patientUser, outsider, specialty, otherSpecialty);
        await db.SaveChangesAsync();

        var doctor = new Doctor { UserId = user.Id, ConsultationFee = 100_000m };
        var patient = new Patient { UserId = patientUser.Id };
        db.AddRange(doctor, patient);
        db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = 2, AssignedAt = DateTime.UtcNow });
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id, TokenHash = Guid.NewGuid().ToString("N"),
            ExpiresAt = DateTime.UtcNow.AddDays(1), TokenFamilyId = Guid.NewGuid()
        });
        db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id, TokenHash = Guid.NewGuid().ToString("N"), ExpiresAt = DateTime.UtcNow.AddDays(1)
        });
        await db.SaveChangesAsync();

        db.DoctorSpecialties.Add(new DoctorSpecialty
        {
            DoctorId = doctor.Id, SpecialtyId = specialty.Id, IsPrimary = true,
            AssignedAt = DateTime.UtcNow
        });
        var schedule = new DoctorSchedule { DoctorId = doctor.Id, WorkDate = new DateOnly(2030, 1, 1) };
        db.Add(schedule);
        await db.SaveChangesAsync();
        var slot = new TimeSlot
        {
            DoctorScheduleId = schedule.Id, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(9, 30)
        };
        db.Add(slot);
        await db.SaveChangesAsync();
        var appointment = new Appointment
        {
            AppointmentCode = Guid.NewGuid().ToString("N")[..30],
            DoctorId = doctor.Id, PatientId = patient.Id, SpecialtyId = specialty.Id,
            TimeSlotId = slot.Id, Status = AppointmentStatus.Cancelled, ConsultationFee = 100_000m
        };
        db.Add(appointment);
        await db.SaveChangesAsync();
        db.Reviews.Add(new Review { AppointmentId = appointment.Id, Rating = 5 });
        var conversation = new Conversation
        {
            CreatedByUserId = user.Id, Type = ConversationType.Appointment, AppointmentId = appointment.Id
        };
        var otherConversation = new Conversation { CreatedByUserId = user.Id, Type = ConversationType.Direct };
        db.AddRange(conversation, otherConversation);
        await db.SaveChangesAsync();
        db.ConversationMembers.AddRange(
            new ConversationMember { ConversationId = conversation.Id, UserId = user.Id, JoinedAt = DateTime.UtcNow },
            new ConversationMember { ConversationId = otherConversation.Id, UserId = user.Id, JoinedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        var message = new Message
        {
            ConversationId = conversation.Id, SenderId = user.Id,
            ClientMessageId = Guid.NewGuid(), Content = "Synthetic message", MessageType = MessageType.Text
        };
        var otherMessage = new Message
        {
            ConversationId = otherConversation.Id, SenderId = user.Id,
            ClientMessageId = Guid.NewGuid(), Content = "Synthetic message", MessageType = MessageType.Text
        };
        db.AddRange(message, otherMessage);
        await db.SaveChangesAsync();
        return new(user.Id, doctor.Id, specialty.Id, patient.Id, schedule.Id, slot.Id,
            appointment.Id, conversation.Id, message.Id, otherConversation.Id, otherMessage.Id,
            otherSpecialty.Id, outsider.Id);
    }
}
