using MeasurementSystemAPI.Models.Dto;

namespace MeasurementSystemAPI.Tests;

/**
 * ユーザーAPIで共有するテストケース
 */
public static class UserApiCases
{
    /**
     * ユーザー追加の正常系と異常系テストケース
     */
    public static readonly CreateUserDto[] AddUser =
    [
        new() { LoginId = "new-worker", Password = "pass1234", Name = "作業者", Role = "作業者" },
        new() { LoginId = "newmgr", Password = "pass1234", Name = "管理者", Role = "管理者" },
        new() { LoginId = "newdefault", Password = "pass1234", Name = "既定ロール", Role = null }
    ];

    /**
     * ユーザー編集で使用する更新値と期待するステータスコード
     */
    public static readonly EditUserApiCase[] EditUser =
    [
        new("edit-name-and-role", 1, "new-worker", "更新作業者", "ROLE_MANAGER", null, 200),
        new("edit-password", 1, "worker01", "作業者", "ROLE_WORKER", "newpass123", 200),
        new("edit-password-over-bcrypt-limit", 1, "worker01", "作業者", "ROLE_WORKER", new string('a', 73), 400),
        new("edit-password-under-min-length", 1, "worker01", "作業者", "ROLE_WORKER", "abc1234", 400),
        new("edit-missing-user", 999, "missing", "未登録", "ROLE_WORKER", null, 404),
        new("edit-deleted-user", 3, "deleted01", "削除済み", "ROLE_WORKER", null, 404),
        new("edit-missing-role", 1, "worker01", "作業者", "UNKNOWN", null, 404),
        new("edit-empty-name", 1, "worker01", "", "ROLE_WORKER", null, 400),
        new("edit-login-id-over-column-limit", 1, "long-login-id", "作業者", "ROLE_WORKER", null, 500)
    ];

    /**
     * ユーザー削除で使用する対象IDと期待するステータスコード
     */
    public static readonly UserDeleteApiCase[] DeleteUser =
    [
        new("delete-active-user", 1, 200),
        new("delete-missing-user", 999, 404),
        new("delete-already-deleted-user", 3, 404)
    ];

    /**
     * 未認証で拒否されるユーザーAPIとHTTPメソッドを保持する
     */
    public static readonly UnauthenticatedUserEndpointApiCase[] UnauthenticatedEndpoints =
    [
        new("get-users", "GET", "/api/MUsers/users", false),
        new("get-user", "GET", "/api/MUsers/user?id=1", false),
        new("add-user", "POST", "/api/MUsers/add-user", true),
        new("edit-user", "PUT", "/api/MUsers/edit-user", true),
        new("delete-user", "PUT", "/api/MUsers/delete-user", true)
    ];
}

/**
 * ユーザー編集APIで使用するケース
 */
public sealed record EditUserApiCase(
    string Id,
    int UserId,
    string LoginId,
    string Name,
    string Role,
    string? NewPassword,
    int ExpectedStatus
);

/**
 * ユーザー削除APIで使用するケース
 */
public sealed record UserDeleteApiCase(
    string Id,
    int UserId,
    int ExpectedStatus
);

/**
 * 未認証ユーザーAPIのHTTP要求情報
 */
public sealed record UnauthenticatedUserEndpointApiCase(
    string Id,
    string Method,
    string Path,
    bool HasBody
);
