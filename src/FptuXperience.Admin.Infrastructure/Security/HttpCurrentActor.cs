using System.Security.Claims;
using System.Text.Json;
using FptuXperience.Admin.Application.Abstractions.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace FptuXperience.Admin.Infrastructure.Security;

internal sealed class HttpCurrentActor(IHttpContextAccessor httpContextAccessor) : ICurrentActor
{
    private ClaimsPrincipal Principal =>
        httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal();

    public string? SubjectId => Principal.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? Principal.FindFirstValue("sub");

    public string? Email => Principal.FindFirstValue(ClaimTypes.Email)
        ?? Principal.FindFirstValue("email");

    public IReadOnlyCollection<string> Roles => Principal.Claims
        .Where(claim => claim.Type is ClaimTypes.Role or "role" or "roles")
        .SelectMany(claim => ParseRoles(claim.Value))
        .Where(role => !string.IsNullOrWhiteSpace(role))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderBy(role => role, StringComparer.OrdinalIgnoreCase)
        .ToArray();

    public bool IsAuthenticated => Principal.Identity?.IsAuthenticated == true;

    private static IEnumerable<string> ParseRoles(string value)
    {
        if (!value.TrimStart().StartsWith('['))
        {
            return [value];
        }

        try
        {
            return JsonSerializer.Deserialize<string[]>(value) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}

internal sealed class RoleClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated)
        {
            return Task.FromResult(principal);
        }

        var roles = principal.Claims
            .Where(claim => claim.Type is "role" or "roles")
            .SelectMany(claim => ParseRoles(claim.Value))
            .Distinct(StringComparer.OrdinalIgnoreCase);
        var existing = identity.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var role in roles.Where(role => !existing.Contains(role)))
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, role));
        }

        return Task.FromResult(principal);
    }

    private static IEnumerable<string> ParseRoles(string value)
    {
        if (!value.TrimStart().StartsWith('['))
        {
            return [value];
        }

        try
        {
            return JsonSerializer.Deserialize<string[]>(value) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
