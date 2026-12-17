using System.Runtime.InteropServices;

namespace DynamicIsland;

/// <summary>Compact dark widget with volume and brightness sliders. Lives in the tray.</summary>
public class MainForm : Form
{
    private const int FormWidth = 420, FormHeight = 150, CornerRadius = 18;

    private readonly Label _volumeIcon = GlyphLabel("", 20, 28);
    private readonly Label _volumeValue = ValueLabel(356, 28);
    private readonly Label _brightnessValue = ValueLabel(356, 84);
    private readonly DarkSlider _volume = new() { Bounds = new Rectangle(60, 26, 290, 28) };
    private readonly DarkSlider _brightness = new() { Bounds = new Rectangle(60, 82, 290, 28) };
    private readonly NotifyIcon _tray = new();
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 2000 };
    private readonly System.Windows.Forms.Timer _updateTimer = new() { Interval = 6 * 60 * 60 * 1000 };
    private readonly bool _startHidden;
    private bool _exiting;
    private int _startupRetries = 60; // at logon the display driver may not answer yet; keep trying for ~2 minutes

    public MainForm(bool startHidden)
    {
        _startHidden = startHidden;

        Text = "Dynamic Island";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        KeyPreview = true;
        DoubleBuffered = true;
        BackColor = Theme.Window;
        ClientSize = new Size(FormWidth, FormHeight);
        StartPosition = FormStartPosition.Manual;

        BuildUi();
        BuildTray();

        MouseDown += DragWindow;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Hide(); };
        _refreshTimer.Tick += (_, _) => { if (Visible || _startupRetries > 0) RefreshValues(); };
        _updateTimer.Tick += async (_, _) => await Updater.CheckAndDownloadAsync();
    }

    // ---------- UI ----------

    private static Icon LoadAppIcon()
    {
        using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico");
        return stream == null ? SystemIcons.Application : new Icon(stream, SystemInformation.SmallIconSize);
    }

    private static Label GlyphLabel(string glyph, int x, int y) => new()
    {
        Text = glyph,
        AutoSize = true,
        Font = new Font("Segoe MDL2 Assets", 16f),
        ForeColor = Theme.Text,
        Location = new Point(x, y)
    };

    private static Label ValueLabel(int x, int y) => new()
    {
        AutoSize = false,
        Bounds = new Rectangle(x, y, 44, 24),
        Font = new Font("Segoe UI", 10f),
        ForeColor = Theme.Text,
        TextAlign = ContentAlignment.MiddleRight
    };

    private void BuildUi()
    {
        _volumeIcon.Cursor = Cursors.Hand;
        _volumeIcon.Click += (_, _) => { VolumeService.SetMute(!VolumeService.GetMute()); RefreshValues(); };

        _volume.ValueChanged += (_, _) =>
        {
            VolumeService.Set(_volume.Value);
            _volumeValue.Text = $"{_volume.Value}%";
        };
        _brightness.ValueChanged += (_, _) =>
        {
            BrightnessService.Set(_brightness.Value);
            _brightnessValue.Text = $"{_brightness.Value}%";
        };

        Controls.AddRange(new Control[]
        {
            _volumeIcon, _volume, _volumeValue,
            GlyphLabel("", 20, 84), _brightness, _brightnessValue
        });
    }

    private void BuildTray()
    {
        _tray.Icon = LoadAppIcon();
        _tray.Text = "Dynamic Island";
        _tray.Visible = true;
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            if (Visible) Hide(); else ShowWindow();
        };

        var autoStart = new ToolStripMenuItem("Start with Windows") { Checked = Startup.IsEnabled, CheckOnClick = true };
        autoStart.CheckedChanged += (_, _) => { if (autoStart.Checked) Startup.Enable(); else Startup.Disable(); };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => ShowWindow());
        menu.Items.Add(autoStart);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => { _exiting = true; Close(); });
        _tray.ContextMenuStrip = menu;
    }

    // ---------- Behaviour ----------

    private void ShowWindow()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        RefreshValues();
    }

    private void RefreshValues()
    {
        if (!_volume.Dragging)
        {
            _volume.Value = VolumeService.Get();
            _volumeValue.Text = $"{_volume.Value}%";
        }
        _volumeIcon.Text = VolumeService.GetMute() ? "" : "";

        if (!_brightness.Dragging)
        {
            int? level = BrightnessService.Get();
            if (level != null) _startupRetries = 0; else if (_startupRetries > 0) _startupRetries--;
            _brightness.Enabled = level != null;
            _brightness.Value = level ?? 0;
            _brightnessValue.Text = level == null ? "n/a" : $"{_brightness.Value}%";
        }
    }

    private Point DefaultLocation()
    {
        var area = Screen.PrimaryScreen!.WorkingArea;
        return new Point(area.Right - Width - 12, area.Bottom - Height - 12);
    }

    // ---------- Window plumbing ----------

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    private void DragWindow(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        ReleaseCapture();
        SendMessage(Handle, 0xA1, 2, 0); // WM_NCLBUTTONDOWN, HTCAPTION
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var pen = new Pen(Theme.Border);
        using var path = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), CornerRadius);
        e.Graphics.DrawPath(pen, path);
        base.OnPaint(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        using var path = Theme.Round(new RectangleF(0, 0, Width, Height), CornerRadius);
        Region = new Region(path);
    }

    protected override void OnResizeEnd(EventArgs e)
    {
        base.OnResizeEnd(e);
        WindowPosition.Save(Location); // fires after the user finishes dragging the window
    }

    protected override void SetVisibleCore(bool value)
    {
        // Launched at logon: create the window but keep it hidden in the tray.
        if (_startHidden && !IsHandleCreated)
        {
            CreateHandle();
            value = false;
        }
        base.SetVisibleCore(value);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Location = WindowPosition.Load(Size) ?? DefaultLocation();
        RefreshValues();
        _refreshTimer.Start();
        _updateTimer.Start();
        _ = Updater.CheckAndDownloadAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        _tray.Visible = false;
        base.OnFormClosing(e);
    }
}
