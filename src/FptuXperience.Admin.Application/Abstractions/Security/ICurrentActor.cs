namespace FptuXperience.Admin.Application.Abstractions.Security;

public interface ICurrentActor
{
    string? SubjectId { get; }
    string? Email { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsAuthenticated { get; }
}
