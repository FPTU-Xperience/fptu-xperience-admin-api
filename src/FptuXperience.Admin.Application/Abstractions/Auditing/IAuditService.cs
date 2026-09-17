using FptuXperience.Admin.Domain.Auditing;

namespace FptuXperience.Admin.Application.Abstractions.Auditing;

public sealed record AuditWriteRequest(
    string Action,
    string ResourceType,
    string? ResourceId = null,
    string Outcome = AuditOutcomes.Succeeded,
    IReadOnlyDictionary<string, string?>? Metadata = null);

public sealed record AuditEvent(
    Guid Id,
    string ActorSubjectId,
    string? ActorEmail,
    IReadOnlyCollection<string> ActorRoles,
    string Action,
    string ResourceType,
    string? ResourceId,
    string CorrelationId,
    DateTimeOffset TimestampUtc,
    string Outcome,
    IReadOnlyDictionary<string, string?> Metadata);

public interface IAuditService
{
    Task<AuditEvent> WriteAsync(
        AuditWriteRequest request,
        CancellationToken cancellationToken = default);
}
