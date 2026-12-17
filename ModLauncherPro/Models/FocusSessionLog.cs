using System;

namespace ModLauncherPro;

public class FocusSessionLog
{
    public string ModeName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public double DurationMinutes => (EndTime - StartTime).TotalMinutes;
}