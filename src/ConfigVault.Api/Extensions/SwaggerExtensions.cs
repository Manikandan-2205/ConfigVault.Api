using Microsoft.OpenApi;

namespace ConfigVault.Api.Extensions;

public static class SwaggerExtensions
{
    public static IServiceCollection AddConfigVaultSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "ConfigVault API",
                Version = "v1",
                Description = "Centralized encrypted configuration server API."
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the JWT access token issued by /api/v1/auth/admin/login or /api/v1/auth/token."
            });

            c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

        return services;
    }
}
