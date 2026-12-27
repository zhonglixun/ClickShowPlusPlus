using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using ClickShow.Utility;

namespace ClickShow.UI
{
    /// <summary>Shared icon geometry and severity coloring for desktop and inline notices.</summary>
    public static class NoticeVisuals
    {
        private static readonly Geometry InfoGeometry = Freeze(
            "M12,2 A10,10 0 1 1 12,22 A10,10 0 1 1 12,2 M12,10.8 V16.4 M12,7.3 V7.4");
        private static readonly Geometry SuccessGeometry = Freeze(
            "M12,2 A10,10 0 1 1 12,22 A10,10 0 1 1 12,2 M7.6,12.3 L10.8,15.4 L16.4,9.2");
        private static readonly Geometry WarningGeometry = Freeze(
            "M12,3.4 L22,20.2 H2 Z M12,9.4 V14.2 M12,16.8 V17");
        private static readonly Geometry ErrorGeometry = Freeze(
            "M12,2 A10,10 0 1 1 12,22 A10,10 0 1 1 12,2 M8.6,8.6 L15.4,15.4 M15.4,8.6 L8.6,15.4");

        public static string ColorResourceKey(NoticeSeverity severity)
        {
            switch (severity)
            {
                case NoticeSeverity.Success:
                    return "NoticeSuccess";
                case NoticeSeverity.Warning:
                    return "NoticeWarning";
                case NoticeSeverity.Error:
                    return "NoticeError";
                default:
                    return "AccentControl";
            }
        }

        public static string SoftResourceKey(NoticeSeverity severity)
        {
            switch (severity)
            {
                case NoticeSeverity.Success:
                    return "NoticeSuccessSoft";
                case NoticeSeverity.Warning:
                    return "NoticeWarningSoft";
                case NoticeSeverity.Error:
                    return "NoticeErrorSoft";
                default:
                    return "AccentSoft";
            }
        }

        public static Geometry IconFor(NoticeSeverity severity)
        {
            switch (severity)
            {
                case NoticeSeverity.Success:
                    return SuccessGeometry;
                case NoticeSeverity.Warning:
                    return WarningGeometry;
                case NoticeSeverity.Error:
                    return ErrorGeometry;
                default:
                    return InfoGeometry;
            }
        }

        /// <summary>Applies severity colors as dynamic resource references so theme changes stay live.</summary>
        public static void Apply(Border iconTile, Path iconGlyph, NoticeSeverity severity)
        {
            if (iconTile != null)
            {
                iconTile.SetResourceReference(Border.BackgroundProperty, SoftResourceKey(severity));
            }
            if (iconGlyph != null)
            {
                iconGlyph.SetResourceReference(Shape.StrokeProperty, ColorResourceKey(severity));
                iconGlyph.Data = IconFor(severity);
            }
        }

        private static Geometry Freeze(string data)
        {
            var geometry = Geometry.Parse(data);
            geometry.Freeze();
            return geometry;
        }
    }
}
