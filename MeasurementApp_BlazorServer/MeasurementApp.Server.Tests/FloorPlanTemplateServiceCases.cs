namespace MeasurementApp.Server.Tests;

/**
 * FloorPlanTemplateService の HTTP 成否と期待する結果を保持する
 */
public sealed record FloorPlanTemplateServiceCase(
    string Id,
    int ResponseStatus,
    string ResponseBody,
    bool ExpectedSuccess
);

public static class FloorPlanTemplateServiceCases
{
    /**
     * テンプレート一覧取得の入力ケース
     */
    public static readonly FloorPlanTemplateServiceCase[] GetTemplatesCases =
    [
        new("success", 200, ServiceFixtures.FloorPlanListJson, true),
        new("http-error", 500, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * テンプレート単体取得の入力ケース
     */
    public static readonly FloorPlanTemplateServiceCase[] GetTemplateCases =
    [
        new("success", 200, ServiceFixtures.FloorPlanJson, true),
        new("http-error", 404, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * テンプレート追加の入力ケース
     */
    public static readonly FloorPlanTemplateServiceCase[] AddTemplateCases =
    [
        new("success", 200, ServiceFixtures.FloorPlanJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * テンプレート編集の入力ケース
     */
    public static readonly FloorPlanTemplateServiceCase[] EditTemplateCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 400, ServiceFixtures.ErrorJson, false)
    ];

    /**
     * テンプレート削除の入力ケース
     */
    public static readonly FloorPlanTemplateServiceCase[] DeleteTemplateCases =
    [
        new("success", 200, ServiceFixtures.EmptyObjectJson, true),
        new("http-error", 404, ServiceFixtures.ErrorJson, false)
    ];
}
