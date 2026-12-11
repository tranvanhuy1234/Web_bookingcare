using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Services.Users;
using BookingCare.Application.Validators.Auth;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Profiles;

// Shared account provisioning/locking for the two profile use cases; authentication is not reimplemented.
public sealed class ProfileWorkflow(IUserRepository users,IRoleRepository roles,IAuthSecurityStore security,IUnitOfWork work,
    IPasswordHasher passwords,RegisterRequestValidator validator,UserManagementGuard guard)
{
    public int CurrentId=>guard.CurrentId;
    public Task AdminAsync(CancellationToken ct)=>guard.AdminAsync(ct);
    public async Task RequireRoleAsync(string role,CancellationToken ct)
    {
        var user=await guard.CurrentAsync(ct);
        if(!user.UserRoles.Any(r=>r.Role.Name==role))throw new ForbiddenException();
    }
    public async Task BeginAdminAsync(CancellationToken ct)
    {
        await guard.AdminAsync(ct);
        await work.BeginTransactionAsync(cancellationToken:ct);
        await users.LockAdministrationAsync(ct);
    }
    public async Task LockUsersAsync(int? target,CancellationToken ct)
    {
        foreach(var id in new[]{CurrentId,target??CurrentId}.Distinct().Order())await security.LockUserAsync(id,ct);
        await guard.AdminAsync(ct);
    }
    public async Task LockSelfAsync(CancellationToken ct)=>await security.LockUserAsync(CurrentId,ct);
    public async Task<User> UserAsync(int id,CancellationToken ct)
    {
        var user=await users.GetWithRolesAsync(id,true,true,ct)??throw new NotFoundException("Không tìm thấy User.","USER_NOT_FOUND");
        if(user.IsDeleted)throw new ConflictException("User đã bị xóa mềm.","USER_DELETED");
        return user;
    }
    public async Task<User> NewUserAsync(AccountProfileRequest a,CancellationToken ct)
    {
        validator.Validate(new RegisterRequest(a.FullName,a.Email,a.PhoneNumber,a.Password,a.ConfirmPassword));
        var normalized=AuthValidation.NormalizeEmail(a.Email);
        if(await users.EmailExistsAsync(normalized,cancellationToken:ct))throw new ConflictException("Email đã tồn tại.","EMAIL_ALREADY_EXISTS");
        var user=new User { FullName=a.FullName.Trim(),Email=a.Email.Trim(),NormalizedEmail=normalized,PhoneNumber=a.PhoneNumber,IsActive=true,IsEmailVerified=false };
        user.PasswordHash=passwords.Hash(user,a.Password);
        await users.AddAsync(user,ct);
        return user;
    }
    public async Task<bool> AddRoleAsync(User user,string name,CancellationToken ct)
    {
        if(user.UserRoles.Any(r=>r.Role.Name==name))return false;
        var role=await roles.GetByNameAsync(name,ct)??throw new InvalidOperationException("Required role missing.");
        await users.AddRoleAsync(new UserRole{User=user,RoleId=role.Id,AssignedAt=DateTime.UtcNow,AssignedByUserId=CurrentId},ct);
        if(user.Id>0)await security.RevokeUserSessionsAsync(user.Id,DateTime.UtcNow,ct);
        return true;
    }
    public async Task SaveAsync(CancellationToken ct)
    {
        try { await work.SaveChangesAsync(ct); }
        catch(Exception e) when(security.IsUniqueConflict(e)) { throw new ConflictException("Email hoặc hồ sơ đã tồn tại.","PROFILE_ALREADY_EXISTS"); }
    }
    public async Task FinishAsync(CancellationToken ct) { await SaveAsync(ct);await work.CommitTransactionAsync(ct); }
    public async Task AbortAsync() { if(work.HasActiveTransaction)await work.RollbackTransactionAsync(CancellationToken.None); }
}

