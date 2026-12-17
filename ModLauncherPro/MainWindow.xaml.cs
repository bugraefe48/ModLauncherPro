using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Wpf.Ui.Controls;

namespace ModLauncherPro;

public record PaletteEntry(string Icon, string Title, string KindLabel, Mode? Mode = null, ModeAction? Favorite = null);

public partial class MainWindow : FluentWindow
{
    readonly AppData data;
    readonly TrayService tray;
    readonly HotkeyService hotkeys;
    readonly SystemAutomationService automationService = new();
    readonly FocusAndProfileService focusService = new();
    readonly DispatcherTimer blockerTimer;
    readonly DispatcherTimer bannerTimer;

    bool exiting;

    public bool StartHidden => data.Settings.MinimizeToTray;

    public MainWindow()
    {
        InitializeComponent();

        data = Storage.Load();
        Loaded += (_, _) => ThemeHelper.Apply(data.Settings.Theme, this);

        if (data.Settings.StartWithWindows)
            StartupHelper.Set(true);

        tray = new TrayService(
            data,
            ShowWindow,
            ExitApp,
            ExecuteModeFullAsync,
            () => focusService.StopSession(),
            () => focusService.ActiveMode?.Name);

        hotkeys = new HotkeyService(OnHotkeyPressed);
        RegisterAllHotkeys();

        bannerTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.5) };
        bannerTimer.Tick += (_, _) =>
        {
            bannerTimer.Stop();
            StatusInfoBar.IsOpen = false;
        };

        blockerTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        blockerTimer.Tick += (_, _) =>
        {
            var mode = focusService.ActiveMode;
            if (mode != null && mode.BlockedProcesses.Count > 0)
                automationService.EnforceBlockedApps(mode.BlockedProcesses);
        };
        blockerTimer.Start();

        focusService.OnTimerTick += (remaining, isBreak) =>
        {
            if (focusService.ActiveMode == null) return;
            string status = isBreak ? Loc.Instance.T("Mola", "Break") : Loc.Instance.T("Odak", "Focus");
            Title = $"Mod Launcher Pro — [{status}: {remaining:mm\\:ss}]";
            ActivePomodoroText.Text = $"{status}: {remaining:mm\\:ss}";
        };

        focusService.OnPhaseCompleted += msg => tray.Notify("Pomodoro", msg);
        focusService.OnStateChanged += UpdateActiveModeCard;

        // Alt görünümleri başlat
        ViewModes.Initialize(
            data,
            automationService,
            focusService,
            ExecuteModeFullAsync,
            () => focusService.StopSession(),
            SaveAllData,
            RegisterAllHotkeys,
            ShowBanner);

        ViewStartup.Initialize(data, SaveAllData, ShowBanner);
        ViewFavorites.Initialize(data, SaveAllData, ShowBanner);
        ViewClock.Initialize(data, focusService, SaveAllData, (title, msg) => tray.Notify(title, msg));
        ViewCalendar.Initialize(data, SaveAllData);
        ViewSystem.Initialize(automationService, ShowBanner);

        RefreshWelcomeQuickModes();
        SwitchTab(ViewModes, NavBtnModes);

        System.Windows.Application.Current.SessionEnding += (_, _) => exiting = true;
        System.Windows.Application.Current.Exit += (_, _) =>
        {
            blockerTimer.Stop();
            bannerTimer.Stop();
            ViewClock.StopUiTimers();
            focusService.EndCurrentSession();
            SystemControlService.SetScreenNightFilter(false);
            hotkeys.Dispose();
            tray.Dispose();
        };

        Closing += OnWindowClosing;
    }

    protected override async void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        await automationService.CheckForUpdatesAsync("2.1.0", "bugraefe48", "ModLauncherPro");
    }

    void SaveAllData()
    {
        Storage.Save(data);
        RefreshWelcomeQuickModes();
    }

    void RefreshWelcomeQuickModes()
    {
        var quick = data.Modes.Take(4).ToList();
        WelcomeQuickModes.ItemsSource = quick;
        WelcomeQuickSection.Visibility = quick.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void RegisterAllHotkeys()
    {
        var failed = hotkeys.RegisterAll(data.Modes);
        if (failed.Count > 0)
        {
            tray.Notify(
                Loc.Instance.T("Kısayol Uyarısı", "Hotkey Warning"),
                string.Join(", ", failed.Select(m => $"{m.Name} ({m.Hotkey})")));
        }
    }

    void ShowBanner(string message, bool isError)
    {
        StatusInfoBar.Title = isError ? Loc.Instance.T("Uyarı", "Notice") : Loc.Instance.T("Bilgi", "Info");
        StatusInfoBar.Message = message;
        StatusInfoBar.Severity = isError ? InfoBarSeverity.Warning : InfoBarSeverity.Success;
        StatusInfoBar.IsOpen = true;
        bannerTimer.Stop();
        bannerTimer.Start();
    }

    void UpdateActiveModeCard()
    {
        var active = focusService.ActiveMode;
        if (active == null)
        {
            ActiveStatusCard.Visibility = Visibility.Collapsed;
            Title = "Mod Launcher Pro";
        }
        else
        {
            ActiveStatusCard.Visibility = Visibility.Visible;
            ActiveModeNameText.Text = active.Name;
            try
            {
                ActiveModeDot.Fill = (Brush)new BrushConverter().ConvertFromString(active.Color)!;
            }
            catch { }

            if (active.EnablePomodoro)
            {
                string phase = focusService.IsBreakTime ? Loc.Instance.T("Mola", "Break") : Loc.Instance.T("Odak", "Focus");
                ActivePomodoroText.Text = $"{phase}: {focusService.RemainingTime:mm\\:ss}";
            }
            else
            {
                ActivePomodoroText.Text = Loc.Instance.T("Çalışıyor", "Active");
                Title = $"Mod Launcher Pro — [{active.Name}]";
            }
        }
        ViewModes.RefreshActiveState();
    }

    // ---------- Merkezi Mod Çalıştırma ----------

    async Task ExecuteModeFullAsync(Mode mode)
    {
        var errors = await automationService.ExecuteModeAsync(mode, data.Settings);
        focusService.StartSession(mode);
        UpdateActiveModeCard();

        if (errors.Count > 0)
        {
            var errSummary = string.Join(" | ", errors);
            ShowBanner(errSummary, true);
            tray.Notify(Loc.Instance.T("Bazı eylemler çalışmadı", "Some actions failed"), string.Join("\n", errors));
        }
        else
        {
            ShowBanner(Loc.Instance.T($"\"{mode.Name}\" başlatıldı.", $"\"{mode.Name}\" launched."), false);
        }
    }

    void StopActiveMode_Click(object sender, RoutedEventArgs e) => focusService.StopSession();

    // ---------- Komut Paleti (Ctrl + K) ----------

    void OpenCommandPalette_Click(object sender, RoutedEventArgs e) => ToggleCommandPalette(forceOpen: true);

    void ToggleCommandPalette(bool? forceOpen = null)
    {
        bool open = forceOpen ?? (CommandPaletteOverlay.Visibility != Visibility.Visible);
        CommandPaletteOverlay.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (!open) return;

        CommandSearchBox.Text = "";
        UpdatePaletteResults("");
        CommandSearchBox.Focus();
    }

    void UpdatePaletteResults(string query)
    {
        var q = query.Trim();
        var entries = new List<PaletteEntry>();

        string modeBadge = Loc.Instance.T("Mod", "Mode");
        string favBadge = Loc.Instance.T("Favori", "Favorite");

        foreach (var m in data.Modes)
        {
            if (string.IsNullOrEmpty(q) || m.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
                entries.Add(new PaletteEntry("▶", m.Name, modeBadge, Mode: m));
        }

        foreach (var f in data.Favorites)
        {
            if (string.IsNullOrEmpty(q) ||
                f.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                f.Target.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                entries.Add(new PaletteEntry(f.Icon, f.DisplayName, favBadge, Favorite: f));
            }
        }

        CommandResultsList.ItemsSource = entries;
        if (entries.Count > 0)
            CommandResultsList.SelectedIndex = 0;
    }

    void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            ToggleCommandPalette();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (CommandPaletteOverlay.Visibility == Visibility.Visible)
            {
                CommandPaletteOverlay.Visibility = Visibility.Collapsed;
                e.Handled = true;
            }
            else if (HelpOverlay.Visibility == Visibility.Visible)
            {
                HelpOverlay.Visibility = Visibility.Collapsed;
                e.Handled = true;
            }
        }
    }

    void CommandPaletteBackdrop_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource == CommandPaletteOverlay)
            CommandPaletteOverlay.Visibility = Visibility.Collapsed;
    }

    void CommandSearchBox_TextChanged(object sender, TextChangedEventArgs e) =>
        UpdatePaletteResults(CommandSearchBox.Text);

    async void CommandSearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down && CommandResultsList.Items.Count > 0)
        {
            CommandResultsList.SelectedIndex = Math.Min(CommandResultsList.SelectedIndex + 1, CommandResultsList.Items.Count - 1);
            e.Handled = true;
        }
        else if (e.Key == Key.Up && CommandResultsList.Items.Count > 0)
        {
            CommandResultsList.SelectedIndex = Math.Max(CommandResultsList.SelectedIndex - 1, 0);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && CommandResultsList.SelectedItem is PaletteEntry entry)
        {
            e.Handled = true;
            await ExecutePaletteEntryAsync(entry);
        }
    }

    async void CommandResultsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (CommandResultsList.SelectedItem is PaletteEntry entry)
            await ExecutePaletteEntryAsync(entry);
    }

    async Task ExecutePaletteEntryAsync(PaletteEntry entry)
    {
        CommandPaletteOverlay.Visibility = Visibility.Collapsed;
        if (entry.Mode != null)
        {
            await ExecuteModeFullAsync(entry.Mode);
        }
        else if (entry.Favorite != null)
        {
            var err = await ModeRunner.TryExecuteAsync(entry.Favorite, data.Settings);
            if (err != null) ShowBanner(err, true);
        }
    }

    // ---------- Karşılama & Navigasyon ----------

    void EnterDashboard_Click(object sender, RoutedEventArgs e)
    {
        WelcomeScreen.Visibility = Visibility.Collapsed;
        DashboardScreen.Visibility = Visibility.Visible;
    }

    void BackToWelcome_Click(object sender, RoutedEventArgs e)
    {
        DashboardScreen.Visibility = Visibility.Collapsed;
        WelcomeScreen.Visibility = Visibility.Visible;
    }

    async void WelcomeQuickMode_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Mode mode)
        {
            EnterDashboard_Click(sender, e);
            await ExecuteModeFullAsync(mode);
        }
    }

    void SwitchTab(UIElement activeView, Wpf.Ui.Controls.Button activeNav)
    {
        ViewModes.Visibility = Visibility.Collapsed;
        ViewStartup.Visibility = Visibility.Collapsed;
        ViewFavorites.Visibility = Visibility.Collapsed;
        ViewClock.Visibility = Visibility.Collapsed;
        ViewCalendar.Visibility = Visibility.Collapsed;
        ViewSystem.Visibility = Visibility.Collapsed;

        var navButtons = new[] { NavBtnModes, NavBtnStartup, NavBtnFavorites, NavBtnClock, NavBtnCalendar, NavBtnSystem };
        foreach (var btn in navButtons)
            btn.Appearance = btn == activeNav ? ControlAppearance.Primary : ControlAppearance.Transparent;

        activeView.Visibility = Visibility.Visible;
    }

    void NavModes_Click(object sender, RoutedEventArgs e) => SwitchTab(ViewModes, NavBtnModes);
    void NavStartup_Click(object sender, RoutedEventArgs e) => SwitchTab(ViewStartup, NavBtnStartup);
    void NavFavorites_Click(object sender, RoutedEventArgs e) => SwitchTab(ViewFavorites, NavBtnFavorites);

    void NavClock_Click(object sender, RoutedEventArgs e)
    {
        ViewClock.RefreshFocusStats();
        SwitchTab(ViewClock, NavBtnClock);
    }

    void NavCalendar_Click(object sender, RoutedEventArgs e) => SwitchTab(ViewCalendar, NavBtnCalendar);

    void NavSystem_Click(object sender, RoutedEventArgs e)
    {
        ViewSystem.RefreshState();
        SwitchTab(ViewSystem, NavBtnSystem);
    }

    void OpenHelp_Click(object sender, RoutedEventArgs e) => HelpOverlay.Visibility = Visibility.Visible;
    void CloseHelp_Click(object sender, RoutedEventArgs e) => HelpOverlay.Visibility = Visibility.Collapsed;

    // ---------- Yaşam Döngüsü, Kısayol & Ayarlar ----------

    public async Task RunStartupItemsAsync()
    {
        if (data.StartupActions.Count == 0) return;
        await ModeRunner.RunActionsAsync(data.StartupActions, data.Settings);
    }

    async void OnHotkeyPressed(Mode mode) => await ExecuteModeFullAsync(mode);

    void OnWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        Storage.Save(data);
        if (!exiting && data.Settings.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
        }
    }

    public void ShowWindow()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    void ExitApp()
    {
        exiting = true;
        focusService.EndCurrentSession();
        Storage.Save(data);
        System.Windows.Application.Current.Shutdown();
    }

    void Settings_Click(object sender, RoutedEventArgs e)
    {
        var window = new SettingsWindow(data, OnSettingsChanged, OnModesImported) { Owner = this };
        window.ShowDialog();
    }

    void OnSettingsChanged()
    {
        SaveAllData();
        ThemeHelper.Apply(data.Settings.Theme, this);
        StartupHelper.Set(data.Settings.StartWithWindows);
    }

    void OnModesImported()
    {
        SaveAllData();
        RegisterAllHotkeys();
    }
}
