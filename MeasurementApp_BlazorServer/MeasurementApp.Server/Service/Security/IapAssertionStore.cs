namespace MeasurementApp.Service;

/**
 * Blazor Circuit 単位で IAP JWT（x-goog-iap-jwt-assertion）を保持する。
 * パスワードや API 発行 JWT は扱わない。
 */
public sealed class IapAssertionStore
{
    public const string HeaderName = "x-goog-iap-jwt-assertion";

    public string? Assertion { get; private set; }

    public bool HasAssertion => !string.IsNullOrWhiteSpace(Assertion);

    public void Set(string? assertion)
    {
        Assertion = string.IsNullOrWhiteSpace(assertion) ? null : assertion.Trim();
    }

    public void Clear() => Assertion = null;
}
