namespace MeasurementApp
{
    public static class PdfProxyController
    {
        // Set at startup from appsettings.json (Api:BaseUrl)
        // Services use: string.Format(Constants.RestUrl, "relative/path")
        public static string RestUrl { get; set; } = "http://localhost/{0}";


        /// <summary>
        /// ダイアログ タイトル サイズ
        /// </summary>

        // GW入力ダイアログ
        public static string MeasureInputGwDialog_Title = "外部幅 GW1～3 の入力";
        public static string MeasureInputGwDialog_W = "380px";
        public static string MeasureInputGwDialog_H = "400px";

        public static string MeasureInputGhDialog_Title = "外部高さ GH1～3 の入力";
        public static string MeasureInputGhDialog_W = "380px";
        public static string MeasureInputGhDialog_H = "400px";

        public static string MeasureInputNwDialog_Title = "内部幅 NW1～3 の入力";
        public static string MeasureInputNwDialog_W = "380px";
        public static string MeasureInputNwDialog_H = "400px";

        public static string MeasureInputNhDialog_Title = "内部高さ NH1～3 の入力";
        public static string MeasureInputNhDialog_W = "380px";
        public static string MeasureInputNhDialog_H = "400px";

        public static string MeasureInputWDialog_Title = "幅 W1～3 の入力";
        public static string MeasureInputWDialog_W = "380px";
        public static string MeasureInputWDialog_H = "450px";
    }
}
