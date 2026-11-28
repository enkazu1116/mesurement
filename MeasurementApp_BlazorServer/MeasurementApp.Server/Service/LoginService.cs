using MeasurementApp.Models;

namespace MeasurementApp.Service
{
    /// <summary>
    /// ログイン用サービス（IAP セッション確認のみ。パスワードは扱わない）
    /// </summary>
    public sealed class LoginService
    {
        private readonly IapAssertionStore _iap;

        public int ErrCode;

        public LoginService(IapAssertionStore iap)
        {
            _iap = iap;
        }

        /**
         * IAP アサーションがあればセッション確立済みとみなす。
         * 旧パスワード認証 API へは POST しない。
         */
        public Task<LoginViewModel?> Login(LoginViewModel? unused = null)
        {
            if (!_iap.HasAssertion)
            {
                ErrCode = 401;
                return Task.FromResult<LoginViewModel?>(null);
            }

            var result = new LoginViewModel
            {
                UserName = "IAP User",
                UserRole = "ROLE_WORKER",
                // 互換フィールド。API 認可には使わない（IAP JWT を転送する）
                Token = "iap-session",
            };
            return Task.FromResult<LoginViewModel?>(result);
        }
    }
}
