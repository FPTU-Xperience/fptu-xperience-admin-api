using FptuXperience.Admin.Application.Abstractions.Observability;
using Microsoft.AspNetCore.Http;

namespace FptuXperience.Admin.Infrastructure.Observability;

public static class CorrelationConstants
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CorrelationId";
}

internal sealed class HttpCorrelationContext(IHttpContextAccessor httpContextAccessor)
    : ICorrelationContext
{
    public string Id => httpContextAccessor.HttpContext?.Items[CorrelationConstants.ItemKey]?.ToString()
        ?? throw new InvalidOperationException("Correlation context is not available for this request.");
}
