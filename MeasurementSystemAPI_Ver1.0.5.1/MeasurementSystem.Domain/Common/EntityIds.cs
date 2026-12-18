namespace MeasurementSystem.Domain.Common;

internal static class EntityIdGuard
{
    public static int ValidatePositive(int value, string typeName)
    {
        if (value <= 0)
        {
            throw new DomainValidationException(
                "ENTITY_ID_INVALID",
                $"{typeName} は 1 以上の整数である必要があります。（指定値: {value}）");
        }

        return value;
    }
}

/// <summary>
/// 正の整数キーを持つエンティティ識別子の基底型。
/// ID の取り違えをコンパイル時に防ぐ。
/// </summary>
public abstract record EntityId<TSelf>(int Value)
    where TSelf : EntityId<TSelf>
{
    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public sealed record CustomerId : EntityId<CustomerId>
{
    private CustomerId(int value)
        : base(value) { }

    public static CustomerId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(CustomerId)));
}

public sealed record SiteId : EntityId<SiteId>
{
    private SiteId(int value)
        : base(value) { }

    public static SiteId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(SiteId)));
}

public sealed record BuildingId : EntityId<BuildingId>
{
    private BuildingId(int value)
        : base(value) { }

    public static BuildingId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(BuildingId)));
}

public sealed record FloorId : EntityId<FloorId>
{
    private FloorId(int value)
        : base(value) { }

    public static FloorId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(FloorId)));
}

public sealed record RoomId : EntityId<RoomId>
{
    private RoomId(int value)
        : base(value) { }

    public static RoomId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(RoomId)));
}

public sealed record FloorPlanId : EntityId<FloorPlanId>
{
    private FloorPlanId(int value)
        : base(value) { }

    public static FloorPlanId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(FloorPlanId)));
}

public sealed record WindowId : EntityId<WindowId>
{
    private WindowId(int value)
        : base(value) { }

    public static WindowId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(WindowId)));
}

public sealed record UserId : EntityId<UserId>
{
    private UserId(int value)
        : base(value) { }

    public static UserId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(UserId)));
}

public sealed record RoleId : EntityId<RoleId>
{
    private RoleId(int value)
        : base(value) { }

    public static RoleId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(RoleId)));
}

public sealed record WindowPhotoId : EntityId<WindowPhotoId>
{
    private WindowPhotoId(int value)
        : base(value) { }

    public static WindowPhotoId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(WindowPhotoId)));
}

public sealed record FloorPdfId : EntityId<FloorPdfId>
{
    private FloorPdfId(int value)
        : base(value) { }

    public static FloorPdfId Create(int value) => new(EntityIdGuard.ValidatePositive(value, nameof(FloorPdfId)));
}
