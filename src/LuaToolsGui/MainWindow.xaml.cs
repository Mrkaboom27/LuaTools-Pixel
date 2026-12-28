using System.Windows;
using LuaToolsGui.Services;
using LuaToolsGui.ViewModels;
using LuaToolsGui.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace LuaToolsGui;

public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly SettingsService _settings;
    private System.Windows.Forms.NotifyIcon? _trayIcon;
    private bool _reallyExiting; // true once the user picks tray "Exit". Lets the close go through
    private readonly IServiceProvider _services;
    private readonly Dictionary<string, Rect> _restoreBounds = new();
    private bool _compactPanels;
    private bool _isApplyingLayout;
    private readonly System.Windows.Threading.DispatcherTimer _taskbarClockTimer = new();

    public MainWindow(MainViewModel viewModel, IServiceProvider services, SettingsService settings)
    {
        _settings = settings;
        _services = services;
        SettingsView.ApplySavedTheme();
        InitializeComponent();
        DataContext = viewModel;

        _taskbarClockTimer.Interval = TimeSpan.FromSeconds(15);
        _taskbarClockTimer.Tick += (_, _) => UpdateTaskbarClock();
        UpdateTaskbarClock();
        _taskbarClockTimer.Start();

        LibraryHost.Content = services.GetRequiredService<HomeView>();
        WorkspaceTitle.Text = "HOME";

        InitializeTrayIcon();
        Closing += OnWindowClosing;

        DesktopCanvas.SizeChanged += DesktopCanvas_SizeChanged;

        Loaded += async (_, _) =>
        {
            LoadLayoutPreference();
            ApplyDesktopLayout();
            try { await viewModel.InitializeAsync(); }
            catch { /* auth restore failed (e.g. offline). UI still loads as guest */ }
        };
    }

    // ── System tray ─────────────────────────────────────────────────
    private void InitializeTrayIcon()
    {
        _trayIcon = new System.Windows.Forms.NotifyIcon { Text = "LuaTools", Visible = false };
        try
        {
            using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/icon.ico"))?.Stream;
            if (stream is not null) _trayIcon.Icon = new System.Drawing.Icon(stream);
        }
        catch { /* fall back to no icon. Tray menu still works */ }

        _trayIcon.DoubleClick += (_, _) => RestoreFromTray();

        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add(LuaToolsGui.Resources.Strings.Tray_Open, null, (_, _) => RestoreFromTray());
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add(LuaToolsGui.Resources.Strings.Tray_Exit, null, (_, _) => ExitApp());
        _trayIcon.ContextMenuStrip = menu;
    }

    /// <summary>Clicking the window's close (X) button hides to the tray instead of quitting, when the
    /// MinimizeToTray setting is on OR the app was launched with --tray-locked (the loader passes this to
    /// keep the backend alive. Session-only, doesn't touch the saved setting). Either way, only the tray
    /// "Exit" item (which sets _reallyExiting) actually closes the app.</summary>
    private void OnWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_reallyExiting && (_settings.MinimizeToTray || Program.SessionTrayLock))
        {
            e.Cancel = true;
            Hide();
            if (_trayIcon is not null) _trayIcon.Visible = true;
            return;
        }
        _trayIcon?.Dispose();

        // ShutdownMode is OnExplicitShutdown (a silent/--minimized launch never shows a window, so
        // OnLastWindowClose would otherwise tear the app down before it does anything), so a real
        // window close has to ask for shutdown itself instead of relying on the window count.
        Application.Current.Shutdown();
    }

    /// <summary>Quit for real from the tray "Exit" item (bypasses close-to-tray).</summary>
    private void ExitApp()
    {
        _reallyExiting = true;
        if (_trayIcon is not null) _trayIcon.Visible = false;
        Close();
    }

    /// <summary>Bring the window back from the tray (tray double-click, "Open" menu, or Minimize-to-tray
    /// being turned off in Settings).</summary>
    public void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        if (_trayIcon is not null) _trayIcon.Visible = false;

        // Activate() alone often loses to Windows' foreground rules when the request comes from another
        // process (a relaunch). Bouncing Topmost reliably pulls the window to the front.
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    /// <summary>Launch tray-only for a headless install (luatools://install/silent/&lt;id&gt;): show the tray
    /// icon but never surface the window. The app sits in the background and reports via a balloon tip.</summary>
    public void StartSilent()
    {
        if (_trayIcon is not null) _trayIcon.Visible = true;
    }

    /// <summary>Pop a Windows balloon from the tray icon. Reports a silent install's outcome.</summary>
    public void ShowInstallNotification(string message, bool error)
    {
        if (_trayIcon is null) return;
        _trayIcon.Visible = true;
        _trayIcon.ShowBalloonTip(
            5000,
            "LuaTools",
            message,
            error ? System.Windows.Forms.ToolTipIcon.Error : System.Windows.Forms.ToolTipIcon.Info);
    }

    private void ShowPage(Type pageType)
    {
        StartMenuPanel.Visibility = Visibility.Collapsed;
        LibraryHost.Content = _services.GetRequiredService(pageType);
        WorkspaceTitle.Text = pageType == typeof(HomeView) ? "HOME"
            : pageType == typeof(DownloadsView) ? "DOWNLOADS"
            : pageType == typeof(BuildsView) ? "BUILDS"
            : pageType == typeof(FixesView) ? "FIXES"
            : pageType == typeof(PluginView) ? "PLUGIN MANAGER"
            : pageType == typeof(ModeView) ? "MODE"
            : pageType == typeof(SettingsView) ? "SETTINGS"
            : pageType == typeof(DownloadView) ? "ADD TO LIBRARY"
            : pageType == typeof(ManageView) ? "LIBRARY" : "WORKSPACE";
        LibraryWindow.Visibility = Visibility.Visible;
        if (_compactPanels) FocusWindow(LibraryWindow);
        else StoreWindow.Visibility = Visibility.Collapsed;
    }

    public void NavigateToHome() => ShowPage(typeof(HomeView));
    public void NavigateToAdd() => ShowPage(typeof(DownloadView));
    public void NavigateToDownloads() => ShowPage(typeof(DownloadsView));
    public void NavigateToManage() => ShowPage(typeof(ManageView));
    public void NavigateToBuilds() => ShowPage(typeof(BuildsView));
    public void NavigateToSettings() => ShowPage(typeof(SettingsView));
    public void NavigateToFixes() => ShowPage(typeof(FixesView));
    public void NavigateToPlugin() => ShowPage(typeof(PluginView));
    public void NavigateToMode() => ShowPage(typeof(ModeView));

    private Border GetWindow(string name) => name == "Store" ? StoreWindow : LibraryWindow;

    private void FocusWindow(Border window)
    {
        Canvas.SetZIndex(StoreWindow, window == StoreWindow ? 10 : 2);
        Canvas.SetZIndex(LibraryWindow, window == LibraryWindow ? 10 : 2);
    }

    private void Window_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (sender is not Thumb { Tag: string name }) return;
        var window = GetWindow(name);
        FocusWindow(window);
        Canvas.SetLeft(window, Math.Max(0, Canvas.GetLeft(window) + e.HorizontalChange));
        Canvas.SetTop(window, Math.Max(0, Canvas.GetTop(window) + e.VerticalChange));
    }

    private void Window_ResizeDelta(object sender, DragDeltaEventArgs e)
    {
        if (sender is not Thumb { Tag: string name }) return;
        var window = GetWindow(name);
        window.Width = Math.Max(window.MinWidth, window.ActualWidth + e.HorizontalChange);
        window.Height = Math.Max(window.MinHeight, window.ActualHeight + e.VerticalChange);
        FocusWindow(window);
    }

    private void Window_Minimize_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string name }) GetWindow(name).Visibility = Visibility.Collapsed;
    }

    private void Window_Close_Click(object sender, RoutedEventArgs e) => Window_Minimize_Click(sender, e);

    private void Window_Maximize_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string name }) return;
        var window = GetWindow(name);
        if (!_restoreBounds.ContainsKey(name))
        {
            _restoreBounds[name] = new Rect(Canvas.GetLeft(window), Canvas.GetTop(window), window.Width, window.Height);
            Canvas.SetLeft(window, 8);
            Canvas.SetTop(window, 8);
            window.Width = Math.Max(500, DesktopCanvas.ActualWidth - 16);
            window.Height = Math.Max(350, DesktopCanvas.ActualHeight - 16);
        }
        else
        {
            var rect = _restoreBounds[name];
            Canvas.SetLeft(window, rect.X);
            Canvas.SetTop(window, rect.Y);
            window.Width = rect.Width;
            window.Height = rect.Height;
            _restoreBounds.Remove(name);
        }
        FocusWindow(window);
    }

    private void UpdateTaskbarClock()
    {
        var now = DateTime.Now;
        TaskbarClock.Text = now.ToString("h:mm tt");
        TaskbarDate.Text = now.ToString("ddd, d MMM");
    }

    private void MainWindow_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape && StartMenuPanel.Visibility == Visibility.Visible)
        {
            StartMenuPanel.Visibility = Visibility.Collapsed;
            e.Handled = true;
        }
        else if (e.Key == System.Windows.Input.Key.F1)
        {
            NavigateToHome();
            e.Handled = true;
        }
    }

    private void StartMenu_Click(object sender, RoutedEventArgs e)
    {
        StartMenuPanel.Visibility = StartMenuPanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed : Visibility.Visible;
        if (StartMenuPanel.Visibility == Visibility.Visible)
            StartMenuPanel.Focus();
    }

    private void StartMenuClose_Click(object sender, RoutedEventArgs e)
        => StartMenuPanel.Visibility = Visibility.Collapsed;

    private void ExitFromStartMenu_Click(object sender, RoutedEventArgs e)
    {
        StartMenuPanel.Visibility = Visibility.Collapsed;
        ExitApp();
    }

    private void DesktopHome_Click(object sender, RoutedEventArgs e) => NavigateToHome();

    private void DesktopStore_Click(object sender, RoutedEventArgs e)
    {
        StartMenuPanel.Visibility = Visibility.Collapsed;
        if (_compactPanels)
        {
            StoreHost.Content ??= _services.GetRequiredService<DownloadView>();
            StoreWindow.Visibility = Visibility.Visible;
            FocusWindow(StoreWindow);
        }
        else ShowPage(typeof(DownloadView));
    }

    private void DesktopLibrary_Click(object sender, RoutedEventArgs e)
    {
        ShowPage(typeof(ManageView));
    }

    private void DesktopSettings_Click(object sender, RoutedEventArgs e) => ShowPage(typeof(SettingsView));
    private void DesktopSetup_Click(object sender, RoutedEventArgs e)
    {
        StartMenuPanel.Visibility = Visibility.Collapsed;
        if (DataContext is MainViewModel viewModel)
            viewModel.Onboarding.IsOpen = true;
    }
    private void DesktopBuilds_Click(object sender, RoutedEventArgs e) => ShowPage(typeof(BuildsView));
    private void DesktopMode_Click(object sender, RoutedEventArgs e) => ShowPage(typeof(ModeView));
    private void DesktopPlugin_Click(object sender, RoutedEventArgs e) => ShowPage(typeof(PluginView));
    private void DesktopDownloads_Click(object sender, RoutedEventArgs e) => ShowPage(typeof(DownloadsView));
    private void DesktopFixes_Click(object sender, RoutedEventArgs e) => ShowPage(typeof(FixesView));


    private string LayoutPreferencePath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LuaTools", "desktop-layout.txt");

    private void LoadLayoutPreference()
    {
        try
        {
            _compactPanels = System.IO.File.Exists(LayoutPreferencePath)
                && System.IO.File.ReadAllText(LayoutPreferencePath).Trim()
                    .Equals("floating", StringComparison.OrdinalIgnoreCase);
        }
        catch { _compactPanels = false; }
    }

    private void SaveLayoutPreference()
    {
        try
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LayoutPreferencePath)!);
            System.IO.File.WriteAllText(LayoutPreferencePath, _compactPanels ? "floating" : "workspace");
        }
        catch { }
    }

    private void ApplyDesktopLayout()
    {
        if (DesktopCanvas.ActualWidth <= 0 || DesktopCanvas.ActualHeight <= 0) return;
        _isApplyingLayout = true;
        try
        {
            LayoutModeButton.Content = _compactPanels ? "FLOATING PANELS: ON" : "FLOATING PANELS: OFF";
            if (_compactPanels)
            {
                StoreHost.Content ??= _services.GetRequiredService<DownloadView>();
                StoreWindow.Visibility = Visibility.Visible;
                LibraryWindow.Visibility = Visibility.Visible;
                Canvas.SetLeft(StoreWindow, 24);
                Canvas.SetTop(StoreWindow, 24);
                StoreWindow.Width = 550;
                StoreWindow.Height = 370;
                Canvas.SetLeft(LibraryWindow, Math.Max(40, DesktopCanvas.ActualWidth - 660));
                Canvas.SetTop(LibraryWindow, 110);
                LibraryWindow.Width = 620;
                LibraryWindow.Height = 440;
                FocusWindow(LibraryWindow);
            }
            else
            {
                StoreWindow.Visibility = Visibility.Collapsed;
                LibraryWindow.Visibility = Visibility.Visible;
                Canvas.SetLeft(LibraryWindow, 164);
                Canvas.SetTop(LibraryWindow, 18);
                LibraryWindow.Width = Math.Max(560, DesktopCanvas.ActualWidth - 182);
                LibraryWindow.Height = Math.Max(420, DesktopCanvas.ActualHeight - 24);
                FocusWindow(LibraryWindow);
            }
        }
        finally { _isApplyingLayout = false; }
    }

    private void LayoutMode_Click(object sender, RoutedEventArgs e)
    {
        _compactPanels = !_compactPanels;
        SaveLayoutPreference();
        ApplyDesktopLayout();
    }

    private void DesktopCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_compactPanels && !_isApplyingLayout)
            ApplyDesktopLayout();
    }

    // "Restart Steam" is an action, not a page: run the command, don't leave it selected.
    private void RestartSteam_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.RestartSteamCommand.Execute(null);
    }
}
