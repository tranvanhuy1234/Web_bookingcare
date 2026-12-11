using Microsoft.OpenApi;
namespace BookingCare.API.Extensions;
public static class SwaggerExtensions
{
    public static IServiceCollection AddBookingSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" });
            options.AddSecurityDefinition("Csrf", new OpenApiSecurityScheme { Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Header,
                Name = "X-CSRF-TOKEN", Description = "Lấy requestToken từ GET /api/auth/csrf rồi nhập tại đây. Cần lấy lại khi thay đổi danh tính Bearer." });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            { [new OpenApiSecuritySchemeReference("Bearer", document)] = [], [new OpenApiSecuritySchemeReference("Csrf", document)] = [] });
        });
        return services;
    }
}
