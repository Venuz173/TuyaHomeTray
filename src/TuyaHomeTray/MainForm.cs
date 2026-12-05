using System.Diagnostics;
using TuyaHomeTray.Tuya;

namespace TuyaHomeTray;

/// <summary>Main window (menu, device list, buttons) plus the tray icon. The layout is built in code.</summary>
public sealed class MainForm : Form
{
    private const int StartupRetries = 6;
    private static readonly TimeSpan StartupRetryDelay = TimeSpan.FromSeconds(10);

    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _showHiddenItem = new("Show &hidden devices");
    private readonly ToolStripMenuItem _menuAutoStartItem = new("&Start with Windows");
    private readonly ListView _deviceList = new();
    private readonly ContextMenuStrip _deviceMenu = new();
    private readonly Button _refreshButton = new();
    private readonly Button _onButton = new();
    private readonly Button _offButton = new();
    private readonly Button _hideButton = new();
    private readonly Button _unhideButton = new();
    private readonly Label _targetLabel = new();
    private readonly CheckBox _autoStartCheck = new();
    private readonly StatusStrip _statusBar = new();
    private readonly ToolStripStatusLabel _statusLabel = new();
    private readonly NotifyIcon _trayIcon = new();
    private readonly ToolStripMenuItem _trayAutoStartItem = new("Start with Windows");

    private readonly bool _startHidden;
    private bool _started;
    private bool _exiting;
    private bool _busy;
    private bool _syncingAutoStart;
    private bool _fillingList;
    private bool _trayTipShown;

    // Device IDs ticked in the first column (kept across refreshes)
    private readonly HashSet<string> _checkedIds = new();

    // Last checkbox change, used to undo the tick Windows adds when a row is double-clicked
    private (int Index, long Time, bool WasChecked)? _lastCheckChange;

    private AppConfig _config = new();
    private TuyaCloudClient? _client;
    private List<TuyaDevice> _devices = new();

    public MainForm(bool startHidden = false)
    {
        _startHidden = startHidden;

        // Sizes below are for 100% display scaling; Windows scales them up on 125% / 150% screens
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = "Tuya Home Tray";
        Icon = LoadAppIcon(new Size(32, 32));
        ClientSize = new Size(720, 460);
        MinimumSize = new Size(580, 380);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;

        BuildMenu();
        BuildLayout();
        BuildTrayIcon();
        SyncAutoStartControls(SafeIsAutoStartEnabled());
        ResumeLayout(false);
        PerformLayout();

        // Runs once, whether the window is shown or the app starts hidden in the tray
        HandleCreated += async (_, _) =>
        {
            Theme.ApplyTitleBar(Handle);
            if (_started) return;
            _started = true;
            await StartAsync();
        };
        Resize += (_, _) => { if (WindowState == FormWindowState.Minimized) HideToTray(); };
        FormClosing += OnFormClosing;
    }

    /// <summary>Keeps the window hidden on first start when launched with --tray.</summary>
    protected override void SetVisibleCore(bool value)
    {
        if (_startHidden && !IsHandleCreated)
        {
            CreateHandle();
            value = false;
        }
        base.SetVisibleCore(value);
    }

    // ---------- Menu bar ----------

    private void BuildMenu()
    {
        _menu.Renderer = new ToolStripProfessionalRenderer(new ThemeColorTable());
        _menu.BackColor = Theme.Background;

        var file = new ToolStripMenuItem("&File");
        file.DropDownItems.Add(new ToolStripMenuItem("&Refresh devices", null, async (_, _) => await RefreshDevicesAsync(), Keys.F5));
        file.DropDownItems.Add(new ToolStripMenuItem("Open &settings file", null, (_, _) => OpenSettingsFile()));
        file.DropDownItems.Add(_menuAutoStartItem);
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(new ToolStripMenuItem("E&xit", null, (_, _) => ExitApp()));
        _menuAutoStartItem.Click += (_, _) => SetAutoStart(!_menuAutoStartItem.Checked);

        var edit = new ToolStripMenuItem("&Edit");
        edit.DropDownItems.Add(new ToolStripMenuItem("&Check all", null, (_, _) => SetAllChecked(true), Keys.Control | Keys.A));
        edit.DropDownItems.Add(new ToolStripMenuItem("&Uncheck all", null, (_, _) => SetAllChecked(false), Keys.Control | Keys.Shift | Keys.A));

        var view = new ToolStripMenuItem("&View");
        _showHiddenItem.CheckOnClick = true;
        _showHiddenItem.CheckedChanged += (_, _) => ShowDevices();
        view.DropDownItems.Add(_showHiddenItem);

        var help = new ToolStripMenuItem("&Help");
        help.DropDownItems.Add(new ToolStripMenuItem("Check for &updates...", null, async (_, _) => await CheckForUpdatesAsync()));
        help.DropDownItems.Add(new ToolStripMenuItem("&GitHub page", null, (_, _) => OpenUrl(UpdateChecker.RepositoryUrl)));
        help.DropDownItems.Add(new ToolStripSeparator());
        help.DropDownItems.Add(new ToolStripMenuItem("&About Tuya Home Tray", null, (_, _) => ShowAbout()));

        _menu.Items.AddRange(new ToolStripItem[] { file, edit, view, help });
        MainMenuStrip = _menu;
    }

    // ---------- Window layout ----------

    private void BuildLayout()
    {
        // Device list with a tick box in front of each device (fills the window)
        _deviceList.View = View.Details;
        _deviceList.CheckBoxes = true;
        _deviceList.FullRowSelect = true;
        _deviceList.MultiSelect = false;
        _deviceList.HideSelection = false;
        _deviceList.BorderStyle = BorderStyle.FixedSingle;
        _deviceList.BackColor = Theme.Surface;
        _deviceList.ForeColor = Theme.Text;
        _deviceList.Dock = DockStyle.Fill;
        _deviceList.Columns.Add("Name");
        _deviceList.Columns.Add("State");
        _deviceList.Columns.Add("Online");
        _deviceList.Columns.Add("Type");
        _deviceList.SelectedIndexChanged += (_, _) => UpdateButtons();
        _deviceList.ItemCheck += (_, e) => _lastCheckChange = (e.Index, Environment.TickCount64, e.CurrentValue == CheckState.Checked);
        _deviceList.ItemChecked += OnItemChecked;
        _deviceList.DoubleClick += async (_, _) => await OnListDoubleClickAsync();
        _deviceList.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) SetHidden(TargetDevices(), true); };
        _deviceList.ContextMenuStrip = _deviceMenu;
        _deviceMenu.Renderer = new ToolStripProfessionalRenderer(new ThemeColorTable());
        _deviceMenu.Opening += (_, e) => e.Cancel = !BuildDeviceMenu();

        // Buttons on the right (sizes follow the text, so nothing gets cut off)
        var side = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(10, 0, 0, 0),
        };

        AddSideButton(side, _refreshButton, "Refresh", Theme.StyleSecondary, bottomGap: 16);

        _targetLabel.AutoSize = true;
        _targetLabel.ForeColor = Theme.MutedText;
        _targetLabel.Margin = new Padding(2, 0, 0, 6);
        side.Controls.Add(_targetLabel);

        AddSideButton(side, _onButton, "Turn ON", Theme.StylePrimary);
        AddSideButton(side, _offButton, "Turn OFF", Theme.StyleSecondary, bottomGap: 16);
        AddSideButton(side, _hideButton, "Hide", Theme.StyleSecondary);
        AddSideButton(side, _unhideButton, "Unhide", Theme.StyleSecondary, bottomGap: 16);

        _refreshButton.Click += async (_, _) => await RefreshDevicesAsync();
        _onButton.Click += async (_, _) => await SetPowerAsync(TargetDevices(), true);
        _offButton.Click += async (_, _) => await SetPowerAsync(TargetDevices(), false);
        _hideButton.Click += (_, _) => SetHidden(TargetDevices(), true);
        _unhideButton.Click += (_, _) => SetHidden(TargetDevices(), false);

        _autoStartCheck.Text = "Start with Windows";
        _autoStartCheck.AutoSize = true;
        _autoStartCheck.Margin = new Padding(2, 0, 0, 0);
        _autoStartCheck.CheckedChanged += (_, _) => { if (!_syncingAutoStart) SetAutoStart(_autoStartCheck.Checked); };
        side.Controls.Add(_autoStartCheck);

        // Content area with some breathing room around the list
        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8) };
        content.Controls.Add(_deviceList);
        content.Controls.Add(side);

        // Status bar at the bottom
        _statusBar.Renderer = new ToolStripProfessionalRenderer(new ThemeColorTable());
        _statusBar.BackColor = Theme.Background;
        _statusBar.SizingGrip = false;
        _statusLabel.Spring = true;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusBar.Items.Add(_statusLabel);

        Controls.Add(content);
        Controls.Add(_statusBar);
        Controls.Add(_menu);

        UpdateButtons();
    }

    private static void AddSideButton(FlowLayoutPanel panel, Button button, string text, Action<Button> style, int bottomGap = 8)
    {
        button.Text = text;
        button.MinimumSize = new Size(130, 34);
        button.AutoSize = true;
        button.Margin = new Padding(0, 0, 0, bottomGap);
        style(button);
        panel.Controls.Add(button);
    }

    private void BuildTrayIcon()
    {
        _trayAutoStartItem.Click += (_, _) => SetAutoStart(!_trayAutoStartItem.Checked);

        var menu = new ContextMenuStrip { Renderer = new ToolStripProfessionalRenderer(new ThemeColorTable()) };
        menu.Items.Add("Open", null, (_, _) => ShowFromTray());
        menu.Items.Add("Refresh devices", null, async (_, _) => await RefreshDevicesAsync());
        menu.Items.Add(_trayAutoStartItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());

        _trayIcon.Icon = LoadAppIcon(SystemInformation.SmallIconSize);
        _trayIcon.Text = "Tuya Home Tray";
        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.Visible = true;
        _trayIcon.DoubleClick += (_, _) => ShowFromTray();
    }

    /// <summary>Loads the app logo (Assets\app.ico, embedded in the .exe) at the wanted size.</summary>
    private static Icon LoadAppIcon(Size size)
    {
        using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("TuyaHomeTray.app.ico");
        return stream != null ? new Icon(stream, size) : SystemIcons.Application;
    }

    // ---------- Startup ----------

    private async Task StartAsync()
    {
        try
        {
            _config = AppConfig.LoadOrCreate();
        }
        catch (Exception ex)
        {
            SetStatus("Could not read the settings file: " + ex.Message);
            return;
        }

        if (!_config.IsComplete)
        {
            SetStatus("Fill in your Tuya Access ID and Secret in config.json, then restart the app.");
            var answer = MessageBox.Show(
                "Welcome to Tuya Home Tray!\n\n" +
                "Open this settings file and fill in Endpoint, AccessId and AccessSecret " +
                "from your Tuya IoT Platform cloud project:\n\n" + AppConfig.FilePath +
                "\n\nOpen the settings file now?",
                "Tuya Home Tray - setup", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

            if (answer == DialogResult.Yes) OpenSettingsFile();
            return;
        }

        if (_config.EndpointUri is not { } endpoint)
        {
            SetStatus("The Endpoint in config.json is not valid.");
            MessageBox.Show(
                "The \"Endpoint\" value in config.json is not a valid address.\n\n" +
                "It should look like this:\n    \"Endpoint\": \"https://openapi.tuyaus.com\",\n\n" +
                "Fix it in:\n" + AppConfig.FilePath + "\n\nthen restart the app.",
                "Tuya Home Tray - setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _client = new TuyaCloudClient(endpoint, _config.AccessId, _config.AccessSecret);

        // Right after Windows starts, the internet is often not ready yet: try again a few times
        for (int attempt = 1; attempt <= StartupRetries; attempt++)
        {
            var error = await RefreshDevicesAsync();
            if (error is not (HttpRequestException or TaskCanceledException) || attempt == StartupRetries)
                break;

            SetStatus($"No connection yet, trying again in {StartupRetryDelay.TotalSeconds:0} s ({attempt}/{StartupRetries})...");
            await Task.Delay(StartupRetryDelay);
        }
    }

    // ---------- Device list ----------

    /// <summary>Reloads the device list. Returns the error, or null when it worked.</summary>
    private async Task<Exception?> RefreshDevicesAsync(bool keepStatus = false)
    {
        if (_client == null) return null;

        SetBusy(true, keepStatus ? null : "Loading devices...");
        try
        {
            _devices = await _client.GetDevicesAsync(_config.Uid);
            ShowDevices(keepStatus);
            return null;
        }
        catch (Exception ex)
        {
            SetStatus(Explain(ex));
            return ex;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private bool IsHidden(TuyaDevice device) => _config.HiddenDeviceIds.Contains(device.Id);

    private void ShowDevices() => ShowDevices(keepStatus: false);

    private void ShowDevices(bool keepStatus)
    {
        string? selectedId = SelectedDevice?.Id;
        bool showHidden = _showHiddenItem.Checked;

        _fillingList = true;
        _deviceList.BeginUpdate();
        _deviceList.Items.Clear();
        foreach (var device in _devices.OrderBy(d => d.Name))
        {
            bool hidden = IsHidden(device);
            if (hidden && !showHidden) continue;

            var item = new ListViewItem(hidden ? device.Name + "  (hidden)" : device.Name)
            {
                Tag = device,
                Checked = _checkedIds.Contains(device.Id),
                UseItemStyleForSubItems = false,
            };
            item.SubItems.Add(device.IsOn switch { true => "ON", false => "OFF", null => "-" });
            item.SubItems.Add(device.Online ? "Yes" : "No");
            item.SubItems.Add(DeviceCategories.ToName(device.Category));
            if (!device.Online || hidden) item.ForeColor = Theme.MutedText;
            if (device.IsOn == true && device.Online && !hidden) item.SubItems[1].ForeColor = Theme.AccentDark;
            _deviceList.Items.Add(item);
            if (device.Id == selectedId) item.Selected = true;
        }

        // Forget ticks on devices that are no longer listed
        var listed = _deviceList.Items.Cast<ListViewItem>().Select(i => ((TuyaDevice)i.Tag!).Id).ToHashSet();
        _checkedIds.IntersectWith(listed);

        FitColumns();
        _deviceList.EndUpdate();
        _fillingList = false;
        UpdateButtons();

        if (keepStatus) return;
        if (_client != null && _devices.Count > 0)
        {
            int hiddenCount = _devices.Count(IsHidden);
            SetStatus($"{_devices.Count - hiddenCount} device(s)" +
                      (hiddenCount > 0 ? $", {hiddenCount} hidden" : "") +
                      $" - updated {DateTime.Now:HH:mm:ss}");
        }
        else if (_client != null)
        {
            SetStatus("No devices found. Check that your app account is linked to the cloud project.");
        }
    }

    /// <summary>Makes each column wide enough for both its title and its longest value.</summary>
    private void FitColumns()
    {
        foreach (ColumnHeader column in _deviceList.Columns)
        {
            column.AutoResize(ColumnHeaderAutoResizeStyle.HeaderSize);
            int headerWidth = column.Width;
            if (_deviceList.Items.Count > 0)
            {
                column.AutoResize(ColumnHeaderAutoResizeStyle.ColumnContent);
                column.Width = Math.Max(column.Width, headerWidth) + 12;
            }
        }
    }

    private TuyaDevice? SelectedDevice =>
        _deviceList.SelectedItems.Count > 0 ? _deviceList.SelectedItems[0].Tag as TuyaDevice : null;

    /// <summary>The ticked devices, or the selected row when nothing is ticked.</summary>
    private List<TuyaDevice> TargetDevices()
    {
        var ticked = _deviceList.CheckedItems.Cast<ListViewItem>().Select(i => (TuyaDevice)i.Tag!).ToList();
        if (ticked.Count > 0) return ticked;
        return SelectedDevice is { } selected ? new List<TuyaDevice> { selected } : new List<TuyaDevice>();
    }

    private void OnItemChecked(object? sender, ItemCheckedEventArgs e)
    {
        if (_fillingList || e.Item.Tag is not TuyaDevice device) return;
        if (e.Item.Checked) _checkedIds.Add(device.Id);
        else _checkedIds.Remove(device.Id);
        UpdateButtons();
    }

    private void SetAllChecked(bool check)
    {
        foreach (ListViewItem item in _deviceList.Items) item.Checked = check;
    }

    /// <summary>Double-click on a row switches that one device on/off (the tick box stays as it was).</summary>
    private async Task OnListDoubleClickAsync()
    {
        var hit = _deviceList.HitTest(_deviceList.PointToClient(Cursor.Position));
        if (hit.Item?.Tag is not TuyaDevice device) return;

        // Double-clicking the tick box itself only ticks/unticks
        if (hit.Location == ListViewHitTestLocations.StateImage) return;

        // Windows ticks the row on double-click: put the tick back the way it was
        if (_lastCheckChange is { } change && change.Index == hit.Item.Index &&
            Environment.TickCount64 - change.Time <= SystemInformation.DoubleClickTime)
        {
            hit.Item.Checked = change.WasChecked;
        }

        if (device.IsOn is { } isOn)
            await SetPowerAsync(new List<TuyaDevice> { device }, !isOn);
    }

    // ---------- Turn on / off (one or many devices) ----------

    private async Task SetPowerAsync(List<TuyaDevice> devices, bool turnOn)
    {
        if (_client == null || devices.Count == 0 || _busy) return;

        var controllable = devices.Where(d => d.Online && d.SwitchCode != null).ToList();
        int skipped = devices.Count - controllable.Count;
        if (controllable.Count == 0)
        {
            SetStatus("Nothing to switch: the chosen devices are offline or have no ON/OFF switch.");
            return;
        }

        string word = turnOn ? "ON" : "OFF";
        int done = 0;
        var failures = new List<string>();

        SetBusy(true);
        try
        {
            foreach (var device in controllable)
            {
                SetStatus($"Turning {word} {device.Name} ({done + failures.Count + 1}/{controllable.Count})...");
                try
                {
                    await _client.SendCommandAsync(device.Id, device.SwitchCode!, turnOn);
                    done++;
                }
                catch (Exception ex)
                {
                    failures.Add($"{device.Name}: {Explain(ex)}");
                }
            }

            await Task.Delay(800); // give the devices a moment to report their new state
        }
        finally
        {
            SetBusy(false);
        }

        await RefreshDevicesAsync(keepStatus: true);

        string summary = $"Turned {word} {done} device(s)";
        if (skipped > 0) summary += $", skipped {skipped} (offline or no switch)";
        if (failures.Count > 0) summary += $", {failures.Count} failed - {failures[0]}";
        SetStatus(summary + ".");
    }

    // ---------- Hide / unhide (only in this app; the device stays in the Tuya account) ----------

    private bool BuildDeviceMenu()
    {
        _deviceMenu.Items.Clear();
        var targets = TargetDevices();
        if (targets.Count == 0) return false;

        string suffix = targets.Count > 1 ? $" ({targets.Count} devices)" : "";
        _deviceMenu.Items.Add("Turn ON" + suffix, null, async (_, _) => await SetPowerAsync(targets, true)).Enabled = _onButton.Enabled;
        _deviceMenu.Items.Add("Turn OFF" + suffix, null, async (_, _) => await SetPowerAsync(targets, false)).Enabled = _offButton.Enabled;
        _deviceMenu.Items.Add(new ToolStripSeparator());
        _deviceMenu.Items.Add("Hide" + suffix, null, (_, _) => SetHidden(targets, true)).Enabled = _hideButton.Enabled;
        _deviceMenu.Items.Add("Unhide" + suffix, null, (_, _) => SetHidden(targets, false)).Enabled = _unhideButton.Enabled;
        return true;
    }

    private void SetHidden(List<TuyaDevice> devices, bool hide)
    {
        var changing = devices.Where(d => IsHidden(d) != hide).ToList();
        if (changing.Count == 0) return;

        foreach (var device in changing)
        {
            if (hide) _config.HiddenDeviceIds.Add(device.Id);
            else _config.HiddenDeviceIds.Remove(device.Id);
            _checkedIds.Remove(device.Id); // untick what was just handled
        }

        if (!SaveConfig()) return;

        ShowDevices(keepStatus: true);
        string names = changing.Count == 1 ? $"\"{changing[0].Name}\"" : $"{changing.Count} devices";
        SetStatus(hide
            ? $"{names} hidden. Use View > Show hidden devices to see them again."
            : $"{names} visible again.");
    }

    private bool SaveConfig()
    {
        try
        {
            _config.Save();
            return true;
        }
        catch (Exception ex)
        {
            SetStatus("Could not save settings: " + ex.Message);
            return false;
        }
    }

    // ---------- Start with Windows ----------

    private static bool SafeIsAutoStartEnabled()
    {
        try { return AutoStart.IsEnabled; }
        catch { return false; }
    }

    private void SetAutoStart(bool enabled)
    {
        try
        {
            AutoStart.SetEnabled(enabled);
            SetStatus(enabled ? "Tuya Home Tray will start with Windows." : "Tuya Home Tray will no longer start with Windows.");
        }
        catch (Exception ex)
        {
            SetStatus("Could not change the start-up setting: " + ex.Message);
        }
        SyncAutoStartControls(SafeIsAutoStartEnabled());
    }

    /// <summary>Keeps the checkbox, the File menu and the tray menu showing the same value.</summary>
    private void SyncAutoStartControls(bool enabled)
    {
        _syncingAutoStart = true;
        _autoStartCheck.Checked = enabled;
        _menuAutoStartItem.Checked = enabled;
        _trayAutoStartItem.Checked = enabled;
        _syncingAutoStart = false;
    }

    // ---------- Help menu ----------

    private async Task CheckForUpdatesAsync()
    {
        SetStatus("Checking for updates...");
        try
        {
            var result = await UpdateChecker.CheckAsync();
            SetStatus(result.Message);

            if (result.UpdateAvailable)
            {
                var answer = MessageBox.Show(this, result.Message + "\n\nOpen the download page now?",
                    "Update available", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (answer == DialogResult.Yes) OpenUrl(result.PageUrl);
            }
            else
            {
                MessageBox.Show(this, result.Message, "Check for updates", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            SetStatus("Could not check for updates.");
            MessageBox.Show(this, "Could not check for updates:\n" + ex.Message, "Check for updates",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowAbout()
    {
        using var about = new AboutForm(LoadAppIcon(new Size(64, 64)));
        about.ShowDialog(this);
    }

    // ---------- Helpers ----------

    private static void OpenSettingsFile()
    {
        try
        {
            if (!File.Exists(AppConfig.FilePath)) AppConfig.LoadOrCreate();
            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{AppConfig.FilePath}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not open the settings file:\n" + ex.Message, "Tuya Home Tray",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    private static string Explain(Exception ex) => ex switch
    {
        TuyaApiException { Code: 1004 } => "Signature invalid: check AccessId/AccessSecret and that your PC clock is correct.",
        TuyaApiException { Code: 1106 } => "Permission denied: check the Endpoint (data center) and the device permission (Controllable).",
        TuyaApiException { Code: 28841001 } => "IoT Core is not active: subscribe to the free IoT Core trial on iot.tuya.com and authorize it in your project's Service API tab.",
        TuyaApiException api => api.Message,
        HttpRequestException => "Cannot reach Tuya. Check your internet connection.",
        TaskCanceledException => "Tuya did not answer in time. Try again.",
        _ => "Error: " + ex.Message,
    };

    private void SetStatus(string text) => _statusLabel.Text = text;

    private void SetBusy(bool busy, string? status = null)
    {
        _busy = busy;
        UseWaitCursor = busy;
        if (status != null) SetStatus(status);
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var targets = TargetDevices();
        int ticked = _deviceList.CheckedItems.Count;

        _targetLabel.Text = ticked > 0 ? $"{ticked} ticked device(s):" : targets.Count == 1 ? "Selected device:" : "Tick or select devices";
        _refreshButton.Enabled = !_busy && _client != null;

        bool anySwitchable = targets.Any(d => d.Online && d.SwitchCode != null);
        _onButton.Enabled = !_busy && anySwitchable;
        _offButton.Enabled = !_busy && anySwitchable;
        _hideButton.Enabled = !_busy && targets.Any(d => !IsHidden(d));
        _unhideButton.Enabled = !_busy && targets.Any(IsHidden);
    }

    private void HideToTray()
    {
        Hide();

        // Remind once per session where the app went; no Windows info icon, just the message
        if (_trayTipShown) return;
        _trayTipShown = true;
        _trayIcon.ShowBalloonTip(2500, "Tuya Home Tray", "Still running here. Double-click the icon to open.", ToolTipIcon.None);
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        // The X button hides the window; File > Exit or the tray's Exit really quits
        if (!_exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideToTray();
        }
    }

    private void ExitApp()
    {
        _exiting = true;
        _trayIcon.Visible = false;
        _client?.Dispose();
        Application.Exit();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _trayIcon.Dispose();
        base.Dispose(disposing);
    }
}
