using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Specialties;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Common;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Interfaces.Storage;
using BookingCare.Application.Mappings;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Models.Storage;
using BookingCare.Application.Services.Users;
using BookingCare.Application.Validators.Specialties;
using BookingCare.Domain.Entities;
using Microsoft.Extensions.Logging;
namespace BookingCare.Application.Services.Specialties;

public sealed class SpecialtyService(ISpecialtyRepository specialties, IUnitOfWork work, IFileStorageService files,
    ISlugGenerator slugs, UserManagementGuard guard, ILogger<SpecialtyService> logger) : ISpecialtyService
{
    private static NotFoundException Missing() => new("Không tìm thấy chuyên khoa.","SPECIALTY_NOT_FOUND");
    public Task<PagedResult<SpecialtyDto>> GetPublicSpecialtiesAsync(SpecialtyQueryParams query,CancellationToken ct=default)
    {
        SpecialtyValidator.Validate(query,false);
        return specialties.SearchPublicAsync(query,ct);
    }
    public async Task<SpecialtyDetailDto> GetBySlugAsync(string slug,CancellationToken ct=default)
    {
        if (slug.Length>150 || !System.Text.RegularExpressions.Regex.IsMatch(slug,"^[a-z0-9]+(-[a-z0-9]+)*$"))
            throw Missing();
        return await specialties.GetPublicDetailAsync(slug,ct) ?? throw Missing();
    }
    public async Task<PagedResult<AdminSpecialtyDto>> GetSpecialtiesAsync(SpecialtyQueryParams query,CancellationToken ct=default)
    {
        await guard.AdminAsync(ct);
        SpecialtyValidator.Validate(query,true);
        return await specialties.SearchAdminAsync(query,ct);
    }
    public async Task<AdminSpecialtyDetailDto> GetByIdAsync(int id,CancellationToken ct=default)
    {
        await guard.AdminAsync(ct);
        return await specialties.GetAdminDetailAsync(id,ct) ?? throw Missing();
    }
    private async Task SaveAsync(CancellationToken ct)
    {
        try { await work.SaveChangesAsync(ct); }
        catch (Exception error) when (specialties.UniqueConflictCode(error) is not null)
        {
            // UoW has aborted; never retry Save or reuse its tracker after failure.
            throw new ConflictException("Tên hoặc Slug đã được sử dụng.",specialties.UniqueConflictCode(error)!);
        }
    }
    private async Task CheckNameAsync(string name,int? id,CancellationToken ct)
    {
        if (await specialties.NameExistsAsync(name,id,ct))
            throw new ConflictException("Tên chuyên khoa đã tồn tại, kể cả bản ghi đã xóa.","SPECIALTY_NAME_ALREADY_EXISTS");
    }
    private async Task<Specialty> TargetAsync(int id,bool allowDeleted,CancellationToken ct)
    {
        var specialty=await specialties.GetForManagementAsync(id,true,ct) ?? throw Missing();
        if (specialty.IsDeleted && !allowDeleted)
            throw new ConflictException("Cần khôi phục chuyên khoa trước.","SPECIALTY_DELETED");
        return specialty;
    }
    public async Task<AdminSpecialtyDetailDto> CreateAsync(CreateSpecialtyRequest request,CancellationToken ct=default)
    {
        await guard.AdminAsync(ct);
        SpecialtyValidator.Validate(request);
        var baseSlug=slugs.Generate(request.Name);
        await work.BeginTransactionAsync(cancellationToken:ct);
        try
        {
            // Serializes catalog uniqueness decisions across all Phase 6 writers.
            await specialties.LockCatalogAsync(ct);
            await guard.AdminAsync(ct);
            await CheckNameAsync(request.Name.Trim(),null,ct);
            string? chosen=null;
            for (var attempt=1;attempt<=1000;attempt++)
            {
                var suffix=attempt==1 ? "" : "-"+attempt.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var candidate=baseSlug[..Math.Min(baseSlug.Length,150-suffix.Length)].TrimEnd('-')+suffix;
                if (!await specialties.SlugExistsAsync(candidate,cancellationToken:ct)) { chosen=candidate;break; }
            }
            if (chosen is null) throw new ConflictException("Không thể cấp Slug duy nhất. Hãy thử tên khác.","SPECIALTY_SLUG_ALREADY_EXISTS");
            var entity=new Specialty { Slug=chosen, IsActive=true };
            SpecialtyMappings.Apply(entity,request);
            await specialties.AddAsync(entity,ct);
            await SaveAsync(ct);
            await work.CommitTransactionAsync(ct);
            return (await specialties.GetAdminDetailAsync(entity.Id,ct))!;
        }
        catch { if(work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None);throw; }
    }
    public async Task<AdminSpecialtyDetailDto> UpdateAsync(int id,UpdateSpecialtyRequest request,CancellationToken ct=default)
    {
        await guard.AdminAsync(ct);
        SpecialtyValidator.Validate(request);
        await work.BeginTransactionAsync(cancellationToken:ct);
        try
        {
            // Lock order: catalog (name decisions) before specialty. Other operations take only specialty.
            await specialties.LockCatalogAsync(ct);
            await specialties.LockAsync(id,ct);
            await guard.AdminAsync(ct);
            var entity=await TargetAsync(id,false,ct);
            await CheckNameAsync(request.Name.Trim(),id,ct);
            SpecialtyMappings.Apply(entity,request);
            await SaveAsync(ct);
            await work.CommitTransactionAsync(ct);
            return (await specialties.GetAdminDetailAsync(id,ct))!;
        }
        catch { if(work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None);throw; }
    }
    public Task ActivateAsync(int id,CancellationToken ct=default)=>ChangeAsync(id,"activate",ct);
    public Task DeactivateAsync(int id,CancellationToken ct=default)=>ChangeAsync(id,"deactivate",ct);
    public Task SoftDeleteAsync(int id,CancellationToken ct=default)=>ChangeAsync(id,"delete",ct);
    public Task RestoreAsync(int id,CancellationToken ct=default)=>ChangeAsync(id,"restore",ct);
    private async Task ChangeAsync(int id,string action,CancellationToken ct)
    {
        await guard.AdminAsync(ct);
        await work.BeginTransactionAsync(cancellationToken:ct);
        try
        {
            await specialties.LockAsync(id,ct);
            await guard.AdminAsync(ct);
            var entity=await TargetAsync(id,action is "delete" or "restore",ct);
            if (action is "deactivate" or "delete")
            {
                if (await specialties.HasActiveDoctorsAsync(id,ct))
                    throw new ConflictException("Chuyên khoa còn bác sĩ đang hoạt động.","SPECIALTY_HAS_ACTIVE_DOCTORS");
                if (await specialties.HasPendingAppointmentsAsync(id,ct))
                    throw new ConflictException("Chuyên khoa còn lịch hẹn chờ xử lý.","SPECIALTY_HAS_PENDING_APPOINTMENTS");
                entity.IsActive=false;
                if (action=="delete" && !entity.IsDeleted) { entity.IsDeleted=true;entity.DeletedAt=DateTime.UtcNow; }
            }
            else if (action=="activate") entity.IsActive=true;
            else if (entity.IsDeleted) { entity.IsDeleted=false;entity.DeletedAt=null;entity.IsActive=false; }
            await SaveAsync(ct);
            await work.CommitTransactionAsync(ct);
        }
        catch { if(work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None);throw; }
    }
    public async Task<SpecialtyImageResponse> UploadImageAsync(int id,FileUploadRequest request,CancellationToken ct=default)
    {
        await guard.AdminAsync(ct);
        await work.BeginTransactionAsync(cancellationToken:ct);
        string? newUrl=null;
        var commitAttempted=false;
        try
        {
            await specialties.LockAsync(id,ct);
            await guard.AdminAsync(ct);
            var entity=await TargetAsync(id,false,ct);
            var old=entity.ImageUrl;
            newUrl=(await files.UploadAsync(request with { Category=FileCategory.Specialty },ct)).Url;
            entity.ImageUrl=newUrl;
            await SaveAsync(ct);
            commitAttempted=true;
            await work.CommitTransactionAsync(ct);
            await CleanupAsync(old);
            return new(newUrl);
        }
        catch (Exception error)
        {
            if(work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None);
            if(newUrl is not null && !commitAttempted && error.Data["UnitOfWork.CleanupFailure"] is null)
            {
                try { await files.DeleteAsync(newUrl,FileCategory.Specialty,CancellationToken.None); }
                catch { logger.LogWarning("Unreferenced specialty image cleanup failed."); }
            }
            else if(newUrl is not null) logger.LogWarning("Specialty image commit outcome requires reconciliation.");
            throw;
        }
    }
    public async Task RemoveImageAsync(int id,CancellationToken ct=default)
    {
        await guard.AdminAsync(ct);
        await work.BeginTransactionAsync(cancellationToken:ct);
        try
        {
            await specialties.LockAsync(id,ct);
            await guard.AdminAsync(ct);
            var entity=await TargetAsync(id,false,ct);
            var old=entity.ImageUrl;entity.ImageUrl=null;
            await SaveAsync(ct);
            await work.CommitTransactionAsync(ct);
            await CleanupAsync(old);
        }
        catch { if(work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None);throw; }
    }
    private async Task CleanupAsync(string? url)
    {
        if(url is null) return;
        try
        {
            if(!await specialties.ImageReferencedAsync(url,CancellationToken.None))
                await files.DeleteAsync(url,FileCategory.Specialty,CancellationToken.None);
        }
        catch { logger.LogWarning("Specialty image cleanup failed; reconciliation required."); }
    }
}

