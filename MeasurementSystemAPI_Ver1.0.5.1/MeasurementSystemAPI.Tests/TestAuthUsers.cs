using MeasurementSystemAPI.Models.Database;
using Microsoft.Extensions.DependencyInjection;

namespace MeasurementSystemAPI.Tests;

/**
 * IAP 認証に必要なロール / ユーザーを統合テスト DB へ投入する
 */
internal static class TestAuthUsers
{
    public const int WorkerRoleId = 9001;
    public const int ManagerRoleId = 9002;
    public const int WorkerUserId = 9001;
    public const int AdminUserId = 9002;

    public static void Ensure(ApiTestFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        // DB 列は timestamp without time zone のため Kind=Unspecified で入れる（Utc だと Npgsql が拒否する）
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        if (!db.MRoles.Any(r => r.Id == WorkerRoleId))
        {
            db.MRoles.Add(new MRole
            {
                Id = WorkerRoleId,
                Name = "ROLE_WORKER",
                DeleteFlag = false,
                InsertUser = "test-auth",
                InsertDateTime = now,
                UpdateUser = "test-auth",
                UpdateDateTime = now,
            });
        }

        if (!db.MRoles.Any(r => r.Id == ManagerRoleId))
        {
            db.MRoles.Add(new MRole
            {
                Id = ManagerRoleId,
                Name = "ROLE_MANAGER",
                DeleteFlag = false,
                InsertUser = "test-auth",
                InsertDateTime = now,
                UpdateUser = "test-auth",
                UpdateDateTime = now,
            });
        }

        if (!db.MUsers.Any(u => u.LoginId == TestJwt.WorkerLoginId))
        {
            db.MUsers.Add(new MUser
            {
                Id = WorkerUserId,
                LoginId = TestJwt.WorkerLoginId,
                Name = "it-worker",
                Password = "unused",
                RoleId = WorkerRoleId,
                DeleteFlag = false,
                InsertUser = "test-auth",
                InsertDateTime = now,
                UpdateUser = "test-auth",
                UpdateDateTime = now,
            });
        }

        if (!db.MUsers.Any(u => u.LoginId == TestJwt.AdminLoginId))
        {
            db.MUsers.Add(new MUser
            {
                Id = AdminUserId,
                LoginId = TestJwt.AdminLoginId,
                Name = "it-admin",
                Password = "unused",
                RoleId = ManagerRoleId,
                DeleteFlag = false,
                InsertUser = "test-auth",
                InsertDateTime = now,
                UpdateUser = "test-auth",
                UpdateDateTime = now,
            });
        }

        db.SaveChanges();
    }

    public static void ApplyIap(HttpClient client, string? jwt = null)
    {
        client.DefaultRequestHeaders.Remove(IapJwtValidator.AssertionHeaderName);
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            IapJwtValidator.AssertionHeaderName,
            jwt ?? TestJwt.ForWorker());
    }
}
