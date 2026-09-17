using System.Text;
using FptuXperience.Admin.Application.Abstractions.Auditing;
using FptuXperience.Admin.Application.Abstractions.Observability;
using FptuXperience.Admin.Application.Abstractions.Security;
using FptuXperience.Admin.Domain.Security;
using FptuXperience.Admin.Infrastructure.Auditing;
using FptuXperience.Admin.Infrastructure.Observability;
using FptuXperience.Admin.Infrastructure.Persistence;
using FptuXperience.Admin.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace FptuXperience.Admin.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAdminInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");
        services.AddDbContext<AdminDbContext>(options => options.UseSqlServer(
            connectionString,
            sqlServer => sqlServer.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null)));

        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        ValidateJwtConfiguration(jwt, environment);
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = jwt.RequireHttpsMetadata;
                options.SaveToken = false;
                options.Authority = string.IsNullOrWhiteSpace(jwt.Authority) ? null : jwt.Authority;
                if (!string.IsNullOrWhiteSpace(jwt.MetadataAddress))
                {
                    options.MetadataAddress = jwt.MetadataAddress;
                }

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
                if (!string.IsNullOrWhiteSpace(jwt.SigningKey))
                {
                    options.TokenValidationParameters.IssuerSigningKey =
                        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey));
                }
            });
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.SystemAdminOnly, policy =>
                policy.RequireRole(AppRoles.Admin));
            options.AddPolicy(AuthorizationPolicies.StudentAffairsOnly, policy =>
                policy.RequireRole(AppRoles.StudentAffairsAdmin));
            options.AddPolicy(AuthorizationPolicies.BackofficeUser, policy =>
                policy.RequireRole(AppRoles.Admin, AppRoles.StudentAffairsAdmin));
        });

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentActor, HttpCurrentActor>();
        services.AddScoped<ICorrelationContext, HttpCorrelationContext>();
        services.AddScoped<IAuditService, EfAuditService>();
        services.AddTransient<IClaimsTransformation, RoleClaimsTransformation>();
        return services;
    }

    private static void ValidateJwtConfiguration(JwtOptions jwt, IHostEnvironment environment)
    {
        if (string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience))
        {
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience are required.");
        }

        if (string.IsNullOrWhiteSpace(jwt.SigningKey) && string.IsNullOrWhiteSpace(jwt.Authority))
        {
            throw new InvalidOperationException("Configure Jwt:SigningKey or Jwt:Authority.");
        }

        if (!string.IsNullOrWhiteSpace(jwt.SigningKey) && jwt.SigningKey.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 characters.");
        }

        if (environment.IsProduction() &&
            (jwt.SigningKey?.StartsWith("dev-only-", StringComparison.OrdinalIgnoreCase) == true
             || jwt.SigningKey?.StartsWith("replace-with-", StringComparison.OrdinalIgnoreCase) == true))
        {
            throw new InvalidOperationException("A development or placeholder signing key cannot be used in Production.");
        }
    }
}
