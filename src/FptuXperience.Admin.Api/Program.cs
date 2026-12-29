using FptuXperience.Admin.Api.Configuration;
using FptuXperience.Admin.Api.Endpoints;
using FptuXperience.Admin.Api.Middleware;
using FptuXperience.Admin.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAdminApi(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ApiExceptionMiddleware>();
if (app.Environment.IsDevelopment()
    || app.Environment.IsEnvironment("Test")
    || app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Admin API v1"));
}

app.UseCors(ApiServiceCollectionExtensions.FrontendCorsPolicy);
app.UseAuthentication();
app.UseMiddleware<StructuredRequestLoggingMiddleware>();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready")
}).AllowAnonymous();
app.MapGet("/", () => Results.Ok(new
{
    service = "FPTU Xperience Admin API",
    apiVersion = "v1",
    status = "running"
})).AllowAnonymous();
app.MapAdminEndpoints();

if (app.Environment.IsEnvironment("Test"))
{
    app.MapAdminTestEndpoints();
    app.MapGet("/__test/unexpected-error", () =>
    {
        throw new InvalidOperationException("Sensitive test exception detail.");
    }).AllowAnonymous();
}

if (app.Configuration.GetValue("Database:ApplyMigrationsAtStartup", true))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AdminDbContext>();
    await dbContext.Database.MigrateAsync();
}

await app.RunAsync();

public partial class Program;
