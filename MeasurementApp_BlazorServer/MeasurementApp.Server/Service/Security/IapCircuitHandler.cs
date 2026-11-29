using Microsoft.AspNetCore.Components.Server.Circuits;

namespace MeasurementApp.Service;

/**
 * Blazorのセッション開始時にHTTPリクエストのIAP JWTをScopedストアで取り込み
 * SignalR接続後、最初に保存しておき、API呼び出し時にJWTを付与させる。
 * 認証後のAPI呼び出しでJWTのclaimを利用させることが可能となる。
 */
public sealed class IapCircuitHandler : CircuitHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IapAssertionStore _store;

    public IapCircuitHandler(IHttpContextAccessor httpContextAccessor, IapAssertionStore store)
    {
        _httpContextAccessor = httpContextAccessor;
        _store = store;
    }

    /**
     * ScopedストアにIAP JWTを保存する
     */
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        // HTTPコンテキストを取得
        var http = _httpContextAccessor.HttpContext;
        if (http is null)
        {
            // HTTPコンテキストがない場合は何もしない
            return Task.CompletedTask;
        }

        // IAP JWTを取得
        if (http.Request.Headers.TryGetValue(IapAssertionStore.HeaderName, out var values))
        {
            _store.Set(values.ToString());
        }

        return Task.CompletedTask;
    }
}
