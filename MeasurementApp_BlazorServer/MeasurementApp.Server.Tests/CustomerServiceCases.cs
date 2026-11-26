namespace MeasurementApp.Server.Tests;

/**
 * CustomerService の HTTP 成否と期待する結果を保持する
 */
public sealed record CustomerServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class CustomerServiceCases
{
    /**
     * 顧客一覧取得の入力ケース
     */
    public static readonly CustomerServiceCase[] GetCustomersCases =
    [
        new("success", 200, ServiceFixtures.CustomerListJson, true),
        new("http-error", 500, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 顧客追加の入力ケース
     */
    public static readonly CustomerServiceCase[] AddCustomerCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 顧客編集の入力ケース
     */
    public static readonly CustomerServiceCase[] EditCustomerCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * 顧客削除の入力ケース
     */
    public static readonly CustomerServiceCase[] DeleteCustomerCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 404, ServiceFixtures.ErrorJson, false)
    ];
}
