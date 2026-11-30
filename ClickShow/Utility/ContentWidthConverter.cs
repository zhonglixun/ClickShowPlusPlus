using System;
using System.Globalization;
using System.Windows.Data;

namespace ClickShow.Utility
{
    /// <summary>
    /// 把滚动视口宽度换算为内容最大宽度，保证窄窗口不裁切、宽窗口不过度拉伸。
    /// </summary>
    public class ContentWidthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var viewport = value is double width ? width : 0;
            return Math.Min(1040, Math.Max(0, viewport - 64));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
