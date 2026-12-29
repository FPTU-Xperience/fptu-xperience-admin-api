namespace FptuXperience.Admin.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "FptuXperience";
    public string Audience { get; init; } = "FptuXperience.Admin";
    public string? SigningKey { get; init; }
    public string? Authority { get; init; }
    public string? MetadataAddress { get; init; }
    public bool RequireHttpsMetadata { get; init; } = true;
}
