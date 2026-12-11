namespace BookingCare.Infrastructure.Options;
public sealed class FileStorageOptions
{
    public string SpecialtyDirectory { get; set; } = "wwwroot/uploads/specialties";
    public string SpecialtyPublicBasePath { get; set; } = "/uploads/specialties";
    public long SpecialtyMaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;
    public string[] SpecialtyAllowedExtensions { get; set; } = [".jpg",".jpeg",".png",".webp"];
    public int SpecialtyMaxWidth { get; set; } = 1200;
    public int SpecialtyMaxHeight { get; set; } = 800;
    public string AvatarDirectory { get; set; } = "wwwroot/uploads/avatars";
    public string PublicBasePath { get; set; } = "/uploads/avatars";
    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;
    public string[] AllowedExtensions { get; set; } = [".jpg",".jpeg",".png",".webp"];
    public int MaxAvatarWidth { get; set; } = 512;
    public int MaxAvatarHeight { get; set; } = 512;
    public long MaximumInputPixels { get; set; } = 20_000_000;
}

