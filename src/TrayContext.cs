using Microsoft.Win32;

namespace BAtAGlance;

internal sealed class TrayContext : ApplicationContext
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "BAtAGlance";
    private const string ProjectUrl = "https://github.com/YourITGuyCodes/BAtAGlance";

    private readonly NotifyIcon _tray;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Dictionary<BtState, Icon> _icons;
    private readonly ToolStripMenuItem _startupItem;
    private DevicePopup? _popup;
    private DateTime _popupClosedAt = DateTime.MinValue;
    private BtSnapshot _last = new(BtState.Off, Array.Empty<string>());
    private bool _refreshing;

    public TrayContext()
    {
        _icons = Enum.GetValues<BtState>().ToDictionary(s => s, s => IconFactory.Create(s));

        _startupItem = new ToolStripMenuItem("Start with Windows", null, (_, _) => ToggleStartup())
        {
            Checked = IsStartupEnabled(),
        };
        var version = typeof(TrayContext).Assembly.GetName().Version;
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem($"BAtAGlance {version?.ToString(3)}") { Enabled = false });
        menu.Items.Add("Project page", null, (_, _) => OpenUrl(ProjectUrl));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _tray = new NotifyIcon
        {
            Icon = _icons[BtState.Off],
            Text = "Bluetooth",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.MouseClick += OnTrayClick;

        _timer = new System.Windows.Forms.Timer { Interval = 3000 };
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();

        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            _last = await BluetoothMonitor.GetSnapshotAsync();
            _tray.Icon = _icons[_last.State];
            _tray.Text = TooltipFor(_last);
            if (_popup is { IsDisposed: false, Visible: true })
                _popup.SetSnapshot(_last);
        }
        finally
        {
            _refreshing = false;
        }
    }

    private static string TooltipFor(BtSnapshot s)
    {
        string text = s.State switch
        {
            BtState.Off => "Bluetooth is off",
            BtState.OnNoDevices => "Bluetooth: no devices connected",
            _ => "Bluetooth: " + string.Join(", ", s.Devices),
        };
        return text.Length > 127 ? text[..124] + "..." : text; // NotifyIcon tooltip limit
    }

    private void OnTrayClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;

        // Clicking the icon while the popup is open closes it (via deactivate); don't reopen right away.
        if ((DateTime.Now - _popupClosedAt).TotalMilliseconds < 300) return;

        if (_popup is { IsDisposed: false, Visible: true })
        {
            _popup.Close();
            return;
        }

        _popup = new DevicePopup(_last);
        _popup.FormClosed += (_, _) => _popupClosedAt = DateTime.Now;
        _popup.ShowNear(Cursor.Position);
        _ = RefreshAsync(); // get fresh data while it's open
    }

    private static void OpenUrl(string url)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { /* no default browser; nothing useful to do */ }
    }

    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunValue) is string;
    }

    private void ToggleStartup()
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (IsStartupEnabled())
            key.DeleteValue(RunValue, false);
        else
            key.SetValue(RunValue, $"\"{Environment.ProcessPath}\"");
        _startupItem.Checked = IsStartupEnabled();
    }

    protected override void ExitThreadCore()
    {
        _timer.Stop();
        _popup?.Close();
        _tray.Visible = false;
        _tray.Dispose();
        foreach (var icon in _icons.Values) icon.Dispose();
        base.ExitThreadCore();
    }
}
