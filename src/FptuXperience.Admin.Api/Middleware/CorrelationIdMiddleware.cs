using FptuXperience.Admin.Infrastructure.Observability;

namespace FptuXperience.Admin.Api.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    private const int MaximumLength = 128;

    public async Task InvokeAsync(HttpContext context)
    {
        var requested = context.Request.Headers[CorrelationConstants.HeaderName].FirstOrDefault();
        var correlationId = IsValid(requested) ? requested! : Guid.NewGuid().ToString("N");
        context.Items[CorrelationConstants.ItemKey] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationConstants.HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object>
        {
            [CorrelationConstants.ItemKey] = correlationId
        }))
        {
            await next(context);
        }
    }

    private static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= MaximumLength
        && value.All(character => char.IsLetterOrDigit(character) || character is '-' or '_' or '.');
}
