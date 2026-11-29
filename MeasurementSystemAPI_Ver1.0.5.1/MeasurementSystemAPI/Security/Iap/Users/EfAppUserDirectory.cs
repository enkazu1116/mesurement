using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Security.Iap.Identity;
using Microsoft.EntityFrameworkCore;

namespace MeasurementSystemAPI.Security.Iap.Users;

/**
 * MUsers を email / LoginId で照合する Directory。
 * 自動登録はせず、未登録は null を返す。
 */
public sealed class EfAppUserDirectory : IAppUserDirectory
{
    private readonly ApplicationDbContext _db;

    public EfAppUserDirectory(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<AppUserLink?> FindByIdentityAsync(
        IapExternalIdentity identity,
        CancellationToken cancellationToken = default)
    {
        var candidates = BuildLoginCandidates(identity);
        if (candidates.Count == 0)
        {
            return null;
        }

        // LoginId 照合は大文字小文字を無視するため、削除済み以外を読み出して比較する
        var users = await _db.MUsers
            .AsNoTracking()
            .Include(u => u.Role)
            .Where(u => !u.DeleteFlag)
            .ToListAsync(cancellationToken);

        var user = users.FirstOrDefault(u =>
            candidates.Any(c => string.Equals(c, u.LoginId, StringComparison.OrdinalIgnoreCase)));
        if (user is null)
        {
            return null;
        }

        var roleName = user.Role?.Name ?? string.Empty;
        var appRole = roleName == "ROLE_MANAGER" ? "admin" : "worker";

        return new AppUserLink
        {
            UserId = user.Id,
            LoginId = user.LoginId,
            DisplayName = user.Name,
            Role = appRole,
        };
    }

    /**
     * Identity Platform の email / subject から LoginId 候補を作る
     */
    internal static List<string> BuildLoginCandidates(IapExternalIdentity identity)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(identity.Email))
        {
            set.Add(identity.Email.Trim());
            var at = identity.Email.IndexOf('@');
            if (at > 0)
            {
                set.Add(identity.Email[..at].Trim());
            }
        }

        if (!string.IsNullOrWhiteSpace(identity.Subject))
        {
            set.Add(identity.Subject.Trim());
        }

        return set.ToList();
    }
}
