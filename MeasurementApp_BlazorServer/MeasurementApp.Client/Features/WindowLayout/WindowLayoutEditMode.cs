namespace MeasurementApp.Features.WindowLayout;

/// <summary>
/// キープラン図編集モード（WindowLayoutEdit / WindowLayoutTemplateEdit 共通）。
/// </summary>
public enum WindowLayoutEditMode
{
    Shape,
    Entrance,
    Window
}

public static class WindowLayoutEditModeExtensions
{
    public static string GetDescription(this WindowLayoutEditMode mode) => mode switch
    {
        WindowLayoutEditMode.Shape => "部屋形状編集モード：マスをクリックして有効/無効を切り替えます。",
        WindowLayoutEditMode.Entrance => "入口編集モード：外周の壁をクリックして入口の位置を変更します。",
        WindowLayoutEditMode.Window => "窓編集モード：外周の壁をクリックして窓を追加、既存窓をクリックして編集/削除します。",
        _ => string.Empty
    };
}
