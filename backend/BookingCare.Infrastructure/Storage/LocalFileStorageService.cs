using System.Text.RegularExpressions;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Storage;
using BookingCare.Application.Models.Storage;
using BookingCare.Infrastructure.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SkiaSharp;
namespace BookingCare.Infrastructure.Storage;

public sealed class LocalFileStorageService : IFileStorageService
{
    private sealed record Profile(string Directory, string PublicPath, long MaxBytes, string[] Extensions, int Width, int Height);
    private readonly Dictionary<FileCategory,Profile> profiles;
    private readonly long maximumInputPixels;
    public string DirectoryPath => DirectoryFor(FileCategory.Avatar);
    public string PublicBasePath => PublicPathFor(FileCategory.Avatar);
    public string DirectoryFor(FileCategory category) => profiles[category].Directory;
    public string PublicPathFor(FileCategory category) => profiles[category].PublicPath;
    public LocalFileStorageService(IOptions<FileStorageOptions> options,IHostEnvironment environment)
    {
        var s=options.Value;
        maximumInputPixels=s.MaximumInputPixels;
        if(maximumInputPixels is <=0 or >40000000) throw new InvalidOperationException("Invalid image pixel limit.");
        Profile Create(string directory,string publicPath,long maxBytes,string[] extensions,int width,int height,int maxWidth,int maxHeight)
        {
            if(maxBytes is <=0 or >5242880 || width<=0 || width>maxWidth || height<=0 || height>maxHeight ||
                !Regex.IsMatch(publicPath,@"^/[a-zA-Z0-9/_-]+$") || extensions.Length==0 ||
                extensions.Any(x=>!new[]{".jpg",".jpeg",".png",".webp"}.Contains(x)))
                throw new InvalidOperationException("Invalid image storage configuration.");
            var path=Path.GetFullPath(Path.Combine(environment.ContentRootPath,directory));
            var root=Path.GetFullPath(environment.ContentRootPath)+Path.DirectorySeparatorChar;
            if(!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Image directory must be within content root.");
            Directory.CreateDirectory(path);
            return new(path,publicPath.TrimEnd('/'),maxBytes,extensions,width,height);
        }
        profiles=new()
        {
            [FileCategory.Avatar]=Create(s.AvatarDirectory,s.PublicBasePath,s.MaxFileSizeBytes,s.AllowedExtensions,s.MaxAvatarWidth,s.MaxAvatarHeight,512,512),
            [FileCategory.Specialty]=Create(s.SpecialtyDirectory,s.SpecialtyPublicBasePath,s.SpecialtyMaxFileSizeBytes,s.SpecialtyAllowedExtensions,s.SpecialtyMaxWidth,s.SpecialtyMaxHeight,1200,800)
        };
        var avatar=profiles[FileCategory.Avatar];var specialty=profiles[FileCategory.Specialty];
        if(avatar.Directory.Equals(specialty.Directory,StringComparison.OrdinalIgnoreCase) ||
            avatar.PublicPath.StartsWith(specialty.PublicPath+"/",StringComparison.OrdinalIgnoreCase) ||
            specialty.PublicPath.StartsWith(avatar.PublicPath+"/",StringComparison.OrdinalIgnoreCase) ||
            avatar.PublicPath.Equals(specialty.PublicPath,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Image storage categories must be separate.");
    }
    public async Task<FileUploadResult> UploadAsync(FileUploadRequest request,CancellationToken cancellationToken=default)
    {
        if(!profiles.TryGetValue(request.Category,out var profile)) throw new InvalidOperationException("Unknown image category.");
        FileUploadException Error(int status,string message)
        {
            var code=request.Category==FileCategory.Avatar ? "INVALID_AVATAR_FILE" :
                status==413 ? "SPECIALTY_IMAGE_TOO_LARGE" : status==415 ? "UNSUPPORTED_IMAGE_FORMAT" : "INVALID_SPECIALTY_IMAGE";
            return new(status,message,code);
        }
        if(request.Length>profile.MaxBytes) throw Error(413,"Ảnh tối đa 5 MB.");
        if(request.Length<=0) throw Error(400,"File ảnh rỗng.");
        if(request.FileName.IndexOfAny(['/', '\\', ':'])>=0) throw Error(400,"Tên file không hợp lệ.");
        var ext=Path.GetExtension(request.FileName).ToLowerInvariant();
        if(!profile.Extensions.Contains(ext)) throw Error(415,"Chỉ nhận JPG, PNG hoặc WEBP.");
        using var buffer=new MemoryStream();
        var chunk=new byte[81920];int read;
        while((read=await request.Content.ReadAsync(chunk,cancellationToken))>0)
        {
            if(buffer.Length+read>profile.MaxBytes) throw Error(413,"Ảnh tối đa 5 MB.");
            await buffer.WriteAsync(chunk.AsMemory(0,read),cancellationToken);
        }
        using var data=SKData.CreateCopy(buffer.ToArray());
        using var codec=SKCodec.Create(data) ?? throw Error(415,"Không nhận dạng được ảnh.");
        var info=codec.Info;
        var expected=ext is ".jpg" or ".jpeg" ? SKEncodedImageFormat.Jpeg : ext==".png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Webp;
        if(codec.EncodedFormat!=expected) throw Error(415,"Định dạng thực tế không khớp phần mở rộng.");
        if((long)info.Width*info.Height>maximumInputPixels || info.Width>12000 || info.Height>12000)
            throw Error(400,"Ảnh có kích thước đầu vào quá lớn.");
        using var image=new SKBitmap(new SKImageInfo(info.Width,info.Height,SKColorType.Rgba8888,SKAlphaType.Premul));
        if(codec.GetPixels(image.Info,image.GetPixels())!=SKCodecResult.Success) throw Error(400,"Ảnh hỏng hoặc không hợp lệ.");
        var scale=Math.Min(1,Math.Min((double)profile.Width/info.Width,(double)profile.Height/info.Height));
        using var resized=image.Resize(new SKImageInfo(Math.Max(1,(int)(info.Width*scale)),Math.Max(1,(int)(info.Height*scale))),
            new SKSamplingOptions(SKFilterMode.Linear)) ?? throw Error(400,"Không thể xử lý ảnh.");
        // Only decoded pixels are re-encoded; no EXIF/GPS/XMP/ICC/animation is copied.
        using var encoded=resized.Encode(SKEncodedImageFormat.Png,100);
        var name=Guid.NewGuid().ToString("N")+".png";
        var path=Path.Combine(profile.Directory,name);
        try
        {
            await using var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true);
            await output.WriteAsync(encoded.ToArray(),cancellationToken);
        }
        catch { if(File.Exists(path)) File.Delete(path);throw; }
        return new(profile.PublicPath+"/"+name);
    }
    public Task DeleteAsync(string url,CancellationToken cancellationToken=default) => DeleteAsync(url,FileCategory.Avatar,cancellationToken);
    public Task DeleteAsync(string url,FileCategory category,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var profile=profiles[category];
        var prefix=profile.PublicPath+"/";
        if(!url.StartsWith(prefix,StringComparison.Ordinal)) return Task.CompletedTask;
        var name=url[prefix.Length..];
        if(!Regex.IsMatch(name,@"^[a-f0-9]{32}\.png$")) return Task.CompletedTask;
        var path=Path.Combine(profile.Directory,name);
        if(File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }
}

