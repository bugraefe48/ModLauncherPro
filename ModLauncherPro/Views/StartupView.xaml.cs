using System.Windows;
using System.Windows.Controls;

namespace ModLauncherPro.Views;

public partial class StartupView : UserControl
{
    AppData? data;
    Action? saveData;
    Action<string, bool>? showBanner;

    public StartupView()
    {
        InitializeComponent();
    }

    public void Initialize(AppData data, Action saveData, Action<string, bool> showBanner)
    {
        this.data = data;
        this.saveData = saveData;
        this.showBanner = showBanner;
        StartupList.ItemsSource = data.StartupActions;
    }

    void AddStartupApp_Click(object sender, RoutedEventArgs e)
    {
        if (data == null) return;
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Applications (*.exe;*.lnk)|*.exe;*.lnk|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog() != true) return;

        data.StartupActions.Add(new ModeAction
        {
            Type = ActionType.App,
            CustomName = ModeAction.ProcessNameOf(dialog.FileName),
            Target = dialog.FileName
        });
        saveData?.Invoke();
    }

    void AddStartupUrl_Click(object sender, RoutedEventArgs e)
    {
        if (data == null) return;
        data.StartupActions.Add(new ModeAction
        {
            Type = ActionType.Url,
            CustomName = "Web Site",
            Target = "https://www.google.com"
        });
        saveData?.Invoke();
    }

    void RemoveStartupItem_Click(object sender, RoutedEventArgs e)
    {
        if (data != null && (sender as FrameworkElement)?.Tag is ModeAction item)
        {
            data.StartupActions.Remove(item);
            saveData?.Invoke();
        }
    }

    async void RunAllStartup_Click(object sender, RoutedEventArgs e)
    {
        if (data == null) return;
        var errors = await ModeRunner.RunActionsAsync(data.StartupActions, data.Settings);
        if (errors.Count > 0)
            showBanner?.Invoke(string.Join(" | ", errors), true);
        else
            showBanner?.Invoke(Loc.Instance.T("Başlangıç öğeleri çalıştırıldı.", "Startup items launched."), false);
    }

    void Field_LostFocus(object sender, RoutedEventArgs e) => saveData?.Invoke();
}
