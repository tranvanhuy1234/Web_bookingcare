using System.Data;
using System.Reflection;
using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Schedules;
using BookingCare.Application.Interfaces.Common;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Schedules;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
namespace BookingCare.Tests.UnitTests.Schedules;

// Strict dispatch fake: unexpected repository calls fail, no EF or SQL connections.
public class InterfaceFake : DispatchProxy
{
    public Dictionary<string, Func<object?[], object?>> Calls { get; } = new();
    protected override object? Invoke(MethodInfo? method, object?[]? args) =>
        Calls.TryGetValue(method!.Name, out var handler) ? handler(args ?? []) : throw new InvalidOperationException("Unexpected fake call: " + method.Name);
    public static T Create<T>(out InterfaceFake fake) where T : class { var instance = Create<T, InterfaceFake>(); fake = (InterfaceFake)(object)instance; return instance; }
}
public sealed class FixedClock : TimeProvider
{
    public DateTimeOffset Value { get; set; } = DateTimeOffset.Parse("2026-12-09T00:00:00Z");
    public override DateTimeOffset GetUtcNow() => Value;
}
public sealed class FakeWork : IUnitOfWork
{
    public bool HasActiveTransaction { get; private set; }
    public int Saves, Commits, Rollbacks;
    public Exception? SaveError;
    public Task BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default) { HasActiveTransaction = true; return Task.CompletedTask; }
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) { Saves++; if (SaveError is not null) throw SaveError; return Task.FromResult(1); }
    public Task CommitTransactionAsync(CancellationToken cancellationToken = default) { Commits++; HasActiveTransaction = false; return Task.CompletedTask; }
    public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) { Rollbacks++; HasActiveTransaction = false; return Task.CompletedTask; }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
public sealed class FakeErrors : ISchedulePersistenceErrors
{
    public Exception? Concurrency;
    public bool IsConcurrency(Exception error) => ReferenceEquals(error, Concurrency);
    public bool IsUnique(Exception error) => false;
    public bool IsForeignKey(Exception error) => false;
}
public sealed class ScheduleHarness
{
    public static readonly byte[] Version = [0,0,0,0,0,0,0,1];
    public static string Token => Convert.ToBase64String(Version);
    public FixedClock Time { get; } = new();
    public ScheduleOptions Options { get; } = new();
    public FakeWork Work { get; } = new();
    public FakeErrors Errors { get; } = new();
    public ScheduleClock Clock { get; }
    public ScheduleService Service { get; }
    public TimeSlotService SlotService { get; }
    public ScheduleAccess Access { get; }
    public bool Eligible = true, Exists, Pending, HasHistory;
    public List<int> Occupied { get; } = [];
    public List<DateOnly> ExistingDates { get; } = [];
    public List<DoctorSchedule> Added { get; } = [];
    public List<int> Deleted { get; } = [];
    public List<byte[]> OriginalVersions { get; } = [];
    public DoctorSchedule Schedule { get; }
    public Doctor Doctor { get; }
    public User User { get; }
    public ScheduleHarness()
    {
        Clock = new(Time, Options);
        User = new() { Id = 10, FullName = "Synthetic Doctor", IsActive = true,
            UserRoles = new List<UserRole> { new() { Role = new() { Name = "Doctor" } }, new() { Role = new() { Name = "Admin" } } } };
        Doctor = new() { Id = 20, UserId = 10, User = User, IsActive = true };
        Schedule = new() { Id = 30, DoctorId = 20, Doctor = Doctor, WorkDate = new(2026,12,10), RowVersion = Version.ToArray(),
            TimeSlots = new List<TimeSlot> { new() { Id = 40, DoctorScheduleId = 30, StartTime = new(8,0), EndTime = new(8,30), RowVersion = Version.ToArray() } } };
        var docs = InterfaceFake.Create<IDoctorRepository>(out var d);
        d.Calls["GetByUserIdAsync"] = _ => Task.FromResult<Doctor?>(Doctor);
        d.Calls["GetManagementAsync"] = _ => Task.FromResult<Doctor?>(Doctor);
        d.Calls["IsPublicEligibleAsync"] = _ => Task.FromResult(Eligible);
        d.Calls["GetLinksAsync"] = _ => Task.FromResult<IReadOnlyList<DoctorSpecialty>>([]);
        d.Calls["LockAsync"] = _ => Task.CompletedTask;
        var scheds = InterfaceFake.Create<IDoctorScheduleRepository>(out var s);
        s.Calls["GetWithTimeSlotsAsync"] = _ => Task.FromResult<DoctorSchedule?>(Schedule);
        s.Calls["ScheduleExistsAsync"] = _ => Task.FromResult(Exists);
        s.Calls["AvailableDatesAsync"] = _ => Task.FromResult<IReadOnlyList<AvailableDateDto>>([]);
        s.Calls["GetExistingDatesAsync"] = _ => Task.FromResult<IReadOnlyList<DateOnly>>(ExistingDates);
        s.Calls["HasPendingAppointmentsAsync"] = _ => Task.FromResult(Pending);
        s.Calls["LockAsync"] = _ => Task.CompletedTask;
        s.Calls["ExpectVersion"] = a => { OriginalVersions.Add((byte[])a[1]!); return null; };
        s.Calls["Update"] = _ => null;
        s.Calls["AddAsync"] = a => { Add((DoctorSchedule)a[0]!); return Task.CompletedTask; };
        s.Calls["AddRangeAsync"] = a => { foreach (var x in (IEnumerable<DoctorSchedule>)a[0]!) Add(x); return Task.CompletedTask; };
        var slots = InterfaceFake.Create<ITimeSlotRepository>(out var t);
        t.Calls["OccupiedIdsAsync"] = _ => Task.FromResult<IReadOnlyList<int>>(Occupied);
        t.Calls["HasAppointmentsAsync"] = _ => Task.FromResult(HasHistory);
        t.Calls["ExpectVersion"] = a => { OriginalVersions.Add((byte[])a[1]!); return null; };
        t.Calls["DeleteUnused"] = a => { Deleted.Add(((TimeSlot)a[0]!).Id); return null; };
        t.Calls["Update"] = _ => null;
        var users = InterfaceFake.Create<IUserRepository>(out var u);
        u.Calls["GetWithRolesAsync"] = _ => Task.FromResult<User?>(User);
        u.Calls["LockAdministrationAsync"] = _ => Task.CompletedTask;
        var security = InterfaceFake.Create<IAuthSecurityStore>(out var sec);
        sec.Calls["LockUserAsync"] = _ => Task.CompletedTask;
        var specialties = InterfaceFake.Create<ISpecialtyRepository>(out _);
        var current = InterfaceFake.Create<ICurrentUserService>(out var c);
        c.Calls["get_UserId"] = _ => (int?)10;
        var guard = new UserManagementGuard(users, security, current);
        Access = new(docs, scheds, slots, users, specialties, security, guard, Work, Errors, Clock, Time);
        ITimeSlotGenerator gen = new TimeSlotGenerator(Options);
        Service = new(scheds, slots, docs, gen, Access, Clock, Options);
        SlotService = new(scheds, slots, gen, Access, Clock);
    }
    private void Add(DoctorSchedule s) { s.Id = 30; s.Doctor = Doctor; Added.Add(s); }
    public static TimeRangeRequest[] Ranges(int start = 9, int end = 10) => [new(new(start,0), new(end,0))];
}
