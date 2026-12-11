using BookingCare.Application.Interfaces.Storage;
using BookingCare.Infrastructure.Options;
using BookingCare.Infrastructure.Storage;
using Microsoft.Extensions.FileProviders;
namespace BookingCare.API.Extensions;
public static class AvatarStorageExtensions
{
    public static IServiceCollection AddAvatarStorage(this IServiceCollection services,IConfiguration configuration) {
        return BookingCare.Infrastructure.DependencyInjection.AddFileStorageInfrastructure(services,configuration);
    }
    public static IApplicationBuilder UseAvatars(this IApplicationBuilder app) {
        var storage=app.ApplicationServices.GetRequiredService<LocalFileStorageService>();
        foreach(var category in Enum.GetValues<BookingCare.Application.Models.Storage.FileCategory>())
        {
        app.UseStaticFiles(new StaticFileOptions {
            FileProvider=new PhysicalFileProvider(storage.DirectoryFor(category)),RequestPath=storage.PublicPathFor(category),
            ContentTypeProvider=new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider(new Dictionary<string,string>{{".png","image/png"}}),
            OnPrepareResponse=ctx=> {
                // Only generated names are published. No directory browsing or arbitrary file serving.
                if(!System.Text.RegularExpressions.Regex.IsMatch(ctx.File.Name,@"^[a-f0-9]{32}\.png$")) { ctx.Context.Response.StatusCode=404; ctx.Context.Response.ContentLength=0; ctx.Context.Response.Body=Stream.Null; }
                ctx.Context.Response.Headers["X-Content-Type-Options"]="nosniff";
                ctx.Context.Response.Headers.CacheControl="public,max-age=86400";
            }
        });
        }
        return app.Use(async (context,next) => {
            if(Enum.GetValues<BookingCare.Application.Models.Storage.FileCategory>().Any(category=>context.Request.Path.StartsWithSegments(storage.PublicPathFor(category)))) {
                context.Response.StatusCode=404;
                return;
            }
            await next(context);
        });
    }
}

