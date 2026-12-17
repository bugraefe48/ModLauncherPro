using System.Diagnostics;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ModLauncherPro.Views;

public partial class ClockFocusView : UserControl
{
    AppData? data;
    FocusAndProfileService? focus;
    Action? saveData;
    Action<string, string>? notifyTray;

    readonly DispatcherTimer countdownTimer;
    TimeSpan remainingTime = TimeSpan.FromHours(1);
    bool preAlertShown;

    readonly Stopwatch stopwatch = new();
    readonly DispatcherTimer stopwatchUiTimer;
    int lapCounter = 1;
    bool initializing;

    public ClockFocusView()
    {
        InitializeComponent();

        countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        countdownTimer.Tick += CountdownTimer_Tick;

        stopwatchUiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        stopwatchUiTimer.Tick += (_, _) =>
        {
            StopwatchDisplay.Text = stopwatch.Elapsed.ToString(@"hh\:mm\:ss\.f");
        };
    }

    public void Initialize(
        AppData data,
        FocusAndProfileService focus,
        Action saveData,
        Action<string, string> notifyTray)
    {
        initializing = true;
        this.data = data;
        this.focus = focus;
        this.saveData = saveData;
        this.notifyTray = notifyTray;

        int savedAlert = data.Settings.TimerAlertMinutes;
        foreach (ComboBoxItem item in AlertMinutesBox.Items)
        {
            if (item.Tag is string tag && int.TryParse(tag, out int mins) && mins == savedAlert)
            {
                AlertMinutesBox.SelectedItem = item;
                break;
            }
        }
        if (AlertMinutesBox.SelectedIndex < 0)
            AlertMinutesBox.SelectedIndex = 1;

        focus.OnTimerTick += (rem, isBreak) => RefreshPomodoroDisplay(rem, isBreak);
        focus.OnStateChanged += RefreshFocusStats;

        RefreshFocusStats();
        initializing = false;
    }

    public void StopUiTimers()
    {
        countdownTimer.Stop();
        stopwatchUiTimer.Stop();
    }

    public void RefreshFocusStats()
    {
        if (focus == null) return;

        double todayMins = focus.GetTodayFocusMinutes();
        double totalMins = focus.GetTotalFocusMinutes();
        TodayFocusText.Text = $"{todayMins:0} dk";
        TotalFocusText.Text = $"{totalMins:0} dk";

        FocusHistoryList.ItemsSource = focus.LoadLogs()
            .OrderByDescending(l => l.StartTime)
            .Take(15)
            .ToList();

        if (focus.ActiveMode == null)
        {
            PomodoroStateText.Text = Loc.Instance.LblNoActivePomodoro;
            BtnPomodoroPauseResume.Visibility = Visibility.Collapsed;
            BtnPomodoroStop.Visibility = Visibility.Collapsed;
        }
        else if (focus.ActiveMode.EnablePomodoro)
        {
            RefreshPomodoroDisplay(focus.RemainingTime, focus.IsBreakTime);
            BtnPomodoroPauseResume.Visibility = Visibility.Visible;
            BtnPomodoroPauseResume.Content = focus.IsPomodoroPaused ? Loc.Instance.BtnResume : Loc.Instance.BtnPause;
            BtnPomodoroStop.Visibility = Visibility.Visible;
        }
        else
        {
            PomodoroStateText.Text = $"{Loc.Instance.LblActiveMode}: {focus.ActiveMode.Name}";
            BtnPomodoroPauseResume.Visibility = Visibility.Collapsed;
            BtnPomodoroStop.Visibility = Visibility.Visible;
        }
    }

    void RefreshPomodoroDisplay(TimeSpan rem, bool isBreak)
    {
        if (focus?.ActiveMode is not { EnablePomodoro: true } mode) return;
        string phase = isBreak ? Loc.Instance.T("Mola", "Break") : Loc.Instance.T("Odak", "Focus");
        string paused = focus.IsPomodoroPaused ? Loc.Instance.T(" (Duraklatıldı)", " (Paused)") : "";
        PomodoroStateText.Text = $"{mode.Name} — {phase}: {rem:mm\\:ss}{paused}";
    }

    void PomodoroPauseResume_Click(object sender, RoutedEventArgs e)
    {
        if (focus == null) return;
        if (focus.IsPomodoroPaused)
            focus.ResumePomodoro();
        else
            focus.PausePomodoro();
    }

    void PomodoroStop_Click(object sender, RoutedEventArgs e) => focus?.StopSession();

    void QuickTimer_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is string tag && int.TryParse(tag, out int totalMinutes))
        {
            TimerHoursBox.Text = (totalMinutes / 60).ToString();
            TimerMinutesBox.Text = (totalMinutes % 60).ToString();
            TimerSecondsBox.Text = "0";
            ResetTimer_Click(sender, e);
        }
    }

    void AlertMinutesBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || data == null) return;
        if (AlertMinutesBox.SelectedItem is ComboBoxItem item &&
            item.Tag is string tag && int.TryParse(tag, out int mins))
        {
            data.Settings.TimerAlertMinutes = mins;
            saveData?.Invoke();
        }
    }

    void StartTimer_Click(object sender, RoutedEventArgs e)
    {
        if (!countdownTimer.IsEnabled)
        {
            if (remainingTime.TotalSeconds <= 0)
                ReadTimerInputs();
            countdownTimer.Start();
        }
    }

    void PauseTimer_Click(object sender, RoutedEventArgs e) => countdownTimer.Stop();

    void ResetTimer_Click(object sender, RoutedEventArgs e)
    {
        countdownTimer.Stop();
        ReadTimerInputs();
        preAlertShown = false;
    }

    void ReadTimerInputs()
    {
        int.TryParse(TimerHoursBox.Text, out int h);
        int.TryParse(TimerMinutesBox.Text, out int m);
        int.TryParse(TimerSecondsBox.Text, out int s);
        remainingTime = new TimeSpan(Math.Max(0, h), Math.Max(0, m), Math.Max(0, s));
        TimerDisplay.Text = remainingTime.ToString(@"hh\:mm\:ss");
    }

    void CountdownTimer_Tick(object? sender, EventArgs e)
    {
        if (remainingTime.TotalSeconds <= 0)
        {
            countdownTimer.Stop();
            SystemSounds.Exclamation.Play();
            bool en = !Loc.Instance.IsTurkish;
            notifyTray?.Invoke(
                en ? "Time is Up!" : "Süre Doldu!",
                en ? "Your countdown timer has finished." : "Belirlediğin zamanlayıcı süresi tamamlandı.");
            return;
        }

        remainingTime = remainingTime.Subtract(TimeSpan.FromSeconds(1));
        TimerDisplay.Text = remainingTime.ToString(@"hh\:mm\:ss");

        if (data == null) return;
        int alertMins = data.Settings.TimerAlertMinutes;
        if (!preAlertShown && alertMins > 0 && remainingTime.TotalSeconds == alertMins * 60)
        {
            preAlertShown = true;
            SystemSounds.Asterisk.Play();
            bool en = !Loc.Instance.IsTurkish;
            notifyTray?.Invoke(
                en ? $"{alertMins} Minutes Left!" : $"Bitmesine {alertMins} Dakika Kaldı!",
                en ? $"Only {alertMins} minutes remaining on your timer." : $"Zamanlayıcının bitmesine {alertMins} dakika kaldı.");
        }
    }

    void StartStopwatch_Click(object sender, RoutedEventArgs e)
    {
        stopwatch.Start();
        stopwatchUiTimer.Start();
    }

    void PauseStopwatch_Click(object sender, RoutedEventArgs e)
    {
        stopwatch.Stop();
        stopwatchUiTimer.Stop();
    }

    void LapStopwatch_Click(object sender, RoutedEventArgs e)
    {
        if (!stopwatch.IsRunning) return;
        LapList.Items.Insert(0, $"#{lapCounter++}   —   {stopwatch.Elapsed:hh\\:mm\\:ss\\.ff}");
    }

    void ResetStopwatch_Click(object sender, RoutedEventArgs e)
    {
        stopwatch.Reset();
        stopwatchUiTimer.Stop();
        StopwatchDisplay.Text = "00:00:00.0";
        LapList.Items.Clear();
        lapCounter = 1;
    }
}
