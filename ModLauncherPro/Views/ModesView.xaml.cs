using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Wpf.Ui.Controls;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using MessageBoxResult = System.Windows.MessageBoxResult;

namespace ModLauncherPro.Views;

public partial class ModesView : UserControl
{
    AppData? data;
    SystemAutomationService? automation;
    FocusAndProfileService? focus;
    Func<Mode, Task>? runModeAsync;
    Action? stopActiveMode;
    Action? saveData;
    Action? refreshHotkeys;
    Action<string, bool>? showBanner;

    object? selected;

    public ModesView()
    {
        InitializeComponent();
        ColorPaletteControl.ItemsSource = ModeColors.All;
    }

    public void Initialize(
        AppData data,
        SystemAutomationService automation,
        FocusAndProfileService focus,
        Func<Mode, Task> runModeAsync,
        Action stopActiveMode,
        Action saveData,
        Action refreshHotkeys,
        Action<string, bool> showBanner)
    {
        this.data = data;
        this.automation = automation;
        this.focus = focus;
        this.runModeAsync = runModeAsync;
        this.stopActiveMode = stopActiveMode;
        this.saveData = saveData;
        this.refreshHotkeys = refreshHotkeys;
        this.showBanner = showBanner;

        ModeTree.ItemsSource = data.Modes;
        AudioDeviceComboBox.ItemsSource = automation.GetPlaybackDevices();
        ShowPanel(null);
    }

    public void RefreshActiveState()
    {
        if (StopModeButton == null || focus == null) return;
        StopModeButton.Visibility = focus.ActiveMode != null ? Visibility.Visible : Visibility.Collapsed;
    }

    static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    void ModeSearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (data == null) return;
        var q = ModeSearchBox.Text.Trim();
        ModeTree.ItemsSource = string.IsNullOrWhiteSpace(q)
            ? data.Modes
            : data.Modes.Where(m => m.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    void ShowPanel(object? item)
    {
        selected = item;
        EmptyText.Visibility = Visibility.Visible;
        ModePanel.Visibility = Visibility.Collapsed;
        ActionPanel.Visibility = Visibility.Collapsed;

        if (item is Mode mode)
        {
            ModePanel.DataContext = mode;
            ModePanel.Visibility = Visibility.Visible;
            EmptyText.Visibility = Visibility.Collapsed;
            RefreshActiveState();
        }
        else if (item is ModeAction action)
        {
            bool isApp = action.Type == ActionType.App;
            bool isUrl = action.Type == ActionType.Url;
            bool isClose = action.Type == ActionType.CloseApp;
            bool isDelay = action.Type == ActionType.WaitDelay;
            bool isScript = action.Type == ActionType.RunScript;

            ActionPanel.DataContext = action;
            BrowseTargetButton.Visibility = Show(!isUrl && !isDelay && !isScript);
            ArgsPanel.Visibility = Show(isApp);
            BrowserPanel.Visibility = Show(isUrl);
            ForcePanel.Visibility = Show(isClose);
            DelayPanel.Visibility = Show(isDelay);

            ActionPanel.Visibility = Visibility.Visible;
            EmptyText.Visibility = Visibility.Collapsed;
        }
    }

    void ModeTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        => ShowPanel(e.NewValue);

    public void SelectMode(Mode mode)
    {
        if (!string.IsNullOrWhiteSpace(ModeSearchBox.Text))
            ModeSearchBox.Text = "";

        ModeTree.UpdateLayout();
        if (ModeTree.ItemContainerGenerator.ContainerFromItem(mode) is System.Windows.Controls.TreeViewItem item)
        {
            item.IsSelected = true;
            item.BringIntoView();
        }
    }

    void SelectAction(Mode mode, ModeAction action)
    {
        if (!string.IsNullOrWhiteSpace(ModeSearchBox.Text))
            ModeSearchBox.Text = "";

        ModeTree.UpdateLayout();
        if (ModeTree.ItemContainerGenerator.ContainerFromItem(mode) is System.Windows.Controls.TreeViewItem parent)
        {
            parent.IsExpanded = true;
            parent.UpdateLayout();
            if (parent.ItemContainerGenerator.ContainerFromItem(action) is System.Windows.Controls.TreeViewItem child)
            {
                child.IsSelected = true;
                child.BringIntoView();
            }
        }
    }

    string UniqueName(string baseName)
    {
        if (data == null) return baseName;
        var name = baseName;
        int i = 2;
        while (data.Modes.Any(m => m.Name == name))
            name = $"{baseName} {i++}";
        return name;
    }

    void NewMode_Click(object sender, RoutedEventArgs e)
    {
        if (data == null) return;
        var mode = new Mode { Name = UniqueName(Loc.Instance.T("Yeni Mod", "New Mode")) };
        data.Modes.Add(mode);
        saveData?.Invoke();
        SelectMode(mode);
    }

    void DuplicateMode_Click(object sender, RoutedEventArgs e)
    {
        if (data == null || selected is not Mode src) return;
        var copy = new Mode
        {
            Name = UniqueName(src.Name + " " + Loc.Instance.T("(Kopya)", "(Copy)")),
            Color = src.Color,
            EnablePomodoro = src.EnablePomodoro,
            WorkMinutes = src.WorkMinutes,
            BreakMinutes = src.BreakMinutes,
            PowerPlanGuid = src.PowerPlanGuid,
            PreferredAudioDeviceId = src.PreferredAudioDeviceId,
            SetVolumeOnRun = src.SetVolumeOnRun,
            TargetVolume = src.TargetVolume
        };
        foreach (var a in src.Actions)
        {
            copy.Actions.Add(new ModeAction
            {
                Type = a.Type,
                CustomName = a.CustomName,
                Target = a.Target,
                Arguments = a.Arguments,
                BrowserPath = a.BrowserPath,
                ForceClose = a.ForceClose,
                DelayMs = a.DelayMs
            });
        }
        foreach (var b in src.BlockedProcesses)
            copy.BlockedProcesses.Add(b);

        data.Modes.Add(copy);
        saveData?.Invoke();
        SelectMode(copy);
    }

    void DeleteMode_Click(object sender, RoutedEventArgs e)
    {
        if (data == null || selected is not Mode mode) return;
        data.Modes.Remove(mode);
        refreshHotkeys?.Invoke();
        saveData?.Invoke();
        ShowPanel(null);
    }

    void PaletteColor_Click(object sender, RoutedEventArgs e)
    {
        if (selected is Mode mode && sender is System.Windows.Controls.Button btn && btn.Tag is string hex)
        {
            mode.Color = hex;
            saveData?.Invoke();
        }
    }

    void MoveSelected(int delta)
    {
        if (data == null) return;
        if (selected is Mode mode)
        {
            int from = data.Modes.IndexOf(mode);
            int to = from + delta;
            if (to < 0 || to >= data.Modes.Count) return;
            data.Modes.Move(from, to);
            saveData?.Invoke();
            SelectMode(mode);
        }
        else if (selected is ModeAction action)
        {
            var parent = data.Modes.FirstOrDefault(m => m.Actions.Contains(action));
            if (parent is null) return;
            int from = parent.Actions.IndexOf(action);
            int to = from + delta;
            if (to < 0 || to >= parent.Actions.Count) return;
            parent.Actions.Move(from, to);
            saveData?.Invoke();
            SelectAction(parent, action);
        }
    }

    void MoveUp_Click(object sender, RoutedEventArgs e) => MoveSelected(-1);
    void MoveDown_Click(object sender, RoutedEventArgs e) => MoveSelected(1);

    void AddApp_Click(object sender, RoutedEventArgs e)
    {
        if (selected is not Mode mode) return;
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Uygulamalar (*.exe;*.lnk)|*.exe;*.lnk|Tüm dosyalar (*.*)|*.*" };
        if (dialog.ShowDialog() != true) return;
        var action = new ModeAction { Type = ActionType.App, Target = dialog.FileName };
        mode.Actions.Add(action);
        saveData?.Invoke();
        SelectAction(mode, action);
    }

    void AddUrl_Click(object sender, RoutedEventArgs e)
    {
        if (selected is not Mode mode) return;
        var action = new ModeAction { Type = ActionType.Url, Target = "https://" };
        mode.Actions.Add(action);
        saveData?.Invoke();
        SelectAction(mode, action);
    }

    void AddCloseApp_Click(object sender, RoutedEventArgs e)
    {
        if (selected is not Mode mode) return;
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Uygulamalar (*.exe)|*.exe|Tüm dosyalar (*.*)|*.*" };
        if (dialog.ShowDialog() != true) return;
        var action = new ModeAction { Type = ActionType.CloseApp, Target = dialog.FileName };
        mode.Actions.Add(action);
        saveData?.Invoke();
        SelectAction(mode, action);
    }

    void AddDelay_Click(object sender, RoutedEventArgs e)
    {
        if (selected is not Mode mode) return;
        var action = new ModeAction { Type = ActionType.WaitDelay, DelayMs = 2000 };
        mode.Actions.Add(action);
        saveData?.Invoke();
        SelectAction(mode, action);
    }

    void AddScript_Click(object sender, RoutedEventArgs e)
    {
        if (selected is not Mode mode) return;
        var action = new ModeAction { Type = ActionType.RunScript, Target = "Write-Host 'Mod Baslatildi'" };
        mode.Actions.Add(action);
        saveData?.Invoke();
        SelectAction(mode, action);
    }

    void BrowseTarget_Click(object sender, RoutedEventArgs e)
    {
        if (selected is not ModeAction action) return;
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Uygulamalar (*.exe;*.lnk)|*.exe;*.lnk|Tüm dosyalar (*.*)|*.*" };
        if (dialog.ShowDialog() != true) return;
        action.Target = dialog.FileName;
        saveData?.Invoke();
    }

    void BrowseBrowser_Click(object sender, RoutedEventArgs e)
    {
        if (selected is not ModeAction action) return;
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Uygulamalar (*.exe)|*.exe" };
        if (dialog.ShowDialog() != true) return;
        action.BrowserPath = dialog.FileName;
        saveData?.Invoke();
    }

    void DeleteAction_Click(object sender, RoutedEventArgs e)
    {
        if (data == null || selected is not ModeAction action) return;
        var parent = data.Modes.FirstOrDefault(m => m.Actions.Contains(action));
        if (parent is null) return;
        parent.Actions.Remove(action);
        saveData?.Invoke();
        SelectMode(parent);
    }

    async void TestAction_Click(object sender, RoutedEventArgs e)
    {
        if (data == null || selected is not ModeAction action) return;
        var error = await ModeRunner.RunSingleAsync(action, data.Settings);
        if (error != null)
            showBanner?.Invoke(error, true);
        else
            showBanner?.Invoke(Loc.Instance.T($"\"{action.DisplayName}\" başarıyla çalıştırıldı.", $"\"{action.DisplayName}\" executed."), false);
    }

    void Field_LostFocus(object sender, RoutedEventArgs e) => saveData?.Invoke();

    async void RunMode_Click(object sender, RoutedEventArgs e)
    {
        if (data == null || runModeAsync == null || selected is not Mode mode) return;
        if (data.Settings.ConfirmBeforeRun)
        {
            var msg = Loc.Instance.T($"\"{mode.Name}\" çalıştırılsın mı?", $"Run \"{mode.Name}\"?");
            var title = Loc.Instance.T("Modu Çalıştır", "Run Mode");
            if (MessageBox.Show(msg, title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
        }
        await runModeAsync(mode);
        RefreshActiveState();
    }

    void StopMode_Click(object sender, RoutedEventArgs e)
    {
        stopActiveMode?.Invoke();
        RefreshActiveState();
    }

    void RefreshAudioDevices_Click(object sender, RoutedEventArgs e)
    {
        if (automation == null) return;
        AudioDeviceComboBox.ItemsSource = automation.GetPlaybackDevices();
    }

    void AddBlockedApp_Click(object sender, RoutedEventArgs e) => AddBlockedAppFromInput();

    void BlockedAppInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AddBlockedAppFromInput();
    }

    void AddBlockedAppFromInput()
    {
        if (selected is not Mode mode || string.IsNullOrWhiteSpace(BlockedAppInput.Text)) return;
        var cleanName = ModeAction.ProcessNameOf(BlockedAppInput.Text);
        if (!string.IsNullOrWhiteSpace(cleanName) && !mode.BlockedProcesses.Contains(cleanName))
        {
            mode.BlockedProcesses.Add(cleanName);
            saveData?.Invoke();
        }
        BlockedAppInput.Text = "";
    }

    void RemoveBlockedApp_Click(object sender, RoutedEventArgs e)
    {
        if (selected is Mode mode && (sender as FrameworkElement)?.Tag is string appName)
        {
            mode.BlockedProcesses.Remove(appName);
            saveData?.Invoke();
        }
    }

    void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        if (selected is not Mode mode) return;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin
            or Key.None or Key.ImeProcessed)
            return;

        var modifiers = Keyboard.Modifiers;
        if (modifiers == ModifierKeys.None && (key is Key.Back or Key.Delete))
        {
            SetHotkey(mode, "");
            return;
        }
        if (modifiers == ModifierKeys.None) return;
        if (modifiers.HasFlag(ModifierKeys.Control) && modifiers.HasFlag(ModifierKeys.Alt)) return;

        SetHotkey(mode, HotkeyHelper.Format(modifiers, key));
    }

    void ClearHotkey_Click(object sender, RoutedEventArgs e)
    {
        if (selected is Mode mode) SetHotkey(mode, "");
    }

    void SetHotkey(Mode mode, string text)
    {
        if (data == null || focus == null) return;
        if (!string.IsNullOrWhiteSpace(text) && focus.IsHotkeyConflicting(text, data.Modes, mode))
        {
            var conflict = data.Modes.FirstOrDefault(m => m.Id != mode.Id && m.Hotkey.Equals(text, StringComparison.OrdinalIgnoreCase));
            showBanner?.Invoke(Loc.Instance.T(
                $"\"{text}\" kısayolu zaten \"{conflict?.Name}\" modunda kullanılıyor.",
                $"Hotkey \"{text}\" is already used by \"{conflict?.Name}\"."), true);
            return;
        }

        mode.Hotkey = text;
        refreshHotkeys?.Invoke();
        saveData?.Invoke();
    }

    void ExportModes_Click(object sender, RoutedEventArgs e)
    {
        if (data == null) return;
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "JSON (*.json)|*.json",
            FileName = "ModLauncherPro_Modlar.json"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            Storage.Export(dialog.FileName, data.Modes);
            showBanner?.Invoke(Loc.Instance.T("Modlar başarıyla dışa aktarıldı.", "Modes exported successfully."), false);
        }
        catch (Exception ex)
        {
            showBanner?.Invoke(ex.Message, true);
        }
    }

    void ImportModes_Click(object sender, RoutedEventArgs e)
    {
        if (data == null) return;
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "JSON (*.json)|*.json" };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var imported = Storage.Import(dialog.FileName);
            foreach (var m in imported)
            {
                m.Id = Guid.NewGuid();
                m.Name = UniqueName(m.Name);
                data.Modes.Add(m);
            }
            saveData?.Invoke();
            refreshHotkeys?.Invoke();
            showBanner?.Invoke(Loc.Instance.T($"{imported.Count} mod içe aktarıldı.", $"{imported.Count} modes imported."), false);
        }
        catch (Exception ex)
        {
            showBanner?.Invoke(ex.Message, true);
        }
    }
}
