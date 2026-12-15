using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MeasurementSystemAPI.Tests;

public sealed class EfAppUserDirectoryTests
{
    public static IEnumerable<object[]> CandidateCases =>
        EfAppUserDirectoryCases.CandidateCases.Select(c => new object[] { c });

    /**
     * テストケースを使用し、LoginId 候補生成を検証する
     */
    [Theory]
    [MemberData(nameof(CandidateCases))]
    public void BuildLoginCandidates_uses_shared_cases(LoginCandidateCase testCase)
    {
        var identity = new IapExternalIdentity
        {
            Subject = testCase.Subject,
            Email = testCase.Email,
            SignInProvider = "password",
            ProviderKind = IapSignInProviderKind.Password,
        };

        // LoginId 候補を生成
        var candidates = EfAppUserDirectory.BuildLoginCandidates(identity);

        // 期待する候補が含まれることを検証
        foreach (var expected in testCase.ExpectedContains)
        {
            Assert.Contains(expected, candidates, StringComparer.OrdinalIgnoreCase);
        }
    }

    /**
     * email / LoginId が一致するユーザーを返す
     */
    [Fact]
    public async Task FindByIdentity_matches_login_id_case_insensitive()
    {
        await using var db = CreateDb();
        // 監査時刻は JST（Kind=Unspecified）で保存する
        var now = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Unspecified);
        db.MRoles.Add(new MRole
        {
            Id = 1,
            Name = "ROLE_WORKER",
            DeleteFlag = false,
            InsertUser = "t",
            InsertDateTime = now,
            UpdateUser = "t",
            UpdateDateTime = now,
        });
        db.MUsers.Add(new MUser
        {
            Id = 10,
            LoginId = "Worker",
            Name = "作業者",
            Password = "unused",
            RoleId = 1,
            DeleteFlag = false,
            InsertUser = "t",
            InsertDateTime = now,
            UpdateUser = "t",
            UpdateDateTime = now,
        });
        await db.SaveChangesAsync();

        var directory = new EfAppUserDirectory(db);
        var identity = new IapExternalIdentity
        {
            Subject = "sub",
            Email = "worker@example.com",
            SignInProvider = "password",
            ProviderKind = IapSignInProviderKind.Password,
        };

        // Directory からユーザーを解決
        var link = await directory.FindByIdentityAsync(identity);

        // LoginId=Worker に紐付くことを検証
        Assert.NotNull(link);
        Assert.Equal(10, link!.UserId);
        Assert.Equal("Worker", link.LoginId);
        Assert.Equal("worker", link.Role);
    }

    /**
     * 未登録ユーザーは null
     */
    [Fact]
    public async Task FindByIdentity_unknown_user_returns_null()
    {
        await using var db = CreateDb();
        var directory = new EfAppUserDirectory(db);
        var identity = new IapExternalIdentity
        {
            Subject = "nobody",
            Email = "nobody@example.com",
            SignInProvider = "password",
            ProviderKind = IapSignInProviderKind.Password,
        };

        var link = await directory.FindByIdentityAsync(identity);

        Assert.Null(link);
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }
}
