using MeasurementSystemAPI.Models.Database;
using Microsoft.Extensions.DependencyInjection;

namespace MeasurementSystemAPI.Tests;

/**
 * 階層マスタを必要とする統合テスト用の共通DBデータ
 */
public sealed record FloorPlanHierarchyIds(
    int CustomerId,
    int SiteId,
    int BuildingId,
    int FloorId,
    int RoomId,
    int FloorPlanId
);

public static class TestDatabaseSeed
{
    /**
     * 顧客から平面図までの必須親データを登録して各IDを返す
     */
    public static async Task<FloorPlanHierarchyIds> SeedFloorPlanHierarchyAsync(
        ApiTestFactory factory)
    {
        var now = new DateTime(2026, 1, 1);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var customer = new MCustomer
        {
            Name = "テスト顧客",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var site = new MSite
        {
            Customer = customer,
            Name = "テスト現場",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var building = new MBuilding
        {
            Site = site,
            BuildingNumber = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var floor = new MFloor
        {
            Building = building,
            FloorNumber = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var room = new MRoom
        {
            Floor = floor,
            RoomNumber = 1,
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        var floorPlan = new MFloorPlan
        {
            Room = room,
            WallNumber = 4,
            EntrancePositionNumber = 1,
            Name = "テスト平面図",
            DeleteFlag = false,
            InsertUser = "test-seed",
            InsertDateTime = now,
            UpdateUser = "test-seed",
            UpdateDateTime = now
        };
        db.MFloorPlans.Add(floorPlan);
        await db.SaveChangesAsync();

        return new FloorPlanHierarchyIds(
            customer.Id,
            site.Id,
            building.Id,
            floor.Id,
            room.Id,
            floorPlan.Id);
    }
}
