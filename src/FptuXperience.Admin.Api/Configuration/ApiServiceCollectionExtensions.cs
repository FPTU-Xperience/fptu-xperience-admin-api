using FptuXperience.Admin.Api.OpenApi;
using FptuXperience.Admin.Infrastructure;
using FptuXperience.Admin.Infrastructure.Persistence;
using Microsoft.OpenApi.Models;

namespace FptuXperience.Admin.Api.Configuration;

public static class ApiServiceCollectionExtensions
{
    public const string FrontendCorsPolicy = "admin-frontend";

    public static IServiceCollection AddAdminApi(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddAdminInfrastructure(configuration, environment);
        services.AddHealthChecks()
            .AddDbContextCheck<AdminDbContext>("admin-database", tags: ["ready"]);

        services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?.Where(origin => !string.IsNullOrWhiteSpace(origin))
                .Select(origin => origin.Trim().TrimEnd('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray() ?? [];
            if (origins.Length == 0 && environment.IsDevelopment())
            {
                origins = ["http://localhost:3000", "http://localhost:3001", "http://localhost:5173"];
            }

            if (origins.Length == 0)
            {
                throw new InvalidOperationException(
                    "At least one exact Cors:AllowedOrigins entry is required outside Development.");
            }

            if (origins.Any(origin =>
                    origin.Contains('*', StringComparison.Ordinal)
                    || !Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                    || uri.Scheme is not ("http" or "https")))
            {
                throw new InvalidOperationException(
                    "Cors:AllowedOrigins must contain only exact absolute HTTP(S) origins without wildcards.");
            }

            policy.WithOrigins(origins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }));

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "FPTU Xperience Admin API",
                Version = "v1",
                Description = "System Admin and Student Affairs secure backend foundation."
            });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Server-validated OIDC/JWT access token."
            });
            options.OperationFilter<AdminOperationFilter>();
        });
        return services;
    }
}
