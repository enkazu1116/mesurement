
using MeasurementApp.Models.Dto;
using System.Collections.Generic;

namespace MeasurementApp.Models;

public static class RowDefinitions
{
    /// <summary>
    /// 並び順をここで一元管理します。
    /// </summary>
    public static List<RowDef> Create(WindowDetailDto WindowDetail)
    {
        return new()
        {
            // 文字列（選択ダイアログ）
            new() { Label="メーカ", Diagram = "front", RowId="my_row1", Property=nameof(WindowDetail.Manufacturer), Kind=FieldKind.Text, InputWidth="100px", DropdownWidth="100px",
                    Picker=PickerType.Manufacturer },

            // 文字列
            new() { Label="符号", Diagram = "front", RowId="my_row2", Property=nameof(WindowDetail.ModelNumber), Kind=FieldKind.Text, InputWidth="150px" },
            new() { Label="窓種", Diagram = "front", RowId="my_row3", Property=nameof(WindowDetail.WindowType1), Kind=FieldKind.Text, InputWidth="80px", HasHelp=true,
                    Picker=PickerType.WindowType},

            // 文字列（ヘルプ、選択ダイアログ）
            new() { Label="開き勝手", Diagram = "front", RowId="row_Direction", Property=nameof(WindowDetail.Direction), Kind=FieldKind.Text, HasHelp=false, InputWidth="120px",
                    Picker=PickerType.Direction },

            // 数値 枠見込み
            new() { Group="枠見込", Id="WM", Diagram="side", Label="WM", LabelShort="WM", RowId="row_WM", Property=nameof(WindowDetail.Wm), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            //new() { Id="AN", Diagram="side", Label="アングル見込:AN", RowId="row_AN", Property=nameof(WindowDetail.An), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },

            // 数値（W系）※測定ボタンあり
            new() { Group="W", Group2="上", Id="W1", Diagram = "front", Label="W1", LabelShort="W1", RowId="row_W1", Property=nameof(WindowDetail.W1), Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="W", Group2="中", Id="W2", Diagram = "front", Label="W2", LabelShort="W2", RowId="row_W2", Property=nameof(WindowDetail.W2), Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="W", Group2="下", Id="W3", Diagram = "front", Label="W3", LabelShort="W3", RowId="row_W3", Property=nameof(WindowDetail.W3), Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },

            //new() { Label="方立", RowId="row_Verical1", Property=nameof(WindowDetail.Vertical1), Kind=FieldKind.Text, InputWidth="220px" },

            // 数値（H系）※測定ボタンあり
            new() { Group="H", Group2="左", Id="H1", Diagram = "front", Label="H1", LabelShort="H1", RowId="row_H1", Property=nameof(WindowDetail.H1), Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="H", Group2="中", Id="H2", Diagram = "front", Label="H2", LabelShort="H2", RowId="row_H2", Property=nameof(WindowDetail.H2), Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="H", Group2="右", Id="H3", Diagram = "front", Label="H3", LabelShort="H3", RowId="row_H3", Property=nameof(WindowDetail.H3), Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },

            // 文字列
            //new() { Label="無目", RowId="row_Transom", Property=nameof(WindowDetail.Transom), Kind=FieldKind.Text, InputWidth="120px" },

            // 数値
            new() { Group="内部幅", Group2="上", Id="NW1", Diagram = "top",  Label="内部幅上:NW1", LabelShort="NW1", RowId="row_NW1",   Property=nameof(WindowDetail.Nw1),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="内部幅", Group2="中", Id="NW2", Diagram = "top",  Label="内部幅中:NW2", LabelShort="NW2", RowId="row_NW2",   Property=nameof(WindowDetail.Nw2),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="内部幅", Group2="下", Id="NW3", Diagram = "top",  Label="内部幅下:NW3", LabelShort="NW3", RowId="row_NW3",   Property=nameof(WindowDetail.Nw3),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="内部高", Group2="左", Id="NH1", Diagram = "side", Label="内部高左:NH1", LabelShort="NH1", RowId="row_NH1",   Property=nameof(WindowDetail.Nh1),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="内部高", Group2="中", Id="NH2", Diagram = "side", Label="内部高中:NH2", LabelShort="NH2", RowId="row_NH2",   Property=nameof(WindowDetail.Nh2),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="内部高", Group2="右", Id="NH3", Diagram = "side", Label="内部高右:NH3", LabelShort="NH3", RowId="row_NH3",   Property=nameof(WindowDetail.Nh3),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="外部幅", Group2="上", Id="GW1", Diagram = "top",  Label="外部幅上:GW1", LabelShort="GW1", RowId="row_GW1",   Property=nameof(WindowDetail.Gw1),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="外部幅", Group2="中", Id="GW2", Diagram = "top",  Label="外部幅中:GW2", LabelShort="GW2", RowId="row_GW2",   Property=nameof(WindowDetail.Gw2),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="外部幅", Group2="下", Id="GW3", Diagram = "top",  Label="外部幅下:GW3", LabelShort="GW3", RowId="row_GW3",   Property=nameof(WindowDetail.Gw3),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="外部高", Group2="左", Id="GH1", Diagram = "side", Label="外部高左:GH1", LabelShort="GH1", RowId="row_GH1",   Property=nameof(WindowDetail.Gh1),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="外部高", Group2="中", Id="GH2", Diagram = "side", Label="外部高中:GH2", LabelShort="GH2", RowId="row_GH2",   Property=nameof(WindowDetail.Gh2),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },
            new() { Group="外部高", Group2="右", Id="GH3", Diagram = "side", Label="外部高右:GH3", LabelShort="GH3", RowId="row_GH3",   Property=nameof(WindowDetail.Gh3),                            Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },

            new() { Group="内部高", Group2="腰", Id="NK",  Diagram = "side", Label="内部腰高さ:NK", LabelShort="NK", RowId="row_NK",    Property=nameof(WindowDetail.FloorHeight),                    Kind=FieldKind.Number, HasHelp=false, HasMeasure=true, InputWidth="80px" },

            // 数値（その他）
            new() { Group="内部額縁", Group2="上見込", Id="ND1-1", Diagram = "side", Label="上額縁見込:ND1-1", LabelShort="ND1-1", RowId="row_ND11",  Property=nameof(WindowDetail.Nd11), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部額縁", Group2="上見付", Id="ND1-2", Diagram = "side", Label="上額縁見付:ND1-2", LabelShort="ND1-2", RowId="row_ND12",  Property=nameof(WindowDetail.Nd12), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部額縁", Group2="下見込", Id="ND2-1", Diagram = "side", Label="下額縁見込:ND2-1", LabelShort="ND2-1", RowId="row_ND21",  Property=nameof(WindowDetail.Nd21), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部額縁", Group2="下見付", Id="ND2-2", Diagram = "side", Label="下額縁見付:ND2-2", LabelShort="ND2-2", RowId="row_ND22",  Property=nameof(WindowDetail.Nd22), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部額縁", Group2="左見込", Id="ND3-1", Diagram = "top",  Label="左額縁見込:ND3-1", LabelShort="ND3-1", RowId="row_ND31",  Property=nameof(WindowDetail.Nd31), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部額縁", Group2="左見付", Id="ND3-2", Diagram = "top",  Label="左額縁見付:ND3-2", LabelShort="ND3-2", RowId="row_ND32",  Property=nameof(WindowDetail.Nd32), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部額縁", Group2="左見込", Id="ND4-1", Diagram = "top",  Label="左額縁見込:ND4-1", LabelShort="ND4-1", RowId="row_ND41",  Property=nameof(WindowDetail.Nd41), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部額縁", Group2="左見付", Id="ND4-2", Diagram = "top",  Label="左額縁見付:ND4-2", LabelShort="ND4-2", RowId="row_ND42",  Property=nameof(WindowDetail.Nd42), Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },

            new() { Group="内部チリ", Group2="上", Id="NC1", Diagram = "side", Label="内部チリ上：NC1", LabelShort="NC1", RowId="row_NC1", Property=nameof(WindowDetail.InternalShiftTop),               Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部チリ", Group2="下", Id="NC2", Diagram = "side", Label="内部チリ下：NC2", LabelShort="NC2", RowId="row_NC2", Property=nameof(WindowDetail.InternalShiftBottom),            Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部チリ", Group2="左", Id="NC3", Diagram = "top",  Label="内部チリ左：NC3", LabelShort="NC3", RowId="row_NC3", Property=nameof(WindowDetail.InternalShiftLeft),              Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="内部チリ", Group2="右", Id="NC4", Diagram = "top",  Label="内部チリ右：NC4", LabelShort="NC4", RowId="row_NC4", Property=nameof(WindowDetail.InternalShiftRight),             Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },

            new() { Group="外部チリ", Group2="上", Id="GC1", Diagram = "side", Label="外部チリ上:GC1", LabelShort="GC1",   RowId="row_GC1", Property=nameof(WindowDetail.ExternalShiftTop),               Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="外部チリ", Group2="下", Id="GC2", Diagram = "side", Label="外部チリ下:GC2", LabelShort="GC2",   RowId="row_GC2", Property=nameof(WindowDetail.ExternalShiftBottom),            Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="外部チリ", Group2="左", Id="GC3", Diagram = "top",  Label="外部チリ左:GC3", LabelShort="GC3",   RowId="row_GC3", Property=nameof(WindowDetail.ExternalShiftLeft),              Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="外部チリ", Group2="右", Id="GC4", Diagram = "top",  Label="外部チリ右:GC4", LabelShort="GC4",   RowId="row_GC4", Property=nameof(WindowDetail.ExternalShiftRight),             Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },

            new() { Group="外部ダキ", Group2="上", Id="GD1", Diagram = "side", Label="外部ダキ上:GD1", LabelShort="GD1",   RowId="row_GD1", Property=nameof(WindowDetail.GdUp),                           Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="外部ダキ", Group2="下", Id="GD2", Diagram = "side", Label="外部ダキ下:GD2", LabelShort="GD2",   RowId="row_GD2", Property=nameof(WindowDetail.GdWateredgeOverhang),                       Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="外部ダキ", Group2="左", Id="GD3", Diagram = "top",  Label="外部ダキ左:GD3", LabelShort="GD3",   RowId="row_GD3", Property=nameof(WindowDetail.GdLeft),                         Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },
            new() { Group="外部ダキ", Group2="右", Id="GD4", Diagram = "top",  Label="外部ダキ右:GD4", LabelShort="GD4",   RowId="row_GD4", Property=nameof(WindowDetail.GdRight),                        Kind=FieldKind.Number, HasHelp=false, InputWidth="80px" },

            new() { Label="備考", Diagram = "front", RowId="row_Remarks", Property=nameof(WindowDetail.Remarks), Kind=FieldKind.TextArea, InputWidth="150px" },
        };
    }
}
