namespace MeasurementSystemAPI.Security.Iap;

public sealed class IapJwtValidationResult
{
    public bool Succeeded { get; private init; }

    public IapExternalIdentity? Identity { get; private init; }

    public string? Error { get; private init; }

    public static IapJwtValidationResult Success(IapExternalIdentity identity) => new()
    {
        Succeeded = true,
        Identity = identity,
    };

    public static IapJwtValidationResult Fail(string error) => new()
    {
        Succeeded = false,
        Error = error,
    };
}
