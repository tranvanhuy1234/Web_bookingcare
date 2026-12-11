namespace BookingCare.Domain.Enums;

public enum NotificationType
{
    AppointmentCreated = 0,
    AppointmentConfirmed = 1,
    AppointmentCancelled = 2,
    AppointmentRejected = 3,
    AppointmentReminder = 4,
    AppointmentRescheduled = 5,
    AppointmentCompleted = 6,
    NewMessage = 7,
    NewReview = 8,
    System = 9,
}
