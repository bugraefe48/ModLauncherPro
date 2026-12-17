using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Threading;

namespace ModLauncherPro;

public class FocusAndProfileService
{
    private readonly DispatcherTimer _pomodoroTimer;
    private TimeSpan _remainingTime;
    private bool _isBreakTime;
    private Mode? _activeMode;
    private DateTime _sessionStartTime;

    public event Action<TimeSpan, bool>? OnTimerTick;
    public event Action<string>? OnPhaseCompleted;

    public FocusAndProfileService()
    {
        _pomodoroTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _pomodoroTimer.Tick += PomodoroTimer_Tick;
    }

    // Pomodoro ve Oturum Kaydını Başlat
    public void StartSession(Mode mode)
    {
        EndCurrentSession();

        _activeMode = mode;
        _sessionStartTime = DateTime.Now;

        if (mode.EnablePomodoro)
        {
            _isBreakTime = false;
            _remainingTime = TimeSpan.FromMinutes(mode.WorkMinutes > 0 ? mode.WorkMinutes : 25);
            _pomodoroTimer.Start();
        }
    }

    private void PomodoroTimer_Tick(object? sender, EventArgs e)
    {
        _remainingTime = _remainingTime.Subtract(TimeSpan.FromSeconds(1));
        OnTimerTick?.Invoke(_remainingTime, _isBreakTime);

        if (_remainingTime <= TimeSpan.Zero && _activeMode != null)
        {
            _isBreakTime = !_isBreakTime;
            int nextMinutes = _isBreakTime ? _activeMode.BreakMinutes : _activeMode.WorkMinutes;
            _remainingTime = TimeSpan.FromMinutes(nextMinutes > 0 ? nextMinutes : 5);

            System.Media.SystemSounds.Exclamation.Play();
            OnPhaseCompleted?.Invoke(_isBreakTime ? "Çalışma bitti! Mola zamanı." : "Mola bitti! Odaklanma zamanı.");
        }
    }

    // Oturumu Bitir ve Log Dosyasına Yaz
    public void EndCurrentSession()
    {
        _pomodoroTimer.Stop();
        if (_activeMode == null) return;

        var log = new FocusSessionLog
        {
            ModeName = _activeMode.Name,
            StartTime = _sessionStartTime,
            EndTime = DateTime.Now
        };

        if (log.DurationMinutes >= 1)
        {
            var logs = LoadLogs();
            logs.Add(log);
            File.WriteAllText("focus_logs.json", JsonSerializer.Serialize(logs, new JsonSerializerOptions { WriteIndented = true }));
        }

        _activeMode = null;
    }

    public List<FocusSessionLog> LoadLogs()
    {
        if (!File.Exists("focus_logs.json")) return new List<FocusSessionLog>();
        return JsonSerializer.Deserialize<List<FocusSessionLog>>(File.ReadAllText("focus_logs.json")) ?? new();
    }

    // JSON Profil Dışa Aktarma
    public void ExportProfiles(string filePath, IEnumerable<Mode> modes)
    {
        var json = JsonSerializer.Serialize(modes, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(filePath, json);
    }

    // JSON Profil İçeri Aktarma
    public List<Mode> ImportProfiles(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<List<Mode>>(json) ?? new List<Mode>();
    }

    // Kısayol Çakışma Kontrolü
    public bool IsHotkeyConflicting(string newHotkey, IEnumerable<Mode> existingModes, Mode currentMode)
    {
        if (string.IsNullOrWhiteSpace(newHotkey)) return false;
        return existingModes.Any(m => m.Id != currentMode.Id &&
                                      m.Hotkey.Equals(newHotkey, StringComparison.OrdinalIgnoreCase));
    }
}