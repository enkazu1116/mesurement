using Microsoft.AspNetCore.Components.Server.Circuits;

namespace MeasurementApp.Service;

/**
 * Circuit 開始時に HTTP リクエストの IAP JWT を Scoped ストアへ取り込む。
 * （SignalR 接続後も API 呼び出しで転送できるようにする）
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

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        var http = _httpContextAccessor.HttpContext;
        if (http is null)
        {
            return Task.CompletedTask;
        }

        if (http.Request.Headers.TryGetValue(IapAssertionStore.HeaderName, out var values))
        {
            _store.Set(values.ToString());
        }

        return Task.CompletedTask;
    }
}
