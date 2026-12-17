using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using AudioSwitcher.AudioApi.CoreAudio;

namespace ModLauncherPro;

public record AudioDeviceOption(string Id, string Name);

public class SystemAutomationService
{
    // 1. Tek Merkezden Mod Çalıştırma: Tüm Aksiyonlar + Güç Planı + Ses Cihazı + Ses Seviyesi
    public async Task<List<string>> ExecuteModeAsync(Mode mode, AppSettings settings)
    {
        var errors = await ModeRunner.RunActionsAsync(mode.Actions, settings);

        if (!string.IsNullOrWhiteSpace(mode.PowerPlanGuid))
        {
            try { SetPowerPlan(mode.PowerPlanGuid); }
            catch (Exception ex) { errors.Add($"Güç Planı: {ex.Message}"); }
        }

        if (!string.IsNullOrWhiteSpace(mode.PreferredAudioDeviceId))
        {
            try { SetDefaultAudioDevice(mode.PreferredAudioDeviceId); }
            catch (Exception ex) { errors.Add($"Ses Cihazı: {ex.Message}"); }
        }

        if (mode.SetVolumeOnRun)
        {
            try { SystemControlService.SetMasterVolume(mode.TargetVolume); }
            catch (Exception ex) { errors.Add($"Ses Seviyesi: {ex.Message}"); }
        }

        return errors;
    }

    public Task ExecuteModeActionsAsync(Mode mode) =>
        ExecuteModeAsync(mode, new AppSettings());

    // 2. PowerShell Komutu Çalıştırma
    public void RunPowerShellCommand(string command) =>
        ModeRunner.RunPowerShell(command);

    // 3. Windows Güç Planı Değiştirme
    // Dengeli: 381b4222-f694-41f0-9685-ff5bb260df2e
    // Yüksek Performans: 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c
    // Güç Tasarrufu: a1841308-3541-4fab-bc81-f71556f20b4a
    public void SetPowerPlan(string planGuid)
    {
        if (!Guid.TryParse(planGuid, out var validGuid)) return;
        using var proc = Process.Start(new ProcessStartInfo
        {
            FileName = "powercfg",
            Arguments = $"/setactive {validGuid}",
            CreateNoWindow = true,
            UseShellExecute = false
        });
    }

    // 4. Dikkat Dağıtıcı Uygulama Engelleyici
    public void EnforceBlockedApps(IEnumerable<string> blockedProcesses)
    {
        if (blockedProcesses == null) return;

        foreach (var appName in blockedProcesses)
        {
            var cleanName = ModeAction.ProcessNameOf(appName);
            if (string.IsNullOrWhiteSpace(cleanName)) continue;

            var processes = Process.GetProcessesByName(cleanName);
            try
            {
                foreach (var proc in processes)
                {
                    try { proc.Kill(); } catch { }
                }
            }
            finally
            {
                foreach (var proc in processes)
                    proc.Dispose();
            }
        }
    }

    // 5. GitHub Releases Otomatik Güncelleme Kontrolü
    public async Task CheckForUpdatesAsync(string currentVersion, string repoOwner, string repoName)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            client.DefaultRequestHeaders.Add("User-Agent", "ModLauncherPro-Updater");

            var url = $"https://api.github.com/repos/{repoOwner}/{repoName}/releases/latest";
            var response = await client.GetStringAsync(url);

            using var doc = JsonDocument.Parse(response);
            var latestTag = doc.RootElement.GetProperty("tag_name").GetString()?.TrimStart('v');
            var releaseUrl = doc.RootElement.GetProperty("html_url").GetString();

            if (!string.IsNullOrEmpty(latestTag) &&
                Version.TryParse(latestTag, out var latestVer) &&
                Version.TryParse(currentVersion, out var curVer) &&
                latestVer > curVer)
            {
                var result = MessageBox.Show(
                    $"Yeni bir sürüm mevcut (v{latestTag})! GitHub sayfasına gidip indirmek ister misiniz?",
                    "Güncelleme Mevcut",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);

                if (result == MessageBoxResult.Yes && !string.IsNullOrEmpty(releaseUrl))
                {
                    using var proc = Process.Start(new ProcessStartInfo(releaseUrl) { UseShellExecute = true });
                }
            }
        }
        catch { /* İnternet yoksa veya repo gizliyse sessizce geç */ }
    }

    // 6. Aktif Ses Çıkış Cihazlarını Listele
    public List<AudioDeviceOption> GetPlaybackDevices()
    {
        bool en = !Loc.Instance.IsTurkish;
        var list = new List<AudioDeviceOption>
        {
            new("", en ? "Do not change (Default)" : "Değiştirme (Varsayılan)")
        };
        try
        {
            using var controller = new CoreAudioController();
            var devices = controller.GetPlaybackDevices(AudioSwitcher.AudioApi.DeviceState.Active);
            foreach (var d in devices)
            {
                list.Add(new AudioDeviceOption(d.Id.ToString(), d.FullName));
            }
        }
        catch { }
        return list;
    }

    // 7. Varsayılan Ses Çıkış Cihazını Değiştir
    public void SetDefaultAudioDevice(string deviceId)
    {
        if (!Guid.TryParse(deviceId, out var guid)) return;
        using var controller = new CoreAudioController();
        var device = controller.GetDevice(guid);
        device?.SetAsDefault();
    }
}
