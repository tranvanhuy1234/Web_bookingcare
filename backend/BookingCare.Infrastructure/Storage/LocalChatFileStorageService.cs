using System.Text.RegularExpressions;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using BookingCare.Infrastructure.Options;
namespace BookingCare.Infrastructure.Storage;
public sealed class LocalChatFileStorageService:IChatFileStorageService
{
    private readonly string root;
    public LocalChatFileStorageService(ChatOptions options,IHostEnvironment environment,IOptions<FileStorageOptions> publicStorage)
    {
        var content=Path.GetFullPath(environment.ContentRootPath);
        root=Path.GetFullPath(Path.Combine(content,options.PrivateStoragePath));
        var relative=Path.GetRelativePath(content,root);
        if(relative==".."||relative.StartsWith(".."+Path.DirectorySeparatorChar,StringComparison.Ordinal)||Path.IsPathRooted(relative)||
            relative.Split(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Any(p=>p.Equals("wwwroot",StringComparison.OrdinalIgnoreCase)||p.Equals("uploads",StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Chat storage must stay in a private directory under content root.");
        if(relative==".")throw new InvalidOperationException("Chat storage must be a dedicated private directory.");
        foreach(var directory in new[]{publicStorage.Value.AvatarDirectory,publicStorage.Value.SpecialtyDirectory,"wwwroot"})
        {
            var exposed=Path.GetFullPath(Path.Combine(content,directory));
            if(root.Equals(exposed,StringComparison.OrdinalIgnoreCase)||root.StartsWith(exposed+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||
                exposed.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Chat storage overlaps public storage.");
        }
        CheckLinks(root);
    }
    private static void CheckLinks(string path)
    {
        for(var current=new DirectoryInfo(Path.GetDirectoryName(path)!);current is not null;current=current.Parent)
            if(current.Exists&&(current.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Chat storage does not allow reparse points.");
        if((File.Exists(path)||Directory.Exists(path))&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Chat storage does not allow reparse points.");
    }
    private string Resolve(string reference)
    {
        if(!Regex.IsMatch(reference,@"^[1-9][0-9]{0,18}/[a-f0-9]{32}_[a-f0-9]{64}\.(png|txt|docx|xlsx)$",RegexOptions.CultureInvariant))
            throw new NotFoundException("Không tìm thấy tệp.","ATTACHMENT_NOT_FOUND");
        var path=Path.GetFullPath(Path.Combine(root,reference.Replace('/',Path.DirectorySeparatorChar)));
        if(!path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Invalid storage reference.");
        CheckLinks(path);return path;
    }
    public async Task<StoredChatFile> SaveAsync(long conversationId,ValidatedChatFile file,CancellationToken ct=default)
    {
        if(conversationId<=0)throw new ArgumentOutOfRangeException(nameof(conversationId));
        var reference=conversationId.ToString(System.Globalization.CultureInfo.InvariantCulture)+"/"+Guid.NewGuid().ToString("N")+"_"+file.Hash+file.Extension;
        var path=Resolve(reference);Directory.CreateDirectory(Path.GetDirectoryName(path)!);CheckLinks(path);
        var created=false;
        try
        {
            await using var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true);
            created=true;await output.WriteAsync(file.Content,ct);
        }
        catch {if(created){try{CheckLinks(path);File.Delete(path);}catch{}}throw;}
        return new(reference,file.Name,file.ContentType,file.Content.LongLength,file.Type,file.Hash);
    }
    public Task<Stream> OpenReadAsync(string reference,CancellationToken ct=default)
    {
        ct.ThrowIfCancellationRequested();var path=Resolve(reference);
        try
        {
            Stream stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,81920,true);
            try{CheckLinks(path);return Task.FromResult(stream);}catch{stream.Dispose();throw;}
        }
        catch(FileNotFoundException){throw new NotFoundException("Không tìm thấy tệp.","ATTACHMENT_NOT_FOUND");}
        catch(DirectoryNotFoundException){throw new NotFoundException("Không tìm thấy tệp.","ATTACHMENT_NOT_FOUND");}
    }
    public Task<bool> ExistsAsync(string reference,CancellationToken ct=default){ct.ThrowIfCancellationRequested();return Task.FromResult(File.Exists(Resolve(reference)));}
    public Task DeleteAsync(string reference,CancellationToken ct=default){ct.ThrowIfCancellationRequested();File.Delete(Resolve(reference));return Task.CompletedTask;}
}
