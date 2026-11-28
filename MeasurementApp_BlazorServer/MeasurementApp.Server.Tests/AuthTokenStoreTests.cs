using MeasurementApp.Service;

namespace MeasurementApp.Server.Tests;

public sealed class AuthTokenStoreTests
{
    /**
     * トークンを JS ストレージへ保存できる
     */
    [Fact]
    public async Task SetToken_stores_token_via_js_runtime()
    {
        var js = new FakeJsRuntime();
        var store = new AuthTokenStore(js);

        // AuthTokenStore にトークンを設定
        await store.SetTokenAsync("persisted-token");

        // JS 呼び出しと保持結果を検証
        Assert.Equal("persisted-token", store.Token);
        Assert.Equal("persisted-token", await store.GetTokenAsync());
        Assert.Contains("authStorage.setToken", js.Invocations);
        Assert.Equal("persisted-token", js.StoredToken);
    }

    /**
     * 初期化時に JS ストレージからトークンを復元できる
     */
    [Fact]
    public async Task GetToken_restores_token_from_js_runtime_on_initialize()
    {
        var js = new FakeJsRuntime();
        await js.InvokeAsync<object>("authStorage.setToken", new object?[] { "restored-token" });
        var store = new AuthTokenStore(js);

        // AuthTokenStore からトークンを取得
        var token = await store.GetTokenAsync();

        // 復元結果を検証
        Assert.Equal("restored-token", token);
        Assert.Contains("authStorage.getToken", js.Invocations);
    }

    /**
     * クリアで JS ストレージのトークンを削除できる
     */
    [Fact]
    public async Task Clear_removes_token_via_js_runtime()
    {
        var js = new FakeJsRuntime();
        var store = new AuthTokenStore(js);
        await store.SetTokenAsync("to-clear");

        // AuthTokenStore をクリア
        await store.ClearAsync();

        // 削除結果を検証
        Assert.Null(store.Token);
        Assert.Null(await store.GetTokenAsync());
        Assert.Contains("authStorage.removeToken", js.Invocations);
        Assert.Null(js.StoredToken);
    }
}
