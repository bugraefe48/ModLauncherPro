using System;
using System.ComponentModel;
using System.Linq;

namespace ModLauncherPro
{
    public class Loc : INotifyPropertyChanged
    {
        public static Loc Instance { get; } = new Loc();

        public event PropertyChangedEventHandler? PropertyChanged;

        private AppLanguage _currentLanguage = Enum.GetValues(typeof(AppLanguage))
            .Cast<AppLanguage>()
            .FirstOrDefault(l => l.ToString().StartsWith("T", StringComparison.OrdinalIgnoreCase));

        public AppLanguage CurrentLanguage
        {
            get => _currentLanguage;
            set
            {
                if (_currentLanguage.Equals(value)) return;
                _currentLanguage = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
            }
        }

        public bool IsTurkish =>
            _currentLanguage.ToString().StartsWith("T", StringComparison.OrdinalIgnoreCase);

        public string T(string tr, string en) => IsTurkish ? tr : en;

        // ---------- Ayarlar ----------
        public string SettingsHeader => T("Ayarlar", "Settings");
        public string LblLanguage => T("Dil", "Language");
        public string LblTheme => T("Tema", "Theme");
        public string ThemeSystem => T("Sistem", "System");
        public string ThemeDark => T("Koyu", "Dark");
        public string ThemeLight => T("Açık", "Light");
        public string LblDefaultBrowser => T("Varsayılan tarayıcı", "Default browser");
        public string BtnBrowse => T("Gözat", "Browse");
        public string ChkConfirmRun => T("Modu çalıştırmadan önce onay iste", "Ask for confirmation before running a mode");
        public string LblDelay => T("Uygulamalar arası gecikme: ", "Delay between apps: ");
        public string ChkTray => T("Sistem tepsisine küçült", "Minimize to system tray");
        public string ChkStartup => T("Windows ile başlat", "Start with Windows");
        public string LblBackup => T("Yedekleme", "Backup");
        public string BtnExport => T("Dışa aktar", "Export");
        public string BtnImport => T("İçe aktar", "Import");

        // ---------- Genel / Karşılama ----------
        public string BtnHowToUse => T("Nasıl Kullanılır?", "How to Use");
        public string BtnSettings => T("Ayarlar", "Settings");
        public string WelcomeSubtitle => T("Tek tuşla çalışma ve oyun ortamını başlat.", "Start your work or gaming setup with one click.");
        public string WelcomeQuickLaunch => T("Hızlı Başlat", "Quick Launch");
        public string BtnStart => T("Başla", "Start");
        public string HowToUseHeader => T("Nasıl Kullanılır?", "How to Use");
        public string BtnGotIt => T("Anladım", "Got It");
        public string SearchPlaceholder => T("Ara...", "Search...");

        // ---------- Sol menü ----------
        public string NavHome => T("Ana Menü", "Home");
        public string NavModes => T("Modlar", "Modes");
        public string NavStartup => T("Masaüstü Başlangıç", "Desktop Startup");
        public string NavFavorites => T("Favoriler", "Favorites");
        public string NavClock => T("Saat & Odak", "Clock & Focus");
        public string NavCalendar => T("Takvim & Yapılacaklar", "Calendar & To-Do");
        public string NavSystem => T("Hızlı Kontrol", "Quick Control");
        public string LblActiveMode => T("Aktif Mod", "Active Mode");
        public string BtnStopMode => T("Durdur", "Stop");

        // ---------- Modlar ----------
        public string ModesHeader => T("Modlar", "Modes");
        public string BtnNewMode => T("+ Yeni Mod", "+ New Mode");
        public string BtnDuplicateMode => T("Kopyala", "Duplicate");
        public string EmptyModeHint => T("Soldan bir mod veya eylem seç.", "Select a mode or action on the left.");
        public string LblModeName => T("Mod Adı", "Mode Name");
        public string LblColor => T("Renk", "Color");
        public string LblCustomHex => T("Özel HEX", "Custom HEX");
        public string LblHotkey => T("Kısayol Tuşu", "Hotkey");
        public string BtnClear => T("Temizle", "Clear");
        public string HotkeyHint => T("Kutuya tıkla ve bir tuş kombinasyonuna bas.", "Click the box and press a key combination.");
        public string BtnRunMode => T("Modu Çalıştır", "Run Mode");
        public string BtnAddApp => T("+ Uygulama", "+ App");
        public string BtnAddUrl => T("+ Site", "+ Site");
        public string BtnAddCloseApp => T("+ Kapatılacak Uygulama", "+ App to Close");
        public string BtnAddDelay => T("+ Bekle", "+ Delay");
        public string BtnAddScript => T("+ Script", "+ Script");
        public string BtnMoveUp => T("Yukarı", "Up");
        public string BtnMoveDown => T("Aşağı", "Down");
        public string BtnDelete => T("Sil", "Delete");
        public string LblTarget => T("Hedef (yol / adres / komut)", "Target (path / URL / script)");
        public string LblDelayMs => T("Bekleme Süresi (ms — Örn: 2000 = 2 sn)", "Wait Duration (ms — e.g. 2000 = 2s)");
        public string LblArgs => T("Argümanlar", "Arguments");
        public string LblBrowser => T("Tarayıcı yolu", "Browser path");
        public string ChkForceClose => T("Zorla kapat", "Force close");
        public string BtnTestAction => T("Test Et", "Test");

        // ---------- Mod Otomasyonu & Pomodoro ----------
        public string LblAutomationHeader => T("Odaklanma & Sistem Otomasyonu", "Focus & System Automation");
        public string ChkModePomodoro => T("Bu mod açıldığında Pomodoro sayacını başlat", "Start Pomodoro timer when this mode runs");
        public string LblWorkMinutes => T("Çalışma (dk):", "Work (min):");
        public string LblBreakMinutes => T("Mola (dk):", "Break (min):");
        public string LblPowerPlan => T("Windows Güç Planı", "Windows Power Plan");
        public string PlanDefault => T("Değiştirme (Varsayılan)", "Do not change (Default)");
        public string PlanHighPerf => T("Yüksek Performans", "High Performance");
        public string PlanBalanced => T("Dengeli", "Balanced");
        public string PlanPowerSaver => T("Güç Tasarrufu", "Power Saver");
        public string LblAudioDevice => T("Ses Çıkış Cihazı", "Audio Output Device");
        public string ChkSetVolume => T("Bu mod açıldığında ses seviyesini ayarla", "Set volume when this mode runs");
        public string LblBlockedApps => T("Engellenecek Uygulamalar (Örn: Discord, Steam)", "Blocked Apps (e.g. Discord, Steam)");
        public string LblBlockedPlaceholder => T("Uygulama adı (.exe olmadan)...", "Process name (without .exe)...");
        public string BtnAddShort => T("+ Ekle", "+ Add");

        // ---------- Masaüstü başlangıç ----------
        public string StartupTitle => T("Masaüstü Başlangıç", "Desktop Startup");
        public string StartupDesc => T("Bilgisayar açıldığında otomatik başlayacak uygulama ve siteler.", "Apps and sites that start automatically when your PC boots.");
        public string BtnRunAllStartup => T("Hepsini Çalıştır", "Run All");

        // ---------- Favoriler ----------
        public string FavoritesTitle => T("Favoriler", "Favorites");
        public string FavoritesDesc => T("Sık kullandığın uygulama ve siteler.", "Your frequently used apps and sites.");
        public string BtnOpen => T("Aç", "Open");

        // ---------- Saat & Odaklanma ----------
        public string TimerTitle => T("Zamanlayıcı", "Timer");
        public string LblHours => T("Saat", "Hours");
        public string LblMinutes => T("Dakika", "Minutes");
        public string LblSeconds => T("Saniye", "Seconds");
        public string LblAlertBefore => T("Bitmeden önce uyar", "Alert before end");
        public string BtnStartTimer => T("Başlat", "Start");
        public string BtnPause => T("Duraklat", "Pause");
        public string BtnResume => T("Devam Et", "Resume");
        public string BtnReset => T("Sıfırla", "Reset");
        public string StopwatchTitle => T("Kronometre", "Stopwatch");
        public string BtnLap => T("Tur", "Lap");
        public string PomodoroTitle => T("Pomodoro & Odak Geçmişi", "Pomodoro & Focus History");
        public string LblTodayFocus => T("Bugün Odak", "Today Focus");
        public string LblTotalFocus => T("Toplam Odak", "Total Focus");
        public string LblNoActivePomodoro => T("Aktif Pomodoro oturumu yok", "No active Pomodoro session");

        // ---------- Takvim & Yapılacaklar ----------
        public string CalendarTitle => T("Sınav & Etkinlik Takvimi", "Exam & Event Calendar");
        public string LblEventTitle => T("Etkinlik / Sınav adı...", "Event / Exam title...");
        public string BtnAddEvent => T("+ Ekle", "+ Add");
        public string TodoTitle => T("Yapılacaklar", "To-Do List");
        public string LblNewTodo => T("Yeni görev...", "New task...");
        public string BtnAddTodo => T("+ Ekle", "+ Add");
        public string BtnClearCompleted => T("Tamamlananları Temizle", "Clear Completed");

        // ---------- Hızlı kontrol ----------
        public string SysControlTitle => T("Hızlı Sistem Kontrolü", "Quick System Control");
        public string SysVolume => T("Ses Seviyesi", "Master Volume");
        public string BtnMute => T("Sessize Al / Aç", "Mute / Unmute");
        public string SysPowerPlan => T("Güç Planı (Tek Tık)", "Power Plan (One-Click)");
        public string SysWifi => T("Wi-Fi", "Wi-Fi");
        public string SysBluetooth => T("Bluetooth", "Bluetooth");
        public string BtnEnable => T("Aç", "Enable");
        public string BtnDisable => T("Kapat", "Disable");
        public string BtnOpenWinSettings => T("Windows Ayarları", "Windows Settings");
        public string SysNightLight => T("Gece Işığı & Göz Koruma", "Night Light & Eye Care");
        public string ChkScreenDimmer => T("Sıcak ekran filtresini aç", "Enable warm screen filter");
        public string BtnNightSettings => T("Windows Gece Işığı Ayarları", "Windows Night Light Settings");

        // ---------- Komut Paleti & Rehber ----------
        public string PaletteHint => T("Hızlı Mod & Favori Ara (Çıkmak için ESC)", "Quick Search Modes & Favorites (ESC to close)");
        public string HelpModesTitle => T("1. Modlar (Modes)", "1. Modes");
        public string HelpModesBody => T("Ders veya Oyun gibi modlar oluşturup içine uygulama, web sitesi, bekleme veya script ekleyebilirsin. Kısayol tuşu atayarak tek tuşla tüm ortamı başlatabilirsin.", "Create Work or Gaming modes with apps, URLs, delays, or scripts, and launch everything with one shortcut.");
        public string HelpStartupTitle => T("2. Masaüstü Başlangıç (Desktop Startup)", "2. Desktop Startup");
        public string HelpStartupBody => T("Bilgisayar açıldığında otomatik başlamasını istediğin uygulama ve siteleri buraya ekle. Ayarlardan 'Windows ile başlat'ı açman yeterlidir.", "Add apps and sites to launch automatically at Windows login. Enable 'Start with Windows' in Settings.");
        public string HelpFavTitle => T("3. Favoriler (Favorites)", "3. Favorites");
        public string HelpFavBody => T("Sık kullandığın uygulama ve siteleri kartlar halinde elinin altında tutar, tek tıkla açar.", "Keep your favorite apps and sites as cards for one-click launching.");
        public string HelpClockTitle => T("4. Saat & Odak (Clock & Focus)", "4. Clock & Focus");
        public string HelpClockBody => T("Geri sayım sayacı, kronometre ve aktif Pomodoro oturumlarını buradan yönetip günlük odak süreni takip edebilirsin.", "Manage countdown timers, stopwatches, and live Pomodoro focus history.");
        public string HelpCalendarTitle => T("5. Takvim & Yapılacaklar", "5. Calendar & To-Do");
        public string HelpCalendarBody => T("Sınav ve etkinlik tarihlerini takip edip günlük görevlerini işaretleyebilirsin.", "Track exam/event countdowns and manage daily tasks.");
        public string HelpSysTitle => T("6. Hızlı Kontrol & Ctrl+K", "6. Quick Control & Ctrl+K");
        public string HelpSysBody => T("Ses, güç planı, Wi-Fi, Bluetooth ve sıcak ekran filtresini hızlıca kontrol et; her yerden Ctrl+K ile komut paletini aç.", "Control volume, power plan, Wi-Fi, Bluetooth, and screen filter; press Ctrl+K anywhere for quick search.");
    }
}
