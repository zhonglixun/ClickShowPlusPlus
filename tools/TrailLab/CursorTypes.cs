namespace ClickShow.Utility;

// 只保留 TrailSurface / CursorField 的数据依赖，不链接读取系统指针的 TrailCursor。
internal sealed record CursorImage(int Width, int Height, int HotX, int HotY, uint[] Pixels);

internal readonly record struct TrailCursorInfo(
    bool Visible, bool Suppress, float WidthPx, float AnchorX, float AnchorY, int BodyArgb, CursorImage Image);
