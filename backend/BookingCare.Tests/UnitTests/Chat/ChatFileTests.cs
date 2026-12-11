using System.IO.Compression;
using System.Text;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Options;
using BookingCare.Infrastructure.Options;
using BookingCare.Infrastructure.Storage;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SkiaSharp;
namespace BookingCare.Tests.UnitTests.Chat;
public sealed class ChatFileTests
{
    static Task<ValidatedChatFile> Validate(byte[] data,string name="n.txt",string mime="text/plain",long? size=null)=>new ChatAttachmentValidator(new()).ValidateAsync(new(new MemoryStream(data),name,mime,size??data.Length));
    [Fact]public async Task Strict_utf8_plaintext_is_preserved()
    {
        var bytes=Encoding.UTF8.GetBytes("Xin chào\nBookingCare");var file=await Validate(bytes);
        Assert.Equal(bytes,file.Content);Assert.Equal(".txt",file.Extension);Assert.Equal(64,file.Hash.Length);
    }
    [Theory][InlineData("../n.txt")][InlineData("C:\\n.txt")][InlineData("n\0.txt")][InlineData("n.exe")][InlineData("n.pdf")]
    public async Task Unsafe_names_and_unsupported_formats_rejected(string name)=>await Assert.ThrowsAsync<FileUploadException>(()=>Validate([1,2],name));
    [Theory][InlineData("<script>x</script>")][InlineData("\u0000hidden")][InlineData("\u0001binary")]
    public async Task Txt_rejects_markup_and_control_characters(string text)=>await Assert.ThrowsAsync<FileUploadException>(()=>Validate(Encoding.UTF8.GetBytes(text)));
    [Fact]public async Task Mime_length_and_invalid_utf8_rejected()
    {
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate([255,255]));
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate([1,2],mime:"image/png"));
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate([1,2],size:1));
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate([]));
    }
    [Fact]public async Task Oversize_declaration_rejected_without_reading_large_file()
    {
        var e=await Assert.ThrowsAsync<FileUploadException>(()=>new ChatAttachmentValidator(new()).ValidateAsync(new(Stream.Null,"n.txt","text/plain",10L*1024*1024+1)));
        Assert.Equal(413,e.StatusCode);
    }
    [Fact]public async Task Image_is_decoded_and_reencoded_png_and_signature_checked()
    {
        using var bitmap=new SKBitmap(8,8);bitmap.Erase(SKColors.Teal);using var jpeg=bitmap.Encode(SKEncodedImageFormat.Jpeg,85);
        var file=await Validate(jpeg.ToArray(),"n.jpg","image/jpeg");
        Assert.Equal("image/png",file.ContentType);Assert.Equal(".png",file.Extension);Assert.Equal(new byte[]{137,80,78,71},file.Content[..4]);
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate(jpeg.ToArray(),"n.png","image/png"));
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate([1,2],"n.png","image/png"));
    }
    static byte[] Office(string body,string? extra=null,string? relTarget=null)
    {
        using var bytes=new MemoryStream();
        using(var zip=new ZipArchive(bytes,ZipArchiveMode.Create,true))
        {
            var parts=new Dictionary<string,string>{
                ["[Content_Types].xml"]="<Types xmlns='http://schemas.openxmlformats.org/package/2006/content-types'><Override PartName='/word/document.xml' ContentType='application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml'/></Types>",
                ["_rels/.rels"]="<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'><Relationship Id='r1' Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument' Target='"+(relTarget??"word/document.xml")+"'/></Relationships>",
                ["word/document.xml"]=body};
            if(extra is not null)parts["word/_rels/document.xml.rels"]=extra;
            foreach(var pair in parts){using var writer=new StreamWriter(zip.CreateEntry(pair.Key).Open(),new UTF8Encoding(false));writer.Write(pair.Value);}
        }
        return bytes.ToArray();
    }
    static string Body(string children="")=>"<w:document xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'><w:body>"+children+"</w:body></w:document>";
    const string Docx="application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    [Fact]public async Task Minimal_internal_docx_is_accepted()=>Assert.Equal(".docx",(await Validate(Office(Body("<w:p><w:r><w:t>Hello</w:t></w:r></w:p>")),"n.docx",Docx)).Extension);
    [Theory][InlineData("oleObject")][InlineData("hyperlink")][InlineData("fldSimple")][InlineData("altChunk")][InlineData("instrText")]
    public async Task Office_active_features_rejected(string name)=>await Assert.ThrowsAsync<FileUploadException>(()=>Validate(Office(Body("<w:"+name+"/>")),"n.docx",Docx));
    [Fact]public async Task External_and_missing_package_relationships_and_dtd_rejected()
    {
        var rel="<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'><Relationship Id='r1' Type='bad' Target='https://example.invalid' TargetMode='External'/></Relationships>";
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate(Office(Body(),rel),"n.docx",Docx));
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate(Office(Body(),rel.Replace("https://example.invalid","missing.xml").Replace(" TargetMode='External'","")),"n.docx",Docx));
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate(Office("<!DOCTYPE x [<!ENTITY x 'danger'>]>"+Body()),"n.docx",Docx));
        await Assert.ThrowsAsync<FileUploadException>(()=>Validate(Office(Body(),relTarget:"missing.xml"),"n.docx",Docx));
    }
    [Theory][InlineData("wwwroot/chat")][InlineData("uploads/chat")][InlineData("../outside")][InlineData(".")]
    public void Public_or_escaping_storage_roots_rejected_without_creating_directories(string path)
    {
        var env=InterfaceFake.Create<IHostEnvironment>(out var e);e.Calls["get_ContentRootPath"]=_=>Path.Combine(Path.GetTempPath(),"BookingCare-PathValidation-NotCreated");
        Assert.Throws<InvalidOperationException>(()=>new LocalChatFileStorageService(new(){PrivateStoragePath=path},env,Options.Create(new FileStorageOptions())));
    }
    [Fact]public async Task Traversal_storage_references_rejected_before_io()
    {
        var env=InterfaceFake.Create<IHostEnvironment>(out var e);e.Calls["get_ContentRootPath"]=_=>Path.Combine(Path.GetTempPath(),"BookingCare-PathValidation-NotCreated");
        var files=new LocalChatFileStorageService(new(),env,Options.Create(new FileStorageOptions()));
        await Assert.ThrowsAsync<NotFoundException>(()=>files.OpenReadAsync("../secret.txt"));
    }
}
