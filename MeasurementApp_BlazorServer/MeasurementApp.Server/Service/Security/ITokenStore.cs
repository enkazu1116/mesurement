// Security/ITokenStore.cs
public interface ITokenStore
{
    string? AccessToken { get; }
    DateTimeOffset? ExpiresAt { get; }

    void Set(string token, DateTimeOffset? expiresAt = null);
    void Clear();

    event Action? TokenChanged;
}
