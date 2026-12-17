using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ModLauncherPro.Views;

public partial class FavoritesView : UserControl
{
    AppData? data;
    Action? saveData;
    Action<string, bool>? showBanner;

    public FavoritesView()
    {
        InitializeComponent();
    }

    public void Initialize(AppData data, Action saveData, Action<string, bool> showBanner)
    {
        this.data = data;
        this.saveData = saveData;
        this.showBanner = showBanner;
        ApplyFilter();
    }

    void ApplyFilter()
    {
        if (data == null) return;
        var q = FavSearchBox.Text.Trim();
        FavoritesGrid.ItemsSource = string.IsNullOrWhiteSpace(q)
            ? data.Favorites
            : data.Favorites.Where(f =>
                f.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                f.Target.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    void FavSearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    void AddFavApp_Click(object sender, RoutedEventArgs e)
    {
        if (data == null) return;
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Applications (*.exe;*.lnk)|*.exe;*.lnk|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog() != true) return;

        data.Favorites.Add(new ModeAction
        {
            Type = ActionType.App,
            CustomName = ModeAction.ProcessNameOf(dialog.FileName),
            Target = dialog.FileName
        });
        saveData?.Invoke();
        ApplyFilter();
    }

    void AddFavUrl_Click(object sender, RoutedEventArgs e) => AddUrlFromInput();

    void FavUrlInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AddUrlFromInput();
    }

    void AddUrlFromInput()
    {
        if (data == null) return;
        var url = string.IsNullOrWhiteSpace(FavUrlInput.Text) ? "https://www.youtube.com" : FavUrlInput.Text.Trim();
        data.Favorites.Add(new ModeAction
        {
            Type = ActionType.Url,
            CustomName = url.Replace("https://", "").Replace("http://", "").Split('/')[0],
            Target = url
        });
        FavUrlInput.Text = "";
        saveData?.Invoke();
        ApplyFilter();
    }

    void RemoveFavItem_Click(object sender, RoutedEventArgs e)
    {
        if (data != null && (sender as FrameworkElement)?.Tag is ModeAction item)
        {
            data.Favorites.Remove(item);
            saveData?.Invoke();
            ApplyFilter();
        }
    }

    async void LaunchFavItem_Click(object sender, RoutedEventArgs e)
    {
        if (data == null || (sender as FrameworkElement)?.Tag is not ModeAction item) return;
        var err = await ModeRunner.TryExecuteAsync(item, data.Settings);
        if (err != null)
            showBanner?.Invoke(err, true);
    }

    void Field_LostFocus(object sender, RoutedEventArgs e) => saveData?.Invoke();
}
