using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Common;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Validators.Auth;
using BookingCare.Domain.Entities;

namespace BookingCare.Application.Services.Auth;

public sealed class AuthService(IUserRepository users, IRoleRepository roles, IPatientRepository patients,
    IUnitOfWork unit, IAuthSecurityStore store, IPasswordHasher passwords, ITokenService tokens,
    ICurrentUserService current, AuthSettings settings, TimeProvider clock,
    RegisterRequestValidator registerValidator, LoginRequestValidator loginValidator, IAuditLogWriter? audit=null) : IAuthService
{
    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        registerValidator.Validate(request);
        var normalized = AuthValidation.NormalizeEmail(request.Email);
        if (await users.EmailExistsAsync(normalized, cancellationToken: cancellationToken)) throw new ConflictException();
        var role = await roles.GetByNameAsync(RoleNames.Patient, cancellationToken) ?? throw new InvalidOperationException("Patient role missing.");
        var user = new User { FullName = request.FullName.Trim(), Email = request.Email.Trim(), NormalizedEmail = normalized,
            PhoneNumber = request.PhoneNumber, IsActive = true, IsEmailVerified = false };
        user.PasswordHash = passwords.Hash(user, request.Password);
        await users.AddAsync(user, cancellationToken);
        await users.AddRoleAsync(new UserRole { User = user, RoleId = role.Id, AssignedAt = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        await patients.AddAsync(new Patient { User = user, IsActive = true }, cancellationToken);
        audit?.Describe(user,AuditActions.Registered);
        try { await unit.SaveChangesAsync(cancellationToken); }
        catch (Exception error) when (store.IsUniqueConflict(error)) { throw new PersistenceConflictException(error); }
        return new RegisterResponse(user.Id, user.Email, user.IsEmailVerified, false);
    }

    public async Task<TokenResult> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default)
    {
        loginValidator.Validate(request);
        var hint = await users.GetByNormalizedEmailAsync(AuthValidation.NormalizeEmail(request.Email), includeDeleted: true, cancellationToken: cancellationToken);
        if (hint is null) { passwords.VerifyDummy(request.Password); throw new UnauthorizedException(); }
        await unit.BeginTransactionAsync(cancellationToken: cancellationToken);
        await store.LockUserAsync(hint.Id, cancellationToken);
        var user = await users.GetWithRolesAsync(hint.Id, includeDeleted: true, tracking: true, cancellationToken: cancellationToken) ?? throw new UnauthorizedException();
        var now = clock.GetUtcNow().UtcDateTime;
        var check = passwords.Verify(user, request.Password);
        if (!user.IsActive || user.IsDeleted || user.LockoutEnd > now) throw new UnauthorizedException();
        if (user.LockoutEnd is not null) { user.LockoutEnd = null; user.FailedLoginAttempts = 0; }
        if (check == PasswordCheck.Failed)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= settings.MaximumFailedLoginAttempts) { user.LockoutEnd = now.AddMinutes(settings.LockoutMinutes); audit?.Describe(user,AuditActions.AccountLockout); }
            await unit.SaveChangesAsync(cancellationToken);
            await unit.CommitTransactionAsync(cancellationToken);
            throw new UnauthorizedException();
        }
        if (check == PasswordCheck.RehashNeeded) user.PasswordHash = passwords.Hash(user, request.Password);
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = now;
        audit?.Stage(new(AuditActions.LoginSucceeded,"Authentication",user.Id.ToString(),ActorUserId:user.Id));
        var result = await tokens.CreateSessionAsync(user, ipAddress, userAgent, cancellationToken);
        await unit.CommitTransactionAsync(cancellationToken);
        return result;
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var user = await users.GetWithRolesAsync(current.UserId ?? throw new UnauthorizedException(), cancellationToken: cancellationToken);
        return AuthUser.Eligible(user, clock.GetUtcNow().UtcDateTime) ? AuthUser.Dto(user!) : throw new UnauthorizedException();
    }

    public async Task BootstrapAdminAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        registerValidator.Validate(new RegisterRequest("Quản trị viên", email, null, password, password));
        var normalized = AuthValidation.NormalizeEmail(email);
        if (await users.EmailExistsAsync(normalized, cancellationToken: cancellationToken)) throw new ConflictException("Không nâng quyền tài khoản đã tồn tại.");
        var role = await roles.GetByNameAsync(RoleNames.Admin, cancellationToken) ?? throw new InvalidOperationException("Admin role missing.");
        var user = new User { Email = email.Trim(), NormalizedEmail = normalized, FullName = "Quản trị viên", IsActive = true, IsEmailVerified = false };
        user.PasswordHash = passwords.Hash(user, password);
        await users.AddAsync(user, cancellationToken);
        await users.AddRoleAsync(new UserRole { User = user, RoleId = role.Id, AssignedAt = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        await unit.SaveChangesAsync(cancellationToken);
    }
}
