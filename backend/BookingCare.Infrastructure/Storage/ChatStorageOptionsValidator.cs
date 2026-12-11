using BookingCare.Application.Options;
using BookingCare.Infrastructure.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
namespace BookingCare.Infrastructure.Storage;
public sealed class ChatStorageOptionsValidator(IHostEnvironment environment,IOptions<FileStorageOptions> publicStorage):IValidateOptions<ChatOptions>
{
    public ValidateOptionsResult Validate(string? name,ChatOptions options)
    {
        try{_ = new LocalChatFileStorageService(options,environment,publicStorage);return ValidateOptionsResult.Success;}
        catch(Exception e) when(e is ArgumentException or IOException or InvalidOperationException or UnauthorizedAccessException)
        {return ValidateOptionsResult.Fail("Chat storage must be private, inside content root, separate from public storage and without reparse points.");}
    }
}
