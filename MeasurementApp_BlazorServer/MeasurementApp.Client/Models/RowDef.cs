namespace MeasurementApp.Models;

public enum FieldKind
{
    Text,
    Number,
    TextArea,
}

public enum PickerType
{
    None,
    Manufacturer,
    WindowType,
    Direction
}

public sealed class RowDef
{
    public string Id { get; set; } = "";
    public string Diagram  { get; set; } = "";
    public string Group { get; init; } = "";
    public string Group2 { get; init; } = "";
    public string Label { get; init; } = "";
    public string LabelShort { get; init; } = "";
    public string RowId { get; init; } = "";
    public string Property { get; init; } = "";           // WindowDetail のプロパティ名
    public FieldKind Kind { get; init; }
    public string? Param { get; init; } = null;           // タイトル押下で表示するSVG（不要なら null）
    public bool HasMeasure { get; init; }                 // 「レーザ測定」ボタンを出すか
    public bool HasHelp { get; init; } = false;           // ヘルプボタンを出すか（開き勝手）

    // 入力欄の幅を個別指定
    public string? InputWidth { get; init; }              // テキスト/数値入力の幅（例 "120px", "30%" など）
    public string? DropdownWidth { get; init; }           // TextWithDropdown 用のドロップダウン幅

    // この行に紐づく選択ダイアログ
    public PickerType Picker { get; init; } = PickerType.None;
}

