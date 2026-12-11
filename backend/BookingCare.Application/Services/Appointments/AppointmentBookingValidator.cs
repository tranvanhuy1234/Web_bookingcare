using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Appointments;
public sealed class AppointmentBookingValidator(IPatientRepository patients, IDoctorRepository doctors, ISpecialtyRepository specialties,
    ITimeSlotRepository slots, IAppointmentRepository appointments, ScheduleClock clock)
{
    public async Task<(BookingPatient Patient, Doctor Doctor, TimeSlot Slot)> ValidateAsync(int patientId,int doctorId,int specialtyId,int slotId,decimal? expectedFee,int? exclude,CancellationToken ct)
    {
        var p=await patients.GetBookingProfileAsync(patientId,ct); AppointmentRules.Patient(p,clock.Now.Date);
        var d=await doctors.GetManagementAsync(doctorId,ct:ct);
        if(d is null || !await doctors.IsPublicEligibleAsync(doctorId,ct)) throw new ConflictException("Bác sĩ không đủ điều kiện.","DOCTOR_NOT_ELIGIBLE");
        var specialty=await specialties.GetForManagementAsync(specialtyId,ct:ct);
        var links=await doctors.GetLinksAsync(doctorId,ct:ct);
        if(specialty is null || !specialty.IsActive || specialty.IsDeleted || !links.Any(l=>l.SpecialtyId==specialtyId&&l.IsActive))
            throw new ConflictException("Chuyên khoa không còn hợp lệ.","SPECIALTY_NOT_AVAILABLE");
        var t=await slots.GetWithScheduleAsync(slotId,cancellationToken:ct);
        if(t is null || t.DoctorSchedule.DoctorId!=doctorId || !t.DoctorSchedule.IsActive || t.IsBlocked ||
            t.EndTime.Ticks-t.StartTime.Ticks!=TimeSpan.TicksPerMinute*30 || t.StartTime.Minute%30!=0 || t.StartTime.Ticks%TimeSpan.TicksPerMinute!=0 ||
            !clock.IsFuture(t.DoctorSchedule.WorkDate,t.StartTime))
            throw new ConflictException("Khung giờ không còn trống hoặc không hợp lệ.","TIME_SLOT_NOT_AVAILABLE");
        clock.WorkDate(t.DoctorSchedule.WorkDate);
        if(await appointments.IsSlotOccupiedAsync(slotId,exclude,ct)) throw new ConflictException("Khung giờ đã có người đặt.","TIME_SLOT_NOT_AVAILABLE");
        if(await appointments.HasOverlappingAppointmentAsync(patientId,t.DoctorSchedule.WorkDate,t.StartTime,t.EndTime,exclude,ct))
            throw new ConflictException("Bạn đã có lịch khám trùng giờ.","PATIENT_APPOINTMENT_OVERLAP");
        if(expectedFee.HasValue && expectedFee!=d.ConsultationFee)
            throw new AppointmentConflictException("Giá khám đã thay đổi. Vui lòng xác nhận lại.","CONSULTATION_FEE_CHANGED",
                new Dictionary<string,object>{["currentConsultationFee"]=d.ConsultationFee});
        return(p!,d,t);
    }
}
