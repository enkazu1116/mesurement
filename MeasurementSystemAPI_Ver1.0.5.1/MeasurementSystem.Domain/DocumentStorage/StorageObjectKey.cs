using MeasurementSystem.Domain.Common;

namespace MeasurementSystem.Domain.DocumentStorage;

/// <summary>
/// 図面 PDF や窓写真のオブジェクトストレージキーを安全に組み立てる値オブジェクト。
/// パストラバーサル（.. や先頭スラッシュ）を拒否する。
/// </summary>
public sealed record StorageObjectKey
{
    public string Value { get; }

    private StorageObjectKey(string value) => Value = value;

    public static StorageObjectKey ForFloorPdf(FloorId floorId, string safeFileName)
    {
        ArgumentNullException.ThrowIfNull(floorId);
        var sanitized = ValidateSegment(safeFileName, nameof(safeFileName));
        return new StorageObjectKey($"floor-pdfs/{floorId.Value}/{sanitized}");
    }

    public static StorageObjectKey ForWindowPhoto(WindowId windowId, string safeFileName)
    {
        ArgumentNullException.ThrowIfNull(windowId);
        var sanitized = ValidateSegment(safeFileName, nameof(safeFileName));
        return new StorageObjectKey($"WindowPhotos/{windowId.Value}/{sanitized}");
    }

    private static string ValidateSegment(string segment, string paramName)
    {
        if (string.IsNullOrWhiteSpace(segment))
        {
            throw new DomainValidationException("STORAGE_KEY_INVALID", $"{paramName} は空にできません。");
        }

        var trimmed = segment.Trim();
        if (trimmed.Contains("..", StringComparison.Ordinal) ||
            trimmed.Contains('/', StringComparison.Ordinal) ||
            trimmed.Contains('\\', StringComparison.Ordinal))
        {
            throw new DomainValidationException("STORAGE_KEY_INVALID", $"不正なファイル名が含まれています: {segment}");
        }

        return trimmed;
    }

    public override string ToString() => Value;
}
