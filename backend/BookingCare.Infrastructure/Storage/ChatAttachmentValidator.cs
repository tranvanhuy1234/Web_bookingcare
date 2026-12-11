using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Options;
using BookingCare.Domain.Enums;
using SkiaSharp;
namespace BookingCare.Infrastructure.Storage;
public sealed class ChatAttachmentValidator(ChatOptions options):IChatAttachmentValidator
{
    private static FileUploadException Invalid(string message="Định dạng hoặc cấu trúc tệp không được hỗ trợ.")=>new(415,message,"INVALID_ATTACHMENT_TYPE");
    private static FileUploadException Large()=>new(413,"Tệp vượt dung lượng cho phép.","ATTACHMENT_TOO_LARGE");
    public async Task<ValidatedChatFile> ValidateAsync(ChatUpload upload,CancellationToken ct=default)
    {
        var name=upload.OriginalFileName;
        if(string.IsNullOrWhiteSpace(name)||name.Length>255||name.Any(char.IsControl)||name.IndexOfAny(['/','\\',':'])>=0)throw Invalid("Tên tệp không hợp lệ.");
        var ext=Path.GetExtension(name).ToLowerInvariant();var image=new[]{".jpg",".jpeg",".png",".webp"}.Contains(ext);
        var mime=ext switch{".txt"=>"text/plain",".docx"=>"application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xlsx"=>"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",".jpg" or ".jpeg"=>"image/jpeg",".png"=>"image/png",".webp"=>"image/webp",_=>throw Invalid("Chỉ nhận JPG/PNG/WEBP, TXT, DOCX hoặc XLSX đã kiểm tra. PDF chưa được hỗ trợ an toàn.")};
        if(!string.Equals(upload.DeclaredContentType,mime,StringComparison.OrdinalIgnoreCase))throw Invalid("MIME khai báo không khớp loại tệp.");
        var max=(long)(image?options.MaxImageSizeMB:options.MaxFileSizeMB)*1024*1024;
        if(upload.Length<=0)throw Invalid("Tệp rỗng.");if(upload.Length>max)throw Large();
        using var buffer=new MemoryStream();var chunk=new byte[81920];int read;
        while((read=await upload.Content.ReadAsync(chunk,ct))>0){if(buffer.Length+read>max)throw Large();await buffer.WriteAsync(chunk.AsMemory(0,read),ct);}
        if(buffer.Length==0||buffer.Length!=upload.Length)throw Invalid("Kích thước tệp không khớp dữ liệu thực.");
        var raw=buffer.ToArray();var hash=Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant();
        if(image)
        {
            using var data=SKData.CreateCopy(raw);using var codec=SKCodec.Create(data)??throw Invalid("Ảnh không hợp lệ.");
            var expected=ext is ".jpg" or ".jpeg"?SKEncodedImageFormat.Jpeg:ext==".png"?SKEncodedImageFormat.Png:SKEncodedImageFormat.Webp;
            if(codec.EncodedFormat!=expected||codec.FrameCount>1||codec.Info.Width<=0||codec.Info.Height<=0||
                (long)codec.Info.Width*codec.Info.Height>options.MaxImagePixels||codec.Info.Width>12000||codec.Info.Height>12000)throw Invalid("Ảnh sai định dạng, ảnh động hoặc quá nhiều pixel.");
            using var bitmap=new SKBitmap(new SKImageInfo(codec.Info.Width,codec.Info.Height,SKColorType.Rgba8888,SKAlphaType.Premul));
            if(codec.GetPixels(bitmap.Info,bitmap.GetPixels())!=SKCodecResult.Success)throw Invalid("Không giải mã được ảnh.");
            using var encoded=bitmap.Encode(SKEncodedImageFormat.Png,100);var output=encoded.ToArray();
            if(output.LongLength>max)throw Large();
            return new(output,Path.GetFileNameWithoutExtension(name)+".png","image/png",".png",MessageType.Image,hash);
        }
        if(ext==".txt")
        {
            string text;try{text=new UTF8Encoding(false,true).GetString(raw);}catch(DecoderFallbackException){throw Invalid("TXT phải là UTF-8 hợp lệ.");}
            if(text.Any(c=>char.IsControl(c)&&c is not ('\r' or '\n' or '\t'))||text.TrimStart('\uFEFF',' ','\r','\n').StartsWith("<",StringComparison.Ordinal))throw Invalid("TXT không chấp nhận nội dung markup hoặc ký tự điều khiển.");
        }
        else ValidateOffice(raw,ext,ct);
        return new(raw,name,mime,ext,MessageType.File,hash);
    }
    private static void ValidateOffice(byte[] data,string ext,CancellationToken ct)
    {
        try
        {
            using var zip=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read);
            if(zip.Entries.Count is <3 or >256)throw Invalid();
            long total=0;var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var parts=new Dictionary<string,XmlDocument>(StringComparer.Ordinal);
            foreach(var entry in zip.Entries)
            {
                ct.ThrowIfCancellationRequested();var path=entry.FullName;
                if(path.EndsWith('/'))continue;
                if(!names.Add(path)||path.StartsWith('/')||path.Contains('\\')||path.Contains(':')||path.Split('/').Any(p=>p is ".." or ".")||
                    !(path.EndsWith(".xml",StringComparison.OrdinalIgnoreCase)||path.EndsWith(".rels",StringComparison.OrdinalIgnoreCase))||
                    entry.Length>2*1024*1024||(total+=entry.Length)>30*1024*1024||entry.Length>Math.Max(1024,entry.CompressedLength*100))throw Invalid();
                using var stream=entry.Open();using var reader=XmlReader.Create(stream,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=2*1024*1024});
                var doc=new XmlDocument{XmlResolver=null};doc.Load(reader);parts.Add(path,doc);
                foreach(XmlNode node in doc.GetElementsByTagName("*"))
                {
                    if(node.Attributes?["TargetMode"]?.Value.Equals("External",StringComparison.OrdinalIgnoreCase)==true)throw Invalid("Tài liệu chứa liên kết ngoài.");
                    var target=node.Attributes?["Target"]?.Value;
                    if(target is not null&&(target.Contains(':')||target.Contains("..")||target.StartsWith('/')))throw Invalid();
                    if(node.LocalName.Contains("ole",StringComparison.OrdinalIgnoreCase)||node.LocalName.Contains("object",StringComparison.OrdinalIgnoreCase)||
                        node.LocalName is "altChunk" or "externalLink" or "hyperlink" or "DDE" or "ddeLink" or "instrText" or "fldSimple" or "fldChar" or "f" or "formula")throw Invalid("Tài liệu có thành phần không được hỗ trợ.");
                }
            }
            var main=ext==".docx"?"word/document.xml":"xl/workbook.xml";
            var mainType=ext==".docx"?"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml";
            if(!parts.TryGetValue("[Content_Types].xml",out var types)||!parts.TryGetValue("_rels/.rels",out var relationships)||!parts.TryGetValue(main,out var body))throw Invalid();
            if(types.DocumentElement?.LocalName!="Types"||types.DocumentElement.NamespaceURI!="http://schemas.openxmlformats.org/package/2006/content-types"||
                relationships.DocumentElement?.LocalName!="Relationships"||relationships.DocumentElement.NamespaceURI!="http://schemas.openxmlformats.org/package/2006/relationships")throw Invalid();
            if(!types.GetElementsByTagName("*").Cast<XmlNode>().Any(n=>n.Attributes?["PartName"]?.Value=="/"+main&&n.Attributes?["ContentType"]?.Value==mainType))throw Invalid();
            if(!relationships.GetElementsByTagName("*").Cast<XmlNode>().Any(n=>n.Attributes?["Target"]?.Value==main&&n.Attributes?["Type"]?.Value.EndsWith("/officeDocument",StringComparison.Ordinal)==true))throw Invalid();
            if(ext==".docx"&&(body.DocumentElement?.LocalName!="document"||body.DocumentElement.NamespaceURI!="http://schemas.openxmlformats.org/wordprocessingml/2006/main"))throw Invalid();
            if(ext==".xlsx"&&(body.DocumentElement?.LocalName!="workbook"||body.DocumentElement.NamespaceURI!="http://schemas.openxmlformats.org/spreadsheetml/2006/main"))throw Invalid();
            // Every internal relationship must resolve to an existing package part.
            foreach(var pair in parts.Where(p=>p.Key.EndsWith(".rels",StringComparison.Ordinal)))
            {
                if(pair.Value.DocumentElement?.LocalName!="Relationships"||pair.Value.DocumentElement.NamespaceURI!="http://schemas.openxmlformats.org/package/2006/relationships")throw Invalid();
                var relationshipIds=new HashSet<string>(StringComparer.Ordinal);
                var directory=pair.Key=="_rels/.rels"?"":pair.Key[..pair.Key.LastIndexOf("/_rels/",StringComparison.Ordinal)]+"/";
                foreach(XmlNode relationship in pair.Value.DocumentElement.ChildNodes)
                {
                    if(relationship is not XmlElement)continue;
                    var rid=relationship.Attributes?["Id"]?.Value;var target=relationship.Attributes?["Target"]?.Value;var kind=relationship.Attributes?["Type"]?.Value;
                    if(relationship.LocalName!="Relationship"||string.IsNullOrWhiteSpace(rid)||!relationshipIds.Add(rid)||string.IsNullOrWhiteSpace(target)||string.IsNullOrWhiteSpace(kind)||
                        target.Contains('%')||target.Contains('?')||target.Contains('#')||!parts.ContainsKey(directory+target))throw Invalid();
                }
            }
            foreach(var doc in parts.Values)
                foreach(XmlNode n in doc.GetElementsByTagName("*"))
                    if(n.Attributes?["ContentType"]?.Value is {} value&&(value.Contains("macro",StringComparison.OrdinalIgnoreCase)||value.Contains("vba",StringComparison.OrdinalIgnoreCase)||value.Contains("ole",StringComparison.OrdinalIgnoreCase)))throw Invalid();
        }
        catch(Exception e) when(e is InvalidDataException or XmlException or ArgumentException){throw Invalid();}
    }
}
