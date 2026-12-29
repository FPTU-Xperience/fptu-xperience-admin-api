namespace FptuXperience.Admin.Application.Abstractions.Observability;

public interface ICorrelationContext
{
    string Id { get; }
}
