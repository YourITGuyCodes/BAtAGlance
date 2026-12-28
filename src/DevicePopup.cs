using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace BAtAGlance;

/// <summary>A small borderless flyout listing connected devices. Closes when it loses focus.</summary>
internal sealed class DevicePopup : Form
{
    private const int Pad = 14;
    private const int RowH = 30;
    private const int MinW = 260;

    private readonly bool _dark = IsDarkTheme();
    private readonly Font _titleFont = new("Segoe UI Semibold", 10.5f);
    private readonly Font _rowFont = new("Segoe UI", 10f);
    private readonly Font _subFont = new("Segoe UI", 9f);
    private BtSnapshot _snap;

    private Color Back => _dark ? Color.FromArgb(32, 32, 32) : Color.FromArgb(249, 249, 249);
    private Color Fore => _dark ? Color.White : Color.FromArgb(26, 26, 26);
    private Color Sub => _dark ? Color.FromArgb(170, 170, 170) : Color.FromArgb(95, 95, 95);
    private Color Line => _dark ? Color.FromArgb(60, 60, 60) : Color.FromArgb(225, 225, 225);

    public DevicePopup(BtSnapshot snap)
    {
        _snap = snap;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Back;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        Deactivate += (_, _) => Close();
        Size = MeasureSize();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80;      // WS_EX_TOOLWINDOW: keep out of Alt+Tab
            cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Windows 11 rounded corners; ignored on older Windows.
        int round = 2; // DWMWCP_ROUND
        try { DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int)); } catch { }
    }

    public void SetSnapshot(BtSnapshot snap)
    {
        _snap = snap;
        var old = Bounds;
        var size = MeasureSize();
        // Keep the bottom edge anchored so the popup grows upward from the taskbar.
        Bounds = new Rectangle(old.X, old.Bottom - size.Height, size.Width, size.Height);
        Invalidate();
    }

    public void ShowNear(Point cursor)
    {
        var wa = Screen.FromPoint(cursor).WorkingArea;
        int x = Math.Clamp(cursor.X - Width / 2, wa.Left + 8, wa.Right - Width - 8);
        int y = Math.Clamp(cursor.Y - Height - 16, wa.Top + 8, wa.Bottom - Height - 8);
        Location = new Point(x, y);
        Show();
        Activate();
        SetForegroundWindow(Handle);
    }

    private int Scale(int v) => (int)Math.Round(v * DeviceDpi / 96.0);

    private Size MeasureSize()
    {
        int rows = Math.Max(1, _snap.Devices.Count);
        int w = Scale(MinW);
        foreach (var name in _snap.Devices)
            w = Math.Max(w, TextRenderer.MeasureText(name, _rowFont).Width + Scale(Pad * 2 + 34));
        int h = Scale(Pad) + Scale(44) + rows * Scale(RowH) + Scale(Pad);
        return new Size(Math.Min(w, Scale(480)), h);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int pad = Scale(Pad);

        // Header: small status icon + title + status text
        int ic = Scale(22);
        var icRect = new Rectangle(pad, pad + Scale(2), ic, ic);
        IconFactory.Draw(g, icRect, _snap.State);

        int tx = pad + ic + Scale(10);
        TextRenderer.DrawText(g, "Bluetooth", _titleFont, new Point(tx, pad - Scale(2)), Fore);
        string status = _snap.State switch
        {
            BtState.Off => "Off",
            BtState.OnNoDevices => "On · nothing connected",
            _ => _snap.Devices.Count == 1 ? "1 device connected" : $"{_snap.Devices.Count} devices connected",
        };
        TextRenderer.DrawText(g, status, _subFont, new Point(tx, pad + Scale(16)), Sub);

        int y = pad + Scale(44);
        using (var p = new Pen(Line)) g.DrawLine(p, pad, y - Scale(6), Width - pad, y - Scale(6));

        if (_snap.Devices.Count == 0)
        {
            string msg = _snap.State == BtState.Off ? "Bluetooth is turned off" : "No devices connected";
            TextRenderer.DrawText(g, msg, _rowFont, new Rectangle(pad, y, Width - pad * 2, Scale(RowH)), Sub,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            return;
        }

        int dot = Scale(8);
        foreach (var name in _snap.Devices)
        {
            var row = new Rectangle(pad, y, Width - pad * 2, Scale(RowH));
            using (var b = new SolidBrush(IconFactory.Green))
                g.FillEllipse(b, row.X + Scale(6), row.Y + (row.Height - dot) / 2, dot, dot);
            var textRect = new Rectangle(row.X + Scale(24), row.Y, row.Width - Scale(24), row.Height);
            TextRenderer.DrawText(g, name, _rowFont, textRect, Fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            y += Scale(RowH);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _titleFont.Dispose();
            _rowFont.Dispose();
            _subFont.Dispose();
        }
        base.Dispose(disposing);
    }

    private static bool IsDarkTheme()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("SystemUsesLightTheme") is int v && v == 0;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}
