using MeasurementApp.Components.Dialog;
using MeasurementApp.Components.Dialog._Common;
using MeasurementApp.Components.Dialog.Assign;
using MeasurementApp.Components.Dialog.Building;
using MeasurementApp.Components.Dialog.Customer;
using MeasurementApp.Components.Dialog.Floor;
using MeasurementApp.Components.Dialog.Room;
using MeasurementApp.Components.Dialog.Site;
using MeasurementApp.Components.Dialog.UserMaster;
using MeasurementApp.Components.Dialog.WindowLayout;
using MeasurementApp.Models;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using Radzen;

namespace MeasurementApp.Components.Pages;

public partial class Navigator : IDisposable
{

    private readonly Dictionary<int, List<SiteViewModel>> sitesByCustomerId = new();
    private readonly Dictionary<int, List<BuildingViewModel>> buildingsBySiteId = new();
    private readonly Dictionary<int, List<FloorViewModel>> floorsByBuildingId = new();
    private readonly Dictionary<int, MeasurementProgress> siteProgressBySiteId = new();
    private readonly Dictionary<int, MeasurementProgress> buildingProgressByBuildingId = new();
    private readonly Dictionary<int, MeasurementProgress> floorProgressByFloorId = new();
    private readonly Dictionary<int, string> assignedUsersLabelBySiteId = new();
    private readonly HashSet<int> expandedCustomerIds = new();

    private List<CustomerViewModel> customers = new();
    private List<CustomerViewModel> filteredCustomers = new();
    private List<BuildingViewModel> buildings = new();
    private List<FloorViewModel> floors = new();
    private List<RoomViewModel> visibleRooms = new();

    private CustomerViewModel? selectedCustomer;
    private SiteViewModel? selectedSite;
    private BuildingViewModel? selectedBuilding;
    private FloorViewModel? selectedFloor;

    private string customerSearchText = string.Empty;
    private string siteSearchText = string.Empty;
    private bool showInProgress = true;
    private bool showCompleted = false;
    private bool isLoading = true;
    private bool isUploadingFloorPdf = false;
    private bool isCustomerSitePanelCollapsed = false;

    private void ToggleCustomerSitePanel()
    {
        isCustomerSitePanelCollapsed = !isCustomerSitePanelCollapsed;
    }

    [CascadingParameter(Name = "PageName")] protected EventCallback<string> SetPageTitle { get; set; }
    [CascadingParameter(Name = "FooterDisp")] protected EventCallback<bool> SetFooterDisp { get; set; }

    private bool HasSearchText => !string.IsNullOrWhiteSpace(customerSearchText) || !string.IsNullOrWhiteSpace(siteSearchText);

    private string CurrentPathText
        => $"{GetCustomerLabel()} {GetSiteLabel()} {GetBuildingLabel(selectedBuilding)} {GetFloorLabel()}";

    private string BuildingsCountLabel => selectedSite is null ? "未選択" : $"{buildings.Count} 件";
    private string FloorsCountLabel => selectedBuilding is null ? "未選択" : $"{floors.Count} 件";
    private string RoomsCountLabel => selectedFloor is null ? "未選択" : $"{visibleRooms.Count} 件";

    protected override async Task OnInitializedAsync()
    {
        HeaderService.BackClicked += GoBack;
        NavigationManager.LocationChanged += OnLocationChanged;

        await SetPageTitle.InvokeAsync("顧客 / 現場 / 棟 / 階層 / 部屋ナビ");
        await SetFooterDisp.InvokeAsync(false);

        await LoadAllAsync();
    }

    string GetLoadingMessage()
    {
        if (isUploadingFloorPdf) return "PDFアップロード中です…";
        if (isLoading) return "データを更新中です…";
        return "";
    }

    private async Task LoadAllAsync()
    {
        isLoading = true;
        StateHasChanged();
        await Task.Yield();

        try
        {
            customerSearchText = HeaderService.CustomerSearchText;
            siteSearchText = HeaderService.SiteSearchText;
            showInProgress = HeaderService.ShowInProgress;
            showCompleted = HeaderService.ShowCompleted;

            customers = (await CustomerService.GetCustomers() ?? new List<CustomerViewModel>())
                .OrderBy(x => x.Code)
                .ThenBy(x => x.Name)
                .ToList();

            sitesByCustomerId.Clear();
            buildingsBySiteId.Clear();
            floorsByBuildingId.Clear();
            siteProgressBySiteId.Clear();
            buildingProgressByBuildingId.Clear();
            floorProgressByFloorId.Clear();
            assignedUsersLabelBySiteId.Clear();

            var siteTasks = customers.Select(async customer => new
            {
                customer.Id,
                Sites = (await SiteService.GetSites(customer.Id) ?? new List<SiteViewModel>())
                    .OrderBy(x => x.Code)
                    .ThenBy(x => x.Name)
                    .ToList()
            }).ToList();

            var siteResults = await Task.WhenAll(siteTasks);
            foreach (var result in siteResults)
            {
                sitesByCustomerId[result.Id] = result.Sites;
            }

            var allSites = siteResults.SelectMany(x => x.Sites).ToList();

            var users = await UserService.GetUsers() ?? new List<MeasurementApp.Models.Dto.UserDto>();
            var assignedSiteIdsMap = await UserSiteService.GetAssignedSiteIdsMapAsync(users.Select(x => x.Id));
            foreach (var site in allSites)
            {
                var names = users
                    .Where(u => assignedSiteIdsMap.TryGetValue(u.Id, out var ids) && ids.Contains(site.Id))
                    .Select(u => string.IsNullOrWhiteSpace(u.Name) ? u.LoginId : u.Name!)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                assignedUsersLabelBySiteId[site.Id] = names.Count > 0 ? string.Join("、", names) : "未割当";
            }

            var buildingTasks = allSites.Select(async site => new
            {
                site.Id,
                Buildings = (await BuildingService.GetBuildings(site.Id) ?? new List<BuildingViewModel>())
                    .OrderBy(x => x.BuildingNumber)
                    .ThenBy(x => x.BuildingName)
                    .ToList()
            }).ToList();

            var buildingResults = await Task.WhenAll(buildingTasks);
            foreach (var result in buildingResults)
            {
                buildingsBySiteId[result.Id] = result.Buildings;
            }

            var allBuildings = buildingResults.SelectMany(x => x.Buildings).ToList();
            var floorTasks = allBuildings.Select(async building => new
            {
                building.Id,
                Floors = (await FloorService.GetFloors(building.Id) ?? new List<FloorViewModel>())
                    .OrderByDescending(x => x.FloorNumber)
                    .ToList()
            }).ToList();

            var floorResults = await Task.WhenAll(floorTasks);
            foreach (var result in floorResults)
            {
                floorsByBuildingId[result.Id] = result.Floors;
            }

            BuildProgressCache(allSites);
            await ApplySearchAsync(keepCurrentSelection: true);
            RestoreSelection();
        }
        finally
        {
            isLoading = false;
        }
    }


    private async Task OnLogoutClickAsync()
    {
        HeaderService.loginModel = new LoginViewModel();
        NavigationManager.NavigateTo("/", forceLoad: true);
    }

    private void BuildProgressCache(List<SiteViewModel> allSites)
    {
        foreach (var site in allSites)
        {
            var siteBuildings = buildingsBySiteId.GetValueOrDefault(site.Id) ?? new List<BuildingViewModel>();
            var siteProgress = new MeasurementProgress();
            siteProgress.TotalSites = 1;

            foreach (var building in siteBuildings)
            {
                var buildingFloors = floorsByBuildingId.GetValueOrDefault(building.Id) ?? new List<FloorViewModel>();
                var buildingProgress = new MeasurementProgress { TotalFloors = buildingFloors.Count };

                foreach (var floor in buildingFloors)
                {
                    var rooms = floor.Rooms?.Where(x => x.Id != 0).OrderBy(x => x.RoomNumber).ToList() ?? new List<RoomViewModel>();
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

    private async Task RefreshAllAsync() => await LoadAllAsync();

    private async Task ApplySearchAsync(bool keepCurrentSelection = true)
    {
        if (!showInProgress && !showCompleted)
        {
            showInProgress = true;
        }

        HeaderService.CustomerSearchText = customerSearchText ?? string.Empty;
        HeaderService.SiteSearchText = siteSearchText ?? string.Empty;
        HeaderService.ShowInProgress = showInProgress;
        HeaderService.ShowCompleted = showCompleted;

        var customerKeywords = GetKeywords(customerSearchText);
        var siteKeywords = GetKeywords(siteSearchText);
        var filtered = new List<CustomerViewModel>();

        expandedCustomerIds.Clear();
        foreach (var id in HeaderService.NavigatorExpandedCustomerIds)
        {
            expandedCustomerIds.Add(id);
        }

        foreach (var customer in customers)
        {
            var visibleSites = FilterSites(customer.Id, siteKeywords);
            var customerMatched = customerKeywords.Length == 0 || ContainsKeywords(customer.Code, customerKeywords) || ContainsKeywords(customer.Name, customerKeywords);

            if (customerMatched && (visibleSites.Count >= 0 || customerKeywords.Length > 0))
            {
                filtered.Add(customer);
                if (siteKeywords.Length > 0 || customerKeywords.Length > 0)
                {
                    expandedCustomerIds.Add(customer.Id);
                }
            }
        }

        filteredCustomers = filtered;
        SaveExpandedCustomers();

        if (!keepCurrentSelection)
        {
            ResetAllSelections();
            return;
        }

        if (selectedCustomer is not null && !filteredCustomers.Any(x => x.Id == selectedCustomer.Id))
        {
            ResetAllSelections();
            return;
        }

        if (selectedSite is not null)
        {
            var visibleSites = GetVisibleSites(selectedCustomer?.Id ?? 0);
            if (!visibleSites.Any(x => x.Id == selectedSite.Id))
            {
                ResetSiteAndBelow();
            }
        }

        await InvokeAsync(StateHasChanged);
    }

    private async Task ClearSearchAsync()
    {
        customerSearchText = string.Empty;
        siteSearchText = string.Empty;
        await ApplySearchAsync();
    }

    private void ExpandAllCustomers()
    {
        expandedCustomerIds.Clear();
        foreach (var customer in filteredCustomers)
        {
            expandedCustomerIds.Add(customer.Id);
        }
        SaveExpandedCustomers();
    }

    private void CollapseAllCustomers()
    {
        expandedCustomerIds.Clear();
        SaveExpandedCustomers();
    }

    private void ToggleCustomer(CustomerViewModel customer)
    {
        var previousCustomerId = selectedCustomer?.Id;
        selectedCustomer = customer;
        SetHeaderCustomer(customer);

        if (expandedCustomerIds.Contains(customer.Id))
        {
            expandedCustomerIds.Remove(customer.Id);
        }
        else
        {
            expandedCustomerIds.Add(customer.Id);
        }

        SaveExpandedCustomers();

        if (selectedSite is not null && previousCustomerId != customer.Id)
        {
            ResetSiteAndBelow();
        }
    }

    private void SelectSite(CustomerViewModel customer, SiteViewModel site)
    {
        selectedCustomer = customer;
        selectedSite = site;
        expandedCustomerIds.Add(customer.Id);
        SaveExpandedCustomers();

        ResetBuildingAndBelow();
        SetHeaderCustomer(customer);
        SetHeaderSite(site);

        buildings = (buildingsBySiteId.GetValueOrDefault(site.Id) ?? new List<BuildingViewModel>())
            .OrderBy(x => x.BuildingNumber)
            .ThenBy(x => x.BuildingName)
            .ToList();
    }

    private void SelectBuilding(BuildingViewModel building)
    {
        selectedBuilding = building;
        selectedFloor = null;
        visibleRooms.Clear();
        SetHeaderBuilding(building);
        HeaderService.NavigatorSelectedBuildingId = building.Id;
        HeaderService.NavigatorSelectedFloorId = 0;

        floors = (floorsByBuildingId.GetValueOrDefault(building.Id) ?? new List<FloorViewModel>())
            .OrderByDescending(x => x.FloorNumber)
            .ToList();
    }

    private void SelectFloor(FloorViewModel floor)
    {
        selectedFloor = floor;
        HeaderService.selFloorNumber = floor.FloorNumber;
        HeaderService.NavigatorSelectedFloorId = floor.Id;
        visibleRooms = floor.Rooms?
            .Where(x => x.Id != 0)
            // .Where(x => !IsRoomComplete(x))
            .OrderBy(x => x.RoomNumber)
            .ToList() ?? new List<RoomViewModel>();
    }

    private async Task OpenRoomDialogAsync(RoomViewModel room)
    {
        if (selectedFloor is null)
        {
            return;
        }

        HeaderService.selRoomViewModel = new RoomViewModel
        {
            Id = room.Id,
            RoomNumber = room.RoomNumber,
            CompleteNum = room.CompleteNum,
            WindowNum = room.WindowNum,
            UpdateDateTime = room.UpdateDateTime
        };
        HeaderService.selFloorNumber = selectedFloor.FloorNumber;
        HeaderService.NavigatorSelectedRoomId = room.Id;

        await DialogService.OpenAsync<WindowLayoutDialog>(
            $"部屋 {room.RoomNumber}",
            new Dictionary<string, object> { ["roomId"] = room.Id },
            new DialogOptions
            {
                Width = "85vw",
                Height = "100vh",
                Resizable = true,
                Draggable = true,
                CloseDialogOnOverlayClick = false,
            });

        await LoadAllAsync();
    }

    private void RestoreSelection()
    {
        if (HeaderService.selCustomerId > 0)
        {
            selectedCustomer = customers.FirstOrDefault(x => x.Id == HeaderService.selCustomerId);
            if (selectedCustomer is not null)
            {
                expandedCustomerIds.Add(selectedCustomer.Id);
                SaveExpandedCustomers();
            }
        }

        if (selectedCustomer is null || HeaderService.selSiteId <= 0)
        {
            return;
        }

        var sites = GetVisibleSites(selectedCustomer.Id);
        selectedSite = sites.FirstOrDefault(x => x.Id == HeaderService.selSiteId)
            ?? sitesByCustomerId.GetValueOrDefault(selectedCustomer.Id)?.FirstOrDefault(x => x.Id == HeaderService.selSiteId);

        if (selectedSite is null)
        {
            return;
        }

        SetHeaderCustomer(selectedCustomer);
        SetHeaderSite(selectedSite);
        buildings = (buildingsBySiteId.GetValueOrDefault(selectedSite.Id) ?? new List<BuildingViewModel>())
            .OrderBy(x => x.BuildingNumber)
            .ThenBy(x => x.BuildingName)
            .ToList();

        if (HeaderService.NavigatorSelectedBuildingId > 0)
        {
            selectedBuilding = buildings.FirstOrDefault(x => x.Id == HeaderService.NavigatorSelectedBuildingId)
                ?? buildings.FirstOrDefault(x => x.Id == HeaderService.selBuildingId);
        }
        else if (HeaderService.selBuildingId > 0)
        {
            selectedBuilding = buildings.FirstOrDefault(x => x.Id == HeaderService.selBuildingId);
        }

        if (selectedBuilding is null)
        {
            return;
        }

        SetHeaderBuilding(selectedBuilding);
        floors = (floorsByBuildingId.GetValueOrDefault(selectedBuilding.Id) ?? new List<FloorViewModel>())
            .OrderByDescending(x => x.FloorNumber)
            .ToList();

        if (HeaderService.NavigatorSelectedFloorId > 0)
        {
            selectedFloor = floors.FirstOrDefault(x => x.Id == HeaderService.NavigatorSelectedFloorId)
                ?? floors.FirstOrDefault(x => x.FloorNumber == HeaderService.selFloorNumber);
        }
        else if (HeaderService.selFloorNumber > 0)
        {
            selectedFloor = floors.FirstOrDefault(x => x.FloorNumber == HeaderService.selFloorNumber);
        }

        if (selectedFloor is not null)
        {
            visibleRooms = selectedFloor.Rooms?
                .Where(x => x.Id != 0)
                // .Where(x => !IsRoomComplete(x))
                .OrderBy(x => x.RoomNumber)
                .ToList() ?? new List<RoomViewModel>();
        }
    }

    private List<SiteViewModel> GetVisibleSites(int customerId)
    {
        var siteKeywords = GetKeywords(siteSearchText);
        return FilterSites(customerId, siteKeywords);
    }

    private List<SiteViewModel> FilterSites(int customerId, string[] siteKeywords)
    {
        if (!sitesByCustomerId.TryGetValue(customerId, out var sites) || sites is null)
        {
            return new List<SiteViewModel>();
        }

        var query = sites.AsEnumerable();
        query = query.Where(site => (showInProgress && !site.Complete) || (showCompleted && site.Complete));

        if (siteKeywords.Length > 0)
        {
            query = query.Where(site => ContainsKeywords(site.Code, siteKeywords) || ContainsKeywords(site.Name, siteKeywords));
        }

        return query.OrderBy(x => x.Code).ThenBy(x => x.Name).ToList();
    }

    private string GetAssignedUsersLabel(int siteId)
        => assignedUsersLabelBySiteId.TryGetValue(siteId, out var label) ? label : "未割当";

    private MeasurementProgress GetCustomerProgress(int customerId, IReadOnlyList<SiteViewModel> visibleSites)
    {
        var progress = new MeasurementProgress { TotalSites = visibleSites.Count };
        foreach (var site in visibleSites)
        {
            var siteProgress = GetSiteProgress(site.Id);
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

    private MeasurementProgress GetSiteProgress(int siteId)
        => siteProgressBySiteId.TryGetValue(siteId, out var progress) ? progress : new MeasurementProgress();

    private MeasurementProgress GetBuildingProgress(int buildingId)
        => buildingProgressByBuildingId.TryGetValue(buildingId, out var progress) ? progress : new MeasurementProgress();

    private MeasurementProgress GetFloorProgress(int floorId)
        => floorProgressByFloorId.TryGetValue(floorId, out var progress) ? progress : new MeasurementProgress();

    private static string[] GetKeywords(string? text)
    {
        var normalized = (text ?? string.Empty).Trim().Replace('　', ' ');
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return Array.Empty<string>();
        }

        return normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool ContainsKeywords(string? target, string[] keywords)
    {
        if (keywords.Length == 0)
        {
            return true;
        }

        var value = target ?? string.Empty;
        return keywords.All(k => value.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    private const long MaxFloorPdfSize = 30 * 1024 * 1024;

    private string GetFloorPdfPickerId(int floorId) => $"floorPdfPicker_{floorId}";

    private async Task TriggerFloorPdfPickerAsync(int floorId)
    {
        await JS.InvokeVoidAsync("filePicker.clickById", GetFloorPdfPickerId(floorId));
    }

    private async Task OnFloorPdfSelectedAsync(FloorViewModel floor, InputFileChangeEventArgs e)
    {
        var file = e.File;
        if (file is null)
        {
            return;
        }

        if (!file.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            await DialogService.Alert("PDFファイルのみアップロードできます。", "アップロードエラー");
            return;
        }

        try
        {
            isUploadingFloorPdf = true;
            StateHasChanged();

            using var content = new MultipartFormDataContent();
            using var streamContent = new StreamContent(file.OpenReadStream(MaxFloorPdfSize));

            streamContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");

            content.Add(streamContent, "file", file.Name);
            content.Add(new StringContent(floor.Id.ToString()), "floorId");
            content.Add(new StringContent(file.Name), "originalFileName");

            var response = await FloorPdfService.UploadFloorPdf(content);
            if (response is null || !response.IsSuccessStatusCode)
            {
                var detail = response is null ? string.Empty : await response.Content.ReadAsStringAsync();
                throw new Exception(string.IsNullOrWhiteSpace(detail) ? "PDFのアップロードに失敗しました。" : detail);
            }

            NotificationService.Notify(new NotificationMessage
            {
                Severity = NotificationSeverity.Success,
                Summary = "アップロード完了",
                Detail = $"{file.Name} をアップロードしました。",
                Duration = 4000
            });

            await LoadAllAsync();

            if (selectedBuilding is not null)
            {
                floors = (floorsByBuildingId.GetValueOrDefault(selectedBuilding.Id) ?? new List<FloorViewModel>())
                    .OrderByDescending(x => x.FloorNumber)
                    .ToList();

                selectedFloor = floors.FirstOrDefault(x => x.Id == floor.Id) ?? selectedFloor;
            }
        }
        catch (Exception ex)
        {
            await DialogService.Alert($"PDFアップロード中にエラーが発生しました。\n{ex.Message}", "エラー");
        }
        finally
        {
            isUploadingFloorPdf = false;
            StateHasChanged();
        }
    }

    private async Task OpenFloorPdfAsync(FloorViewModel floor)
    {
        if (!floor.HasPdf)
        {
            return;
        }

        try
        {

            var pdfUrl = await FloorPdfService.GetFloorPdfUrl(floor.Id);
            if (string.IsNullOrEmpty(pdfUrl))
            {
                return;
            }

            await JS.InvokeVoidAsync(
                "pdfHelper.openUrl",
                $"{pdfUrl}"
            );
        }
        catch (Exception ex)
        {
            await DialogService.Alert($"PDFを開けませんでした。\n{ex.Message}", "エラー");
        }
    }

    private static bool IsRoomComplete(RoomViewModel room)
        => room.WindowNum > 0 && room.CompleteNum >= room.WindowNum;

    private string GetCustomerLabel()
        => selectedCustomer is null ? "" : $"{selectedCustomer.Code} {selectedCustomer.Name}";

    private string GetSiteLabel()
        => selectedSite is null ? "" : $" ＞ 現場：{selectedSite.Code} {selectedSite.Name}";

    private string GetBuildingLabel(BuildingViewModel? building)
        => building is null ? "" : $" ＞ 棟：No.{building.BuildingNumber} {(string.IsNullOrWhiteSpace(building.BuildingName) ? string.Empty : building.BuildingName)}".Trim();

    private string GetFloorLabel()
        => selectedFloor is null ? "" : $" ＞ {selectedFloor.FloorNumber}F";

    private string DisplayDate(string? value)
        => string.IsNullOrWhiteSpace(value) ? "-" : value;

    private void ResetAllSelections()
    {
        selectedCustomer = null;
        ResetSiteAndBelow();
        HeaderService.selCustomerId = 0;
        HeaderService.selCustomerName = string.Empty;
    }

    private void ResetSiteAndBelow()
    {
        selectedSite = null;
        HeaderService.selSiteId = 0;
        HeaderService.selSiteName = string.Empty;
        ResetBuildingAndBelow();
    }

    private void ResetBuildingAndBelow()
    {
        selectedBuilding = null;
        selectedFloor = null;
        buildings.Clear();
        floors.Clear();
        visibleRooms.Clear();
        HeaderService.selBuildingId = 0;
        HeaderService.selBuildingNo = 0;
        HeaderService.selBuildingName = string.Empty;
        HeaderService.selFloorNumber = 0;
        HeaderService.NavigatorSelectedBuildingId = 0;
        HeaderService.NavigatorSelectedFloorId = 0;
        HeaderService.NavigatorSelectedRoomId = 0;
    }

    private void SaveExpandedCustomers()
    {
        HeaderService.NavigatorExpandedCustomerIds = expandedCustomerIds.OrderBy(x => x).ToList();
    }

    private void SetHeaderCustomer(CustomerViewModel customer)
    {
        HeaderService.selCustomerId = customer.Id;
        HeaderService.selCustomerName = customer.Name;
    }

    private void SetHeaderSite(SiteViewModel site)
    {
        HeaderService.selSiteId = site.Id;
        HeaderService.selSiteName = site.Name;
    }

    private void SetHeaderBuilding(BuildingViewModel building)
    {
        HeaderService.selBuildingId = building.Id;
        HeaderService.selBuildingNo = building.BuildingNumber;
        HeaderService.selBuildingName = building.BuildingName ?? string.Empty;
    }

    private async Task OpenWindowLayoutTemplatesAsync()
    {
        await DialogService.OpenAsync<WindowLayoutTemplateList>(
            "キープラン図テンプレートマスタ",
            null,
            new DialogOptions
            {
                Width = "100vw",
                Height = "100vh",
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true,
                CloseDialogOnOverlayClick = false,
                Style = "max-width: calc(100vw - 24px); width: calc(100vw - 24px); max-height: calc(100vh - 24px); height: calc(100vh - 24px);"
            });
    }

    private async Task OpenUserMasterDialogAsync()
    {
        await DialogService.OpenAsync<UserMasterDialog>(
            "ユーザー管理・現場割当て",
            null,
            new DialogOptions { Width = "60vw", Height = "90vh", Resizable = true, Draggable = true, CloseDialogOnOverlayClick = false });
    }

    private async Task OpenAssignUsersDialogAsync(SiteViewModel? site)
    {
        if (site is null)
        {
            return;
        }

        var result = await DialogService.OpenAsync<AssignUsersDialog>(
            "作業者割当て",
            new Dictionary<string, object?> { ["TargetSite"] = site },
            new DialogOptions
            {
                Width = "900px",
                Height = "80vh",
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true,
                CloseDialogOnOverlayClick = false
            });

        if (result is bool changed && changed)
        {
            await LoadAllAsync();
            await ApplySearchAsync();
        }
    }

    private async Task OpenAssignUsersDialogAsync()
    {
        if (selectedSite is null)
        {
            return;
        }

        var result = await DialogService.OpenAsync<AssignUsersDialog>(
            "作業者割当て",
            new Dictionary<string, object?> { ["TargetSite"] = selectedSite },
            new DialogOptions
            {
                Width = "900px",
                Height = "80vh",
                Resizable = true,
                Draggable = true,
                CloseDialogOnEsc = true,
                CloseDialogOnOverlayClick = false
            });

        if (result is bool changed && changed)
        {
            await LoadAllAsync();
            await ApplySearchAsync();
        }
    }

    private async Task OpenCustomerAddAsync()
    {
        var result = await DialogService.OpenAsync<CustomerAddDialog>(
            "顧客追加",
            new Dictionary<string, object?> { ["Source"] = new CustomerViewModel() },
            new DialogOptions { Width = "520px", Height = "auto", CloseDialogOnOverlayClick = false, Draggable = true });

        if (result is CustomerViewModel model)
        {
            var res = await CustomerService.AddCustomer(model.Code ?? string.Empty, model.Name);
            if (res != null && res.IsSuccessStatusCode)
            {
                await LoadAllAsync();
            }
        }
    }

    private async Task OpenCustomerEditAsync()
    {
        if (selectedCustomer is null) return;
        var result = await DialogService.OpenAsync<CustomerEditDialog>(
            "顧客編集",
            new Dictionary<string, object?> { ["Model"] = selectedCustomer },
            new DialogOptions { Width = "520px", Height = "auto", CloseDialogOnOverlayClick = false, Draggable = true });

        if (result != null)
        {
            await LoadAllAsync();
        }
    }

    private async Task OpenSiteAddAsync(CustomerViewModel? targetCustomer)
    {
        if (targetCustomer is null) {
            return;
        }

        var result = await DialogService.OpenAsync<SiteAddDialog>(
            $"[{targetCustomer.Name}] の現場を追加",
            new Dictionary<string, object?> { ["Source"] = new SiteViewModel() },
            new DialogOptions { Width = "520px", Height = "auto", CloseDialogOnOverlayClick = false, Draggable = true });

        if (result is SiteViewModel model)
        {
            var res = await SiteService.AddSite(targetCustomer.Id, model.Code, model.Name);
            if (res != null && res.IsSuccessStatusCode)
            {
                await LoadAllAsync();
            }
        }
    }

    private async Task OpenSiteEditAsync()
    {
        if (selectedSite is null) return;
        var result = await DialogService.OpenAsync<SiteEditDialog>(
            "現場編集",
            new Dictionary<string, object?> { ["Model"] = selectedSite },
            new DialogOptions { Width = "560px", Height = "auto", CloseDialogOnOverlayClick = false, Draggable = true });

        if (result != null)
        {
            await LoadAllAsync();
        }
    }

    private async Task OpenBuildingAddAsync()
    {
        if (selectedSite is null) return;
        var nextNo = buildings.Count == 0 ? 1 : buildings.Max(x => x.BuildingNumber) + 1;
        var result = await DialogService.OpenAsync<BuildingAddDialog>(
            "棟追加",
            new Dictionary<string, object?> { ["Source"] = new BuildingViewModel { BuildingNumber = nextNo } },
            new DialogOptions { Width = "560px", Height = "auto", CloseDialogOnOverlayClick = false, Draggable = true });

        if (result == null)
        {
            return;
        }

        if (result is BuildingViewModel model)
        {
            var res = await BuildingService.AddBuilding(selectedSite.Id, model.BuildingNumber, model.BuildingName ?? string.Empty);
            if (res != null && res.IsSuccessStatusCode)
            {
                await LoadAllAsync();
            }
        }
    }

    private async Task OpenBuildingEditAsync()
    {
        if (selectedBuilding is null) return;
        var result = await DialogService.OpenAsync<BuildingEditDialog>(
            "棟編集",
            new Dictionary<string, object?> { ["Model"] = selectedBuilding },
            new DialogOptions { Width = "560px", Height = "auto", CloseDialogOnOverlayClick = false, Draggable = true });

        if (result != null)
        {
            await LoadAllAsync();
        }
    }

    private async Task OpenBuildingCopyAsync()
    {
        if (selectedBuilding is null) return;
        var result = await DialogService.OpenAsync<BuildingCopyDialog>(
            "棟複写",
            new Dictionary<string, object>
            {
                ["Buildings"] = buildings,
                ["Source"] = selectedBuilding
            },
            new DialogOptions { Width = "460px", Height = "auto", CloseDialogOnOverlayClick = false, Draggable = true });

        if (result is BuildingCopyDialog.CopyResult r)
        {
            try
            {
                if (r.Mode == "insert" && r.AnchorBuildingNumber.HasValue)
                {
                    // 途中挿入（以降スライド＋複写）
                    await BuildingService.CopyBuildingInsertBefore(selectedBuilding.Id, r.NewBuildingNumber, r.AnchorBuildingNumber.Value, r.NewBuildingName);
                }
                else
                {
                    // 末尾に追加（指定番号で複写）
                    await BuildingService.CopyBuildingAppend(selectedBuilding.Id, r.NewBuildingNumber, r.NewBuildingName);
                }

                await LoadAllAsync();
            }
            catch (Exception ex)
            {
                await DialogService.Alert($"棟複写に失敗しました。\n{ex.Message}", "エラー");
            }
        }

    }

    private async Task OpenFloorAddAsync()
    {
        int newNumber = GetNextFloorNumber();

        /* 階層追加は確認なし（一度にまとめて追加する可能性があるので）
                dynamic? result;
        // 追加確認（階層情報が無い場合は確認なし）
        if (floors != null && floors.Count > 0)
        {
            result = await DialogService.OpenAsync<ConfirmDialog>(
                "確認",
                new Dictionary<string, object>
                {
                    ["Message"] = (RenderFragment)(b => b.AddMarkupContent(0, $"{newNumber}Fを追加します。<br>よろしいですか？<br>階層を変更したい場合は追加後に編集してください。")),
                    ["OkBtnStyle"] = ButtonStyle.Success,
                    ["OkText"] = "はい"
                },
                new DialogOptions { Width = "440px", Height = "auto", CloseDialogOnOverlayClick = true });

            if (result == null || result != true)
            {
                return;
            }
        }
        */
        try
        {
            await FloorService.AddFloor(selectedBuilding.Id, newNumber);
        }
        catch (Exception ex)
        {
            await DialogService.Alert($"階層の追加に失敗しました。\n{ex.Message}", "エラー");
        }

        await LoadAllAsync();
    }

    /// <summary>
    /// 次階層（最大+1）
    /// </summary>
    private int GetNextFloorNumber()
    {
        if (floors == null || floors.Count == 0)
        {
            return 1;
        }

        return floors.Max(r => r.FloorNumber) + 1;
    }

    private async Task OpenFloorEditAsync()
    {
        if (selectedFloor is null) return;
        var result = await DialogService.OpenAsync<FloorEditDialog>
    (
    "階編集",
    new Dictionary<string, object?>
    { ["Model"] = selectedFloor },
        new DialogOptions { Width = "520px", Height = "auto", CloseDialogOnOverlayClick = false, Draggable = true });

        if (result != null)
        {
            await LoadAllAsync();
        }
    }

    private async Task OpenFloorCopyAsync()
    {
        if (selectedFloor is null) return;
        var result = await DialogService.OpenAsync<FloorCopyDialog>
            (
            "階複写",
            new Dictionary<string, object>
            {
                ["Floors"] = floors,
                ["Source"] = selectedFloor
            },
                new DialogOptions { Width = "620px", Height = "auto", CloseDialogOnOverlayClick = false, Draggable = true });

        if (result == null)
        {
            return;
        }

        if (result is FloorCopyDialog.FloorCopyResult r)
        {
            try
            {
                if (r.Mode == "insert" && r.AnchorFloorNumber.HasValue)
                {
                    // 途中挿入（以降の階層番号を +1 でスライド → 新階層を作成）
                    await FloorService.CopyFloorInsertBefore(
                    buildingId: selectedBuilding.Id,
                    sourceFloorId: selectedFloor.Id,
                    newFloorNumber: r.NewFloorNumber,
                    anchorFloorNumber: r.AnchorFloorNumber.Value,
                    copyRooms: r.CopyRooms,
                    renumberRooms: r.RenumberRooms);
                }
                else
                {
                    // 末尾に追加（新階層番号で作成）
                    await FloorService.CopyFloorAppend(
                    sourceFloorId: selectedFloor.Id,
                    newFloorNumber: r.NewFloorNumber,
                    copyRooms: r.CopyRooms,
                    renumberRooms: r.RenumberRooms);
                }

                await LoadAllAsync();
            }
            catch (Exception ex)
            {
                await DialogService.Alert($"階複写に失敗しました。\n{ex.Message}", "エラー");
            }
        }
    }

    private async Task OpenRoomMasterAsync()
    {
        if (selectedBuilding is null || selectedFloor is null) return;
        var result = await DialogService.OpenAsync<RoomMasterDialog>
            (
            "部屋管理",
            new Dictionary<string, object?>
            { ["Building"] = selectedBuilding, ["Floor"] = selectedFloor },
                new DialogOptions { Width = "50vw", Height = "95vh", Resizable = true, Draggable = true, CloseDialogOnOverlayClick = false });

        if (result is bool changed && changed)
        {
            await LoadAllAsync();
        }
    }

    private void GoBack()
    {
        NavigationManager.NavigateTo("");
    }

    private void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        DisposeEvents();
    }

    private void DisposeEvents()
    {
        HeaderService.BackClicked -= GoBack;
        NavigationManager.LocationChanged -= OnLocationChanged;
    }

    public void Dispose()
    {
        DisposeEvents();
    }
}
