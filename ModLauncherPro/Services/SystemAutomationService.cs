using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using AudioSwitcher.AudioApi.CoreAudio;

namespace ModLauncherPro;

public record AudioDeviceOption(string Id, string Name);

public class SystemAutomationService
{
    // 1. Mod Aksiyonlarını Sırayla Çalıştır (Uygulama, URL, Kapatma, Bekleme, Script)
    public async Task ExecuteModeActionsAsync(Mode mode)
    {
        foreach (var action in mode.Actions)
        {
            try
            {
                switch (action.Type)
                {
                    case ActionType.App:
                        if (!string.IsNullOrWhiteSpace(action.Target))
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = action.Target,
                                Arguments = action.Arguments,
                                UseShellExecute = true
                            });
                        }
                        break;

                    case ActionType.Url:
                        if (!string.IsNullOrWhiteSpace(action.Target))
                        {
                            if (!string.IsNullOrWhiteSpace(action.BrowserPath))
                            {
                                Process.Start(new ProcessStartInfo
                                {
                                    FileName = action.BrowserPath,
                                    Arguments = action.Target,
                                    UseShellExecute = true
                                });
                            }
                            else
                            {
                                Process.Start(new ProcessStartInfo(action.Target) { UseShellExecute = true });
                            }
                        }
                        break;

                    case ActionType.CloseApp:
                        var procName = ModeAction.ProcessNameOf(action.Target);
                        if (!string.IsNullOrWhiteSpace(procName))
                        {
                            foreach (var proc in Process.GetProcessesByName(procName))
                            {
                                try
                                {
                                    if (action.ForceClose)
                                        proc.Kill();
                                    else
                                        proc.CloseMainWindow();
                                }
                                catch { }
                            }
                        }
                        break;

                    case ActionType.WaitDelay:
                        await Task.Delay(action.DelayMs > 0 ? action.DelayMs : 1000);
                        break;

                    case ActionType.RunScript:
                        if (!string.IsNullOrWhiteSpace(action.Target))
                            RunPowerShellCommand(action.Target);
                        break;
                }
            }
            catch { /* Tek bir aksiyon hata verirse diğerleri çalışmaya devam etsin */ }
        }

        // Güç planı tanımlıysa uygula
        if (!string.IsNullOrWhiteSpace(mode.PowerPlanGuid))
        {
            SetPowerPlan(mode.PowerPlanGuid);
        }

        // Ses çıkış cihazı tanımlıysa değiştir
        if (!string.IsNullOrWhiteSpace(mode.PreferredAudioDeviceId))
        {
            SetDefaultAudioDevice(mode.PreferredAudioDeviceId);
        }

        // Moda özel ses seviyesi aktifse uygula
        if (mode.SetVolumeOnRun)
        {
            SystemControlService.SetMasterVolume(mode.TargetVolume);
        }
    }

    // 2. PowerShell Komutu Çalıştırma
    public void RunPowerShellCommand(string command)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{command}\"",
            CreateNoWindow = true,
            UseShellExecute = false
        };
        Process.Start(psi);
    }

    // 3. Windows Güç Planı Değiştirme
    // Dengeli: 381b4222-f694-41f0-9685-ff5bb260df2e
    // Yüksek Performans: 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c
    // Güç Tasarrufu: a1841308-3541-4fab-bc81-f71556f20b4a
    public void SetPowerPlan(string planGuid)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powercfg",
            Arguments = $"/setactive {planGuid}",
            CreateNoWindow = true,
            UseShellExecute = false
        };
        Process.Start(psi);
    }

    // 4. Dikkat Dağıtıcı Uygulama Engelleyici
    public void EnforceBlockedApps(IEnumerable<string> blockedProcesses)
    {
        if (blockedProcesses == null) return;

        foreach (var appName in blockedProcesses)
        {
            var cleanName = ModeAction.ProcessNameOf(appName);
            if (string.IsNullOrWhiteSpace(cleanName)) continue;

            foreach (var proc in Process.GetProcessesByName(cleanName))
            {
                try { proc.Kill(); } catch { }
            }
        }
    }

    // 5. GitHub Releases Otomatik Güncelleme Kontrolü
    public async Task CheckForUpdatesAsync(string currentVersion, string repoOwner, string repoName)
    {
        try
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("User-Agent", "ModLauncherPro-Updater");

            var url = $"https://api.github.com/repos/{repoOwner}/{repoName}/releases/latest";
            var response = await client.GetStringAsync(url);

            using var doc = JsonDocument.Parse(response);
            var latestTag = doc.RootElement.GetProperty("tag_name").GetString()?.TrimStart('v');
            var releaseUrl = doc.RootElement.GetProperty("html_url").GetString();

            if (!string.IsNullOrEmpty(latestTag) && latestTag != currentVersion)
            {
                var result = MessageBox.Show(
                    $"Yeni bir sürüm mevcut (v{latestTag})! GitHub sayfasına gidip indirmek ister misiniz?",
                    "Güncelleme Mevcut",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);

                if (result == MessageBoxResult.Yes && !string.IsNullOrEmpty(releaseUrl))
                {
                    Process.Start(new ProcessStartInfo(releaseUrl) { UseShellExecute = true });
                }
            }
        }
        catch { /* İnternet yoksa veya repo gizliyse sessizce geç */ }
    }

    // 6. Aktif Ses Çıkış Cihazlarını Listele
    public List<AudioDeviceOption> GetPlaybackDevices()
    {
        var list = new List<AudioDeviceOption> { new("", "Değiştirme (Varsayılan)") };
        try
        {
            var controller = new CoreAudioController();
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
        try
        {
            if (!Guid.TryParse(deviceId, out var guid)) return;
            var controller = new CoreAudioController();
            var device = controller.GetDevice(guid);
            device?.SetAsDefault();
        }
        catch { }
    }
}