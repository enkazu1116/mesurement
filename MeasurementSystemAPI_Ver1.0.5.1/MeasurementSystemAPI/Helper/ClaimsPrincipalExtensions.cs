using System.Security.Claims;

namespace MeasurementSystemAPI.Helper
{
    public static class ClaimsPrincipalExtensions
    {
        public static bool TryGetUserId(this ClaimsPrincipal? user, out int userId)
        {
            userId = default;
            var raw = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(raw, out userId);
        }

        public static int GetUserIdOrThrow(this ClaimsPrincipal? user)
        {
            if (user.TryGetUserId(out var id)) return id;
            throw new InvalidOperationException("UserId claim is missing or invalid.");
        }
    }
}
