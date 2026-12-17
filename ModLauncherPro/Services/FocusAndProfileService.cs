using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Threading;

namespace ModLauncherPro;

public class FocusAndProfileService
{
    private static readonly string LegacyLogPath = "focus_logs.json";
    private static readonly string LogFilePath = Path.Combine(Storage.Folder, "focus_logs.json");

    private readonly DispatcherTimer _pomodoroTimer;
    private TimeSpan _remainingTime;
    private bool _isBreakTime;
    private bool _isPomodoroPaused;
    private Mode? _activeMode;
    private DateTime _sessionStartTime;

    public event Action<TimeSpan, bool>? OnTimerTick;
    public event Action<string>? OnPhaseCompleted;
    public event Action? OnStateChanged;

    public Mode? ActiveMode => _activeMode;
    public bool IsPomodoroRunning => _activeMode is { EnablePomodoro: true } && _pomodoroTimer.IsEnabled;
    public bool IsPomodoroPaused => _activeMode is { EnablePomodoro: true } && _isPomodoroPaused;
    public bool IsBreakTime => _isBreakTime;
    public TimeSpan RemainingTime => _remainingTime;

    public FocusAndProfileService()
    {
        _pomodoroTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _pomodoroTimer.Tick += PomodoroTimer_Tick;
        MigrateLegacyLogsIfNeeded();
    }

    static void MigrateLegacyLogsIfNeeded()
    {
        try
        {
            if (File.Exists(LegacyLogPath) && !File.Exists(LogFilePath))
            {
                Directory.CreateDirectory(Storage.Folder);
                File.Move(LegacyLogPath, LogFilePath);
            }
        }
        catch { }
    }

    // Pomodoro ve Oturum Kaydını Başlat
    public void StartSession(Mode mode)
    {
        EndCurrentSession(notify: false);

        _activeMode = mode;
        _sessionStartTime = DateTime.Now;
        _isPomodoroPaused = false;
        _isBreakTime = false;

        if (mode.EnablePomodoro)
        {
            _remainingTime = TimeSpan.FromMinutes(mode.WorkMinutes > 0 ? mode.WorkMinutes : 25);
            _pomodoroTimer.Start();
            OnTimerTick?.Invoke(_remainingTime, _isBreakTime);
        }
        else
        {
            _remainingTime = TimeSpan.Zero;
        }

        OnStateChanged?.Invoke();
    }

    public void PausePomodoro()
    {
        if (_activeMode is not { EnablePomodoro: true } || _isPomodoroPaused) return;
        _pomodoroTimer.Stop();
        _isPomodoroPaused = true;
        OnStateChanged?.Invoke();
    }

    public void ResumePomodoro()
    {
        if (_activeMode is not { EnablePomodoro: true } || !_isPomodoroPaused) return;
        _isPomodoroPaused = false;
        _pomodoroTimer.Start();
        OnStateChanged?.Invoke();
    }

    public void StopSession() => EndCurrentSession(notify: true);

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
            bool en = Loc.Instance.IsTurkish == false;
            string msg = _isBreakTime
                ? (en ? "Work finished! Break time." : "Çalışma bitti! Mola zamanı.")
                : (en ? "Break finished! Focus time." : "Mola bitti! Odaklanma zamanı.");
            OnPhaseCompleted?.Invoke(msg);
            OnStateChanged?.Invoke();
        }
    }

    // Oturumu Bitir ve Log Dosyasına Yaz
    public void EndCurrentSession() => EndCurrentSession(notify: true);

    private void EndCurrentSession(bool notify)
    {
        _pomodoroTimer.Stop();
        _isPomodoroPaused = false;
        if (_activeMode == null) return;

        var log = new FocusSessionLog
        {
            ModeName = _activeMode.Name,
            StartTime = _sessionStartTime,
            EndTime = DateTime.Now
        };

        if (log.DurationMinutes >= 1)
        {
            try
            {
                var logs = LoadLogs();
                logs.Add(log);
                Directory.CreateDirectory(Storage.Folder);
                var temp = LogFilePath + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(logs, Storage.Options));
                File.Move(temp, LogFilePath, overwrite: true);
            }
            catch { }
        }

        _activeMode = null;
        _remainingTime = TimeSpan.Zero;
        if (notify)
            OnStateChanged?.Invoke();
    }

    public List<FocusSessionLog> LoadLogs()
    {
        try
        {
            if (!File.Exists(LogFilePath)) return new List<FocusSessionLog>();
            return JsonSerializer.Deserialize<List<FocusSessionLog>>(File.ReadAllText(LogFilePath), Storage.Options)
                   ?? new List<FocusSessionLog>();
        }
        catch
        {
            return new List<FocusSessionLog>();
        }
    }

    public double GetTodayFocusMinutes() =>
        LoadLogs()
            .Where(l => l.StartTime.Date == DateTime.Today)
            .Sum(l => Math.Max(0, l.DurationMinutes));

    public double GetTotalFocusMinutes() =>
        LoadLogs().Sum(l => Math.Max(0, l.DurationMinutes));

    // Tekil şema ile JSON Profil Dışa / İçe Aktarma
    public void ExportProfiles(string filePath, IEnumerable<Mode> modes) => Storage.Export(filePath, modes);

    public List<Mode> ImportProfiles(string filePath) => Storage.Import(filePath);

    // Kısayol Çakışma Kontrolü
    public bool IsHotkeyConflicting(string newHotkey, IEnumerable<Mode> existingModes, Mode currentMode)
    {
        if (string.IsNullOrWhiteSpace(newHotkey)) return false;
        return existingModes.Any(m => m.Id != currentMode.Id &&
                                      m.Hotkey.Equals(newHotkey, StringComparison.OrdinalIgnoreCase));
    }
}
