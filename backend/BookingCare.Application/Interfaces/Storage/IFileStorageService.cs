using BookingCare.Application.Models.Storage;
namespace BookingCare.Application.Interfaces.Storage;
public interface IFileStorageService
{
    Task<FileUploadResult> UploadAsync(FileUploadRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(string url, FileCategory category, CancellationToken cancellationToken = default) => DeleteAsync(url, cancellationToken);
    Task DeleteAsync(string url, CancellationToken cancellationToken = default);
}

