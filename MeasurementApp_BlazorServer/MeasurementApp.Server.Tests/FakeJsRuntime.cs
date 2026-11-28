using Microsoft.JSInterop;

namespace MeasurementApp.Server.Tests;

/**
 * authStorage JS 呼び出しを記録するテスト用 IJSRuntime
 */
internal sealed class FakeJsRuntime : IJSRuntime
{
    public string? StoredToken { get; private set; }
    public List<string> Invocations { get; } = new();

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(
        string identifier,
        CancellationToken cancellationToken,
        object?[]? args)
    {
        Invocations.Add(identifier);

        if (identifier == "authStorage.getToken")
        {
            return ValueTask.FromResult((TValue)(object?)StoredToken!);
        }

        if (identifier == "authStorage.setToken")
        {
            StoredToken = args is { Length: > 0 } ? args[0]?.ToString() : null;
            return ValueTask.FromResult(default(TValue)!);
        }

        if (identifier == "authStorage.removeToken")
        {
            StoredToken = null;
            return ValueTask.FromResult(default(TValue)!);
        }

        throw new InvalidOperationException($"未対応の JS 呼び出し: {identifier}");
    }
}
