namespace MeasurementApp.Service
{
    public class FooterService
    {
        /// <summary>
        /// フッタータイプ定義
        /// </summary>
        public enum FooterType
        {
            WindowDetail = 0,
            PhotoIndex,
            KeyplanTemplate,
            KeyplanEdit,
            MAX,
        }

        public FooterType _type;
        public event Action? TypeChanged;
        public event Action? SaveClicked;
        public event Action? CameraClicked;
        public event Action? FolderClicked;
        public event Action? KeyplanTemplateClicked;

        public FooterService()
        {
            _type = FooterType.WindowDetail;
            TypeChanged = null;
            SaveClicked = null;
            CameraClicked = null;
            FolderClicked = null;
        }

        public void SetFooterType(FooterType type)
        {
            if ((type < 0) || (type >= FooterType.MAX))
            {   // 範囲外は LendReturn を設定
                _type = FooterType.WindowDetail;
            }
            else
            {
                _type = type;
            }
        }

        public FooterType GetFooterType()
        {
            return _type;
        }

        public void NotifyTypeChanged()
        {
            if (TypeChanged != null)
            {
                TypeChanged?.Invoke();
            }
        }

        public void NotifyClickedSave()
        {
            if (SaveClicked != null)
            {
                SaveClicked?.Invoke();
            }
        }

        public void NotifyClickedCamera()
        {
            if (CameraClicked != null)
            {
                CameraClicked?.Invoke();
            }
        }

        public void NotifyClickedFolderButton()
        {
            if (FolderClicked != null)
            {
                FolderClicked?.Invoke();
            }
        }

        public void NotifyClickedKeyplanTemplate()
        {
            if (KeyplanTemplateClicked != null)
            {
                KeyplanTemplateClicked?.Invoke();
            }
        }
    }
}
