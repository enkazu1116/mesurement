using MeasurementApp.Features.Navigator;
using MeasurementApp.Models;

namespace MeasurementApp.Server.Tests;

public sealed class NavigatorVerticalSliceTests
{
    [Fact]
    public void BuildProgressCache_rolls_up_rooms_floors_buildings_sites_and_customer()
    {
        var sites = new List<SiteViewModel>
        {
            new() { Id = 10, Code = "S1", Name = "現場A" },
            new() { Id = 11, Code = "S2", Name = "現場B" }
        };
        var buildingsBySiteId = new Dictionary<int, List<BuildingViewModel>>
        {
            [10] = new() { new BuildingViewModel { Id = 20, BuildingNumber = 1 } },
            [11] = new() { new BuildingViewModel { Id = 21, BuildingNumber = 2 } }
        };
        var floorsByBuildingId = new Dictionary<int, List<FloorViewModel>>
        {
            [20] = new()
            {
                new FloorViewModel
                {
                    Id = 30,
                    FloorNumber = 1,
                    Rooms = new List<RoomViewModel>
                    {
                        new() { Id = 1, RoomNumber = 101, WindowNum = 3, CompleteNum = 3 },
                        new() { Id = 2, RoomNumber = 102, WindowNum = 2, CompleteNum = 2 }
                    }
                }
            },
            [21] = new()
            {
                new FloorViewModel
                {
                    Id = 31,
                    FloorNumber = 1,
                    Rooms = new List<RoomViewModel>
                    {
                        new() { Id = 3, RoomNumber = 201, WindowNum = 4, CompleteNum = 1 }
                    }
                }
            }
        };

        var siteProgress = new Dictionary<int, MeasurementProgress>();
        var buildingProgress = new Dictionary<int, MeasurementProgress>();
        var floorProgress = new Dictionary<int, MeasurementProgress>();

        NavigatorProgressCalculator.BuildProgressCache(
            sites, buildingsBySiteId, floorsByBuildingId,
            siteProgress, buildingProgress, floorProgress);

        Assert.True(floorProgress[30].IsComplete);
        Assert.False(floorProgress[31].IsComplete);
        Assert.Equal(1, buildingProgress[20].CompletedFloors);
        Assert.Equal(0, buildingProgress[21].CompletedFloors);
        Assert.True(siteProgress[10].IsComplete);
        Assert.False(siteProgress[11].IsComplete);

        var customerProgress = NavigatorProgressCalculator.CalculateCustomerProgress(sites, siteProgress);
        Assert.Equal(2, customerProgress.TotalSites);
        Assert.Equal(1, customerProgress.CompletedSites);
        Assert.Equal(3, customerProgress.TotalRooms);
        Assert.Equal(2, customerProgress.CompletedRooms);
    }

    [Fact]
    public void FilterSites_handles_fullwidth_space_keywords_and_status_flags()
    {
        var sites = new List<SiteViewModel>
        {
            new() { Id = 1, Code = "S001", Name = "新宿 マンション改修", Complete = false },
            new() { Id = 2, Code = "S002", Name = "渋谷 オフィスビル", Complete = true }
        };

        var keywords = NavigatorSearchFilter.GetKeywords("新宿　改修");
        var filtered = NavigatorSearchFilter.FilterSites(sites, keywords, showInProgress: true, showCompleted: false);

        var only = Assert.Single(filtered);
        Assert.Equal(1, only.Id);

        var completedOnly = NavigatorSearchFilter.FilterSites(sites, Array.Empty<string>(), showInProgress: false, showCompleted: true);
        Assert.Equal(2, Assert.Single(completedOnly).Id);
    }
}
