namespace BookingCare.Application.Models.Storage;
// Stream belongs to the caller; storage must not dispose it.
public enum FileCategory { Avatar, Specialty }
public sealed record FileUploadRequest(Stream Content, string FileName, long Length, FileCategory Category = FileCategory.Avatar);
public sealed record FileUploadResult(string Url);

