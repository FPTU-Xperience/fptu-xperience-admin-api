using FptuXperience.Admin.Application.Common.Errors;

namespace FptuXperience.Admin.Api.Errors;

public sealed record ApiError(
    string Code,
    string Message,
    IReadOnlyCollection<ErrorDetail> Details,
    string CorrelationId);

public sealed record ApiErrorEnvelope(ApiError Error);
