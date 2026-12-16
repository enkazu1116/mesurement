using MeasurementApp.Models;
using Radzen;

namespace MeasurementApp.Service
{
    public class HeaderService
    {
        public event Action? BackClicked;

        public HeaderService()
        {
            loginModel = new LoginViewModel();
            BackClicked = null;
            previousUrl = string.Empty;
            selRoomViewModel = new RoomViewModel();
        }

        public LoginViewModel loginModel { get; set; }

        public string previousUrl { get; set; }

        public int selCustomerId { get; set; }
        public string selCustomerName { get; set; } = string.Empty;
        public int selSiteId { get; set; }
        public string selSiteName { get; set; } = string.Empty;
        public int selBuildingId { get; set; }
        public int selBuildingNo { get; set; }
        public string selBuildingName { get; set; } = string.Empty;
        public int selFloorNumber { get; set; }
        public int selWindowId { get; set; }
        public int selWindowNo { get; set; }

        public RoomViewModel selRoomViewModel { get; set; }

        // 検索保持用
        // 顧客一覧
        public string CustomerSearchText { get; set; } = "";
        // 現場一覧
        public string SiteSearchText { get; set; } = "";
        public bool ShowInProgress { get; set; } = true;
        public bool ShowCompleted { get; set; } = false;

        // Navigator 画面の状態保持
        public List<int> NavigatorExpandedCustomerIds { get; set; } = new List<int>();
        public int NavigatorSelectedBuildingId { get; set; }
        public int NavigatorSelectedFloorId { get; set; }
        public int NavigatorSelectedRoomId { get; set; }


        public void NotifyBackClicked()
        {
            if (BackClicked != null)
            {
                BackClicked?.Invoke();
            }
        }

        public bool IsAdmin()
        {
            return loginModel.UserRole == "ROLE_MANAGER";
        }
    }

}
