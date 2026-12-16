using MeasurementApp.Models.Dto;
using System.Diagnostics;
using System.Net.Http.Json;

namespace MeasurementApp.Service
{
    /// <summary>
    /// ユーザーと現場（Site）の割当て用サービス
    /// </summary>
    public class UserSiteService
    {
        private readonly ApiClient _api;
        public UserSiteService(ApiClient api) => _api = api;

        public HttpClientHandler GetInsecureHandler()
        {
            HttpClientHandler handler = new HttpClientHandler();
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
            {
                if (cert.Issuer.Equals("CN=localhost"))
                    return true;
                return errors == System.Net.Security.SslPolicyErrors.None;
            };
            return handler;
        }

        /// <summary>
        /// ユーザーに割り当てられた現場ID一覧を取得
        /// </summary>
        public async Task<HashSet<int>> GetAssignedSiteIdsAsync(int userId)
        {
            try
            {
                _api.ApplyBearer();
                var url = $"UserSites/user/{userId}";
                var ids = await _api.Http.GetFromJsonAsync<List<int>>(url);
                return new HashSet<int>(ids ?? new List<int>());
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                return new HashSet<int>();
            }
        }

        /// <summary>
        /// 複数ユーザー分の割当現場ID一覧をまとめて取得
        /// </summary>
        public async Task<Dictionary<int, HashSet<int>>> GetAssignedSiteIdsMapAsync(IEnumerable<int> userIds)
        {
            var map = new Dictionary<int, HashSet<int>>();

            foreach (var userId in userIds.Distinct())
            {
                map[userId] = await GetAssignedSiteIdsAsync(userId);
            }

            return map;
        }

        /// <summary>
        /// 保存(更新)
        /// </summary>
        public async Task<bool> SaveAssignmentsAsync(int userId, IEnumerable<int> siteIds)
        {
            try
            {
                _api.ApplyBearer();
                var url = $"UserSites/user/{userId}";
                var res = await _api.Http.PutAsJsonAsync(url, siteIds?.ToArray() ?? Array.Empty<int>());
                return res.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ERROR:{ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 現場に対する割当ユーザーを保存
        /// 現在のAPI仕様（user/{userId} 全置換）に合わせて、ユーザーごとに更新する
        /// </summary>
        public async Task<bool> SaveAssignmentsForSiteAsync(int siteId, IEnumerable<int> selectedUserIds, IEnumerable<UserDto> allUsers)
        {
            var selectedSet = selectedUserIds.Distinct().ToHashSet();

            foreach (var user in allUsers)
            {
                var current = await GetAssignedSiteIdsAsync(user.Id);

                if (selectedSet.Contains(user.Id))
                {
                    current.Add(siteId);
                }
                else
                {
                    current.Remove(siteId);
                }

                var ok = await SaveAssignmentsAsync(user.Id, current);
                if (!ok)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
