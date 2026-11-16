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
}
