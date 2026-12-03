using System.Windows;
using System.Windows.Interop;
using ClickShow.Utility;

namespace ClickShow
{
    /// <summary>
    /// 独立于设置主窗口的预览合成层，避免预览动画与 Mica 主窗口争用刷新。
    /// </summary>
    public partial class PreviewOverlayWindow : Window
    {
        public PreviewOverlayWindow()
        {
            InitializeComponent();
            SourceInitialized += OnSourceInitialized;
        }

        public System.Windows.Controls.Canvas Canvas => OverlayCanvas;

        private void OnSourceInitialized(object sender, System.EventArgs e)
        {
            WindowHelper.SetWindowExTransparent(new WindowInteropHelper(this).Handle);
        }
    }
}
