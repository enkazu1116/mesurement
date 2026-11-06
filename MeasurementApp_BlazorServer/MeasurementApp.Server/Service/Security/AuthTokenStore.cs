using Microsoft.JSInterop;

namespace MeasurementApp.Service
{
    public class AuthTokenStore
    {
        private readonly IJSRuntime _js;
        private string? _token;
        private bool _initialized;

        public AuthTokenStore(IJSRuntime js)
        {
            _js = js;
        }

        public string? Token => _token;

        public async Task InitializeAsync()
        {
            if (_initialized)
            {
                return;
            }

            try
            {
                _token = await _js.InvokeAsync<string?>("authStorage.getToken");
            }
            catch
            {
                _token = null;
            }

            _initialized = true;
        }

        public async Task SetTokenAsync(string token)
        {
            _token = token;
            _initialized = true;
            await _js.InvokeVoidAsync("authStorage.setToken", token);
        }

        public async Task<string?> GetTokenAsync()
        {
            if (!_initialized)
            {
                await InitializeAsync();
            }

            return _token;
        }

        public async Task ClearAsync()
        {
            _token = null;
            _initialized = true;
            await _js.InvokeVoidAsync("authStorage.removeToken");
        }
    }
}
