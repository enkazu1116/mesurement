using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace MeasurementSystemAPI;

/**
 * アプリの動作に必要なマスタデータ（コード値・ロール・サッシメーカー）。
 * 旧 dump（mss_db_20261105）の値を移したもの。業務データ（顧客・現場・テンプレート等）は含めない。
 * 値を変える場合は、ここを編集して新しいマイグレーションを追加する（EF Core が差分の INSERT/UPDATE を生成する）。
 */
public partial class ApplicationDbContext
{
    private const string SeedUser = "migration";
    private static readonly DateTime SeedAt = new(2026, 12, 11, 0, 0, 0, DateTimeKind.Unspecified);

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MRole>().HasData(
            Role(1, "ROLE_WORKER"),
            Role(2, "ROLE_MANAGER"));

        modelBuilder.Entity<MCode>().HasData(
            Code("window_type", "0", "引き違い"),
            Code("window_type", "1", "FIX"),
            Code("window_type", "2", "ドア"),
            Code("window_type", "3", "すべり出し"),
            Code("existence", "0", "有"),
            Code("existence", "1", "無"),
            Code("quantity", "0", "少"),
            Code("quantity", "1", "普"),
            Code("quantity", "2", "多"),
            Code("status", "1", "未着工"),
            Code("status", "2", "着工中"),
            Code("status", "3", "完工"),
            Code("direction", "1", "右吊元(R)"),
            Code("direction", "2", "左吊元(L)"));

        // 削除済み（DeleteFlag=true）のメーカーも ID を保つために残す
        modelBuilder.Entity<MSashManufacturer>().HasData(
            Maker(1, "三協", deleted: false),
            Maker(2, "東邦", deleted: true),
            Maker(3, "明治", deleted: true),
            Maker(4, "伊達", deleted: true),
            Maker(5, "LIXIL", deleted: false),
            Maker(6, "アイシン", deleted: true),
            Maker(7, "YKK", deleted: false),
            Maker(8, "FVR", deleted: true));
    }

    private static MRole Role(int id, string name) => new()
    {
        Id = id,
        Name = name,
        DeleteFlag = false,
        InsertUser = SeedUser,
        InsertDateTime = SeedAt,
        UpdateUser = SeedUser,
        UpdateDateTime = SeedAt,
    };

    private static MCode Code(string type, string value, string name) => new()
    {
        Type = type,
        Value = value,
        Name = name,
        DeleteFlag = false,
        InsertUser = SeedUser,
        InsertDateTime = SeedAt,
        UpdateUser = SeedUser,
        UpdateDateTime = SeedAt,
    };

    private static MSashManufacturer Maker(int id, string name, bool deleted) => new()
    {
        Id = id,
        Name = name,
        DeleteFlag = deleted,
        InsertUser = SeedUser,
        InsertDateTime = SeedAt,
        UpdateUser = SeedUser,
        UpdateDateTime = SeedAt,
    };
}
