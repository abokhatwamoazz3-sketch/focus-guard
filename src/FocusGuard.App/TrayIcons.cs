using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace FocusGuard.App;

/// <summary>Draws the tray icons at run time, so the repo needs no image files.</summary>
internal static class TrayIcons
{
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr handle);

    public static Icon Make(Color fill)
    {
        var size = SystemInformation.SmallIconSize.Width;
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1, 1, size - 2, size - 2);
            // A shield: flat top, pointed bottom.
            using var path = new GraphicsPath();
            path.AddLines(new[]
            {
                new PointF(r.Left, r.Top), new PointF(r.Right, r.Top), new PointF(r.Right, r.Top + r.Height * 0.5f),
                new PointF(r.Left + r.Width / 2, r.Bottom), new PointF(r.Left, r.Top + r.Height * 0.5f),
            });
            path.CloseFigure();
            using var brush = new SolidBrush(fill);
            g.FillPath(brush, path);
            using var pen = new Pen(Color.White, Math.Max(1, size / 8f));
            g.DrawLine(pen, r.Left + r.Width * 0.5f, r.Top + r.Height * 0.2f, r.Left + r.Width * 0.5f, r.Top + r.Height * 0.6f);
        }
        var handle = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }
}
