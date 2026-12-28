using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace BAtAGlance;

/// <summary>
/// Draws the app's mark (a bold "B" on a colored circle) at runtime, so the tray needs no image files.
/// The same mark is used for the .exe icon in assets/app.ico.
/// </summary>
internal static class IconFactory
{
    public static readonly Color Green = Color.FromArgb(34, 160, 70);
    public static readonly Color Red = Color.FromArgb(205, 45, 45);
    public static readonly Color Gray = Color.FromArgb(130, 130, 130);

    public static Color ColorFor(BtState state) => state switch
    {
        BtState.Connected => Green,
        BtState.OnNoDevices => Red,
        _ => Gray,
    };

    public static Icon Create(BtState state, int size = 32)
    {
        using var bmp = RenderBitmap(state, size);
        IntPtr h = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(h);
            return (Icon)tmp.Clone();
        }
        finally
        {
            DestroyIcon(h);
        }
    }

    public static Bitmap RenderBitmap(BtState state, int size)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        Draw(g, new RectangleF(0, 0, size, size), state);
        return bmp;
    }

    /// <summary>Draws the full mark (circle + letter) into the given square.</summary>
    public static void Draw(Graphics g, RectangleF r, BtState state)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using (var brush = new SolidBrush(ColorFor(state)))
            g.FillEllipse(brush, r.X + 0.5f, r.Y + 0.5f, r.Width - 1.5f, r.Height - 1.5f);

        Color letter = state == BtState.Off ? Color.FromArgb(215, 215, 215) : Color.White;
        DrawLetter(g, r, "B", letter);
    }

    private static void DrawLetter(Graphics g, RectangleF r, string text, Color color)
    {
        using var family = new FontFamily("Segoe UI");
        using var path = new GraphicsPath();
        path.AddString(text, family, (int)FontStyle.Bold, 100f, PointF.Empty, StringFormat.GenericTypographic);

        // Scale the glyph's real outline to ~58% of the circle's height and center it exactly.
        var b = path.GetBounds();
        float scale = r.Height * 0.58f / b.Height;
        using var m = new Matrix();
        m.Translate(r.X + r.Width / 2f, r.Y + r.Height / 2f);
        m.Scale(scale, scale);
        m.Translate(-(b.X + b.Width / 2f), -(b.Y + b.Height / 2f));
        path.Transform(m);

        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
