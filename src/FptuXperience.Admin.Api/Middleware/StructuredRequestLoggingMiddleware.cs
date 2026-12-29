using FptuXperience.Admin.Application.Abstractions.Observability;
using FptuXperience.Admin.Application.Abstractions.Security;

namespace FptuXperience.Admin.Api.Middleware;

public sealed class StructuredRequestLoggingMiddleware(
    RequestDelegate next,
    ILogger<StructuredRequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(
        HttpContext context,
        ICurrentActor currentActor,
        ICorrelationContext correlationContext)
    {
        context.Response.OnCompleted(() =>
        {
            logger.LogInformation(
                "HTTP request completed. CorrelationId={CorrelationId} ActorId={ActorId} RequestPath={RequestPath} HttpMethod={HttpMethod} StatusCode={StatusCode}",
                correlationContext.Id,
                currentActor.SubjectId ?? "anonymous",
                context.Request.Path.Value,
                context.Request.Method,
                context.Response.StatusCode);
            return Task.CompletedTask;
        });

        await next(context);
    }
}
