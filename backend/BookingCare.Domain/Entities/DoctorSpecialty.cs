using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class DoctorSpecialty
{
    public int DoctorId { get; set; }
    public int SpecialtyId { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime AssignedAt { get; set; }
    public Doctor Doctor { get; set; } = null!;
    public Specialty Specialty { get; set; } = null!;
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
