using System.Windows;
using System.Windows.Controls;

namespace ModLauncherPro.Views;

public partial class SystemControlView : UserControl
{
    SystemAutomationService? automation;
    Action<string, bool>? showBanner;
    bool volumeLoading;

    public SystemControlView()
    {
        InitializeComponent();
    }

    public void Initialize(SystemAutomationService automation, Action<string, bool> showBanner)
    {
        this.automation = automation;
        this.showBanner = showBanner;
    }

    public void RefreshState()
    {
        volumeLoading = true;
        double vol = SystemControlService.GetMasterVolume();
        VolumeSlider.Value = vol;
        VolumePercentText.Text = $"{vol:0}%";
        UpdateMuteLabel(SystemControlService.IsMuted());
        volumeLoading = false;
    }

    void UpdateMuteLabel(bool muted)
    {
        MuteStatusText.Text = muted
            ? Loc.Instance.T("Sessizde", "Muted")
            : Loc.Instance.T("Sesli", "Active");
    }

    void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (volumeLoading || VolumePercentText == null) return;
        VolumePercentText.Text = $"{e.NewValue:0}%";
        SystemControlService.SetMasterVolume(e.NewValue);
    }

    void MuteVolume_Click(object sender, RoutedEventArgs e)
    {
        bool muted = SystemControlService.ToggleMute();
        UpdateMuteLabel(muted);
    }

    void PowerPlan_Click(object sender, RoutedEventArgs e)
    {
        if (automation == null || (sender as FrameworkElement)?.Tag is not string guid) return;
        automation.SetPowerPlan(guid);
        var name = (sender as FrameworkElement as Wpf.Ui.Controls.Button)?.Content?.ToString() ?? "Power Plan";
        showBanner?.Invoke(Loc.Instance.T($"Güç planı değiştirildi: {name}", $"Power plan applied: {name}"), false);
    }

    void WifiOn_Click(object sender, RoutedEventArgs e) => SystemControlService.SetWifiEnabled(true);
    void WifiOff_Click(object sender, RoutedEventArgs e) => SystemControlService.SetWifiEnabled(false);
    void WifiSettings_Click(object sender, RoutedEventArgs e) => SystemControlService.OpenUri("ms-settings:network-wifi");
    void BluetoothOn_Click(object sender, RoutedEventArgs e) => SystemControlService.SetBluetoothEnabled(true);
    void BluetoothSettings_Click(object sender, RoutedEventArgs e) => SystemControlService.OpenUri("ms-settings:bluetooth");
    void NightLightSettings_Click(object sender, RoutedEventArgs e) => SystemControlService.OpenUri("ms-settings:nightlight");

    void NightFilter_Changed(object sender, RoutedEventArgs e)
    {
        SystemControlService.SetScreenNightFilter(NightFilterCheck.IsChecked == true, NightFilterSlider.Value);
    }

    void NightFilterSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (NightFilterPercentText != null)
            NightFilterPercentText.Text = $"{e.NewValue * 100:0}%";
        if (NightFilterCheck?.IsChecked == true)
            SystemControlService.SetScreenNightFilter(true, e.NewValue);
    }
}
