namespace MeasurementApp.Models
{
    /// <summary>
    /// ナビゲーター画面の計測進捗サマリ。
    /// </summary>
    public sealed class MeasurementProgress
    {
        public int CompletedSites { get; set; }
        public int TotalSites { get; set; }
        public int CompletedFloors { get; set; }
        public int TotalFloors { get; set; }
        public int CompletedRooms { get; set; }
        public int TotalRooms { get; set; }
        public bool IsComplete => TotalRooms > 0 && CompletedRooms >= TotalRooms;
        public string SiteSummaryLabel => $"計測 {CompletedSites}/{TotalSites}現場 完了";
        public string FloorSummaryLabel => $"計測 {CompletedFloors}/{TotalFloors}階 完了";
        public string RoomSummaryLabel => $"計測 {CompletedRooms}/{TotalRooms}室 完了";
    }
}
