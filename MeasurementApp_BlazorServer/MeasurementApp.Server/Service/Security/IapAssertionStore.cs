namespace MeasurementApp.Service;

/**
 * Blazorのセッション単位でIAP JWTを保持する
 */
public sealed class IapAssertionStore
{
    // IAP認証後、HTTPヘッダーに`x-goog-iap-jwt-assertion`ヘッダーが追加される
    // このヘッダを保持する
    public const string HeaderName = "x-goog-iap-jwt-assertion";
    public string? Assertion { get; private set; }
    public bool HasAssertion => !string.IsNullOrWhiteSpace(Assertion);

    /**
     * JWTアサーション文字列を正規化し、Assertionに保持する
     */
    public void Set(string? assertion)
    {
        Assertion = string.IsNullOrWhiteSpace(assertion) ? null : assertion.Trim();
    }

    /**
     * Assertionをクリアする
     * 認証失敗時に使用して、初期化状態に戻す
     */
    public void Clear() => Assertion = null;
}
