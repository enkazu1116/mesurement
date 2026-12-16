using MeasurementApp.Models;

namespace MeasurementApp.Features.Navigator;

/// <summary>
/// Navigator 機能スライスの進捗集計ロジック（純粋関数・単体テスト可能）。
/// </summary>
public static class NavigatorProgressCalculator
{
    public static bool IsRoomComplete(RoomViewModel room)
        => room.WindowNum > 0 && room.CompleteNum >= room.WindowNum;

    public static string FormatDate(string? value)
        => string.IsNullOrWhiteSpace(value) ? "-" : value;

    public static void BuildProgressCache(
        IEnumerable<SiteViewModel> allSites,
        IReadOnlyDictionary<int, List<BuildingViewModel>> buildingsBySiteId,
        IReadOnlyDictionary<int, List<FloorViewModel>> floorsByBuildingId,
        IDictionary<int, MeasurementProgress> siteProgressBySiteId,
        IDictionary<int, MeasurementProgress> buildingProgressByBuildingId,
        IDictionary<int, MeasurementProgress> floorProgressByFloorId)
    {
        foreach (var site in allSites)
        {
            var siteBuildings = buildingsBySiteId.GetValueOrDefault(site.Id) ?? new List<BuildingViewModel>();
            var siteProgress = new MeasurementProgress { TotalSites = 1 };

            foreach (var building in siteBuildings)
            {
                var buildingFloors = floorsByBuildingId.GetValueOrDefault(building.Id) ?? new List<FloorViewModel>();
                var buildingProgress = new MeasurementProgress { TotalFloors = buildingFloors.Count };

                foreach (var floor in buildingFloors)
                {
                    var rooms = floor.Rooms?.Where(x => x.Id != 0).OrderBy(x => x.RoomNumber).ToList()
                                ?? new List<RoomViewModel>();
                    var completedRooms = rooms.Count(IsRoomComplete);
                    var floorProgress = new MeasurementProgress
                    {
                        TotalRooms = rooms.Count,
                        CompletedRooms = completedRooms,
                        TotalFloors = 1,
                        CompletedFloors = rooms.Count > 0 && completedRooms == rooms.Count ? 1 : 0
                    };

                    floorProgressByFloorId[floor.Id] = floorProgress;

                    buildingProgress.TotalRooms += floorProgress.TotalRooms;
                    buildingProgress.CompletedRooms += floorProgress.CompletedRooms;
                    buildingProgress.CompletedFloors += floorProgress.IsComplete ? 1 : 0;
                }

                buildingProgressByBuildingId[building.Id] = buildingProgress;

                siteProgress.TotalFloors += buildingProgress.TotalFloors;
                siteProgress.CompletedFloors += buildingProgress.CompletedFloors;
                siteProgress.TotalRooms += buildingProgress.TotalRooms;
                siteProgress.CompletedRooms += buildingProgress.CompletedRooms;
            }

            siteProgress.CompletedSites = siteProgress.IsComplete ? 1 : 0;
            siteProgressBySiteId[site.Id] = siteProgress;
        }
    }

    public static MeasurementProgress CalculateCustomerProgress(
        IReadOnlyList<SiteViewModel> visibleSites,
        IReadOnlyDictionary<int, MeasurementProgress> siteProgressBySiteId)
    {
        var progress = new MeasurementProgress { TotalSites = visibleSites.Count };
        foreach (var site in visibleSites)
        {
            var siteProgress = siteProgressBySiteId.TryGetValue(site.Id, out var sp)
                ? sp
                : new MeasurementProgress();
            progress.TotalRooms += siteProgress.TotalRooms;
            progress.CompletedRooms += siteProgress.CompletedRooms;
            progress.TotalFloors += siteProgress.TotalFloors;
            progress.CompletedFloors += siteProgress.CompletedFloors;
            if (siteProgress.IsComplete)
            {
                progress.CompletedSites++;
            }
        }

        return progress;
    }
}
