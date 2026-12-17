# ModLauncherPro — Claude Code Proje Rehberi

Windows 11 için geliştirilmiş, tek örnekli (single-instance) çalışma/oyun profili başlatıcısı ve sistem otomasyon uygulaması.

## Teknoloji Yığını ve Derleme (Tech Stack & Build)
- **Hedef Framework:** `.NET 11.0-windows` (C# / WPF + WinForms Tray)
- **Proje Dosyası:** `ModLauncherPro/ModLauncherPro.csproj` (Çözüm: `ModLauncherPro.slnx`, `RootNamespace`: `ModLauncherPro`)
- **NuGet Paketleri:** `WPF-UI 4.3.0`, `AudioSwitcher.AudioApi.CoreAudio 3.0.3`
- **Veri Kaydı:** `%APPDATA%\ModLauncherPro\data.json` ve `focus_logs.json` (`Storage.cs` & `FocusAndProfileService.cs`)
- **Tek Örnek & Başlangıç:** `App.xaml.cs` üzerinde `Mutex` (`ModLauncherPro_SingleInstance`) + `EventWaitHandle` (`ModLauncherPro_ShowEvent`); Windows başlangıcı için `--tray` argümanı.

### Derleme ve Doğrulama Komutu
Her kod değişikliğinden sonra mutlaka çalıştır:
```powershell
dotnet build ModLauncherPro/ModLauncherPro.csproj --no-restore -v minimal
```

## Proje Yapısı (Architecture Map)
```text
ModLauncherPro/
├── App.xaml / App.xaml.cs             # Paylaşılan tema stilleri, tek-örnek kilidi, --tray başlangıcı
├── MainWindow.xaml / .xaml.cs         # İnce kabuk (Sidebar, aktif mod kartı, InfoBar, Ctrl+K, Help)
├── SettingsWindow.xaml / .xaml.cs     # Tema-uyumlu Fluent ayarlar penceresi
├── Views/
│   ├── ModesView.xaml / .cs           # Mod arama, TreeView, mod/eylem editörü, Kopyala, Export/Import
│   ├── StartupView.xaml / .cs         # Masaüstü başlangıç aksiyonları
│   ├── FavoritesView.xaml / .cs       # Arama destekli favori uygulama/site kartları
│   ├── ClockFocusView.xaml / .cs      # Zamanlayıcı, kronometre, aktif Pomodoro & odak geçmişi
│   ├── CalendarTodoView.xaml / .cs    # Sıralı sınav/etkinlik takvimi & ilerleme çubuklu To-Do
│   └── SystemControlView.xaml / .cs   # Ses, tek tık Güç Planı, Wi-Fi, Bluetooth, Gece Işığı filtresi
├── Models/
│   ├── AppData.cs                     # AppSettings, TodoItem, CalendarEvent, AppData
│   ├── Mode.cs                        # Mod tanımı, Pomodoro, engelli işlemler, ses/güç ayarları
│   ├── ModeAction.cs                  # ActionType (App, Url, CloseApp, WaitDelay, RunScript)
│   ├── FocusSessionLog.cs             # Odaklanma oturumu log modeli
│   └── NotifyBase.cs                  # INotifyPropertyChanged taban sınıfı
└── Services/
    ├── ModeRunner.cs                  # Tüm 5 ActionType için birleşik güvenli çalıştırıcı
    ├── SystemAutomationService.cs     # Mod otomasyonu (aksiyonlar + güç + ses cihazı + seviye)
    ├── SystemControlService.cs        # COM temizlemeli ses, ağ ve ekran gece filtresi
    ├── FocusAndProfileService.cs      # Pomodoro kontrolü, %APPDATA% focus logları ve istatistikler
    ├── HotkeyService.cs               # Global klavye kısayolları
    ├── TrayService.cs                 # Tam otomasyon zincirli System Tray ikonu ve menüsü
    ├── Storage.cs                     # Atomic JSON kaydetme/yükleme ve tek şemalı export/import
    ├── Loc.cs                         # Tam kapsamlı TR/EN yerelleştirme
    ├── ThemeHelper.cs                 # Sistem/Koyu/Açık tema geçiş yardımcısı
    ├── StartupHelper.cs               # Windows başlangıç kaydı yardımcısı
    └── BrowserFinder.cs               # Yüklü tarayıcıları bulma
```

## Tamamlanan Fazlar
- **Faz 1 — Hata Avı & Birleştirme:** `focus_logs.json` `%APPDATA%` taşıması, `ModeRunner` + `SystemAutomationService` birleşimi, `Process`/COM/`CoreAudioController`/`Mutex` kaynak temizliği, tek şemalı Export/Import ve `TrayService` tam pipeline entegrasyonu tamamlandı.
- **Faz 2 — Modülerleştirme:** Monolitik `MainWindow` 6 bağımsız `Views/*.xaml(.cs)` bileşenine ayrıldı.
- **Faz 3 — Fluent UI/UX Yenileme:** `WPF-UI 4.3.0` dinamik tema fırçaları (`ui:Card`, `ui:InfoBar`, `ui:Button`, `SymbolIcon`), aktif sekme vurgusu, canlı Pomodoro yan kartı, Welcome hızlı başlatma, mod/favori aramalı `Ctrl+K` paleti ve tam TR/EN yerelleştirme uygulandı.
- **Faz 4 — Yeni Özellikler (Sonraki Geliştirmeler):** Kullanıcı isteğine göre yeni otomasyon/odak özellikleri eklenebilir.

## Çalışma ve İletişim Kuralları
- **Dil:** Türkçe mantık anlatımı, İngilizce teknik terimler parantez içi korunur; doğrudan ve net iletişim.
- **Disiplin:** Değişiklik öncesi plan çıkar, sadece ilgili dosyalara cerrahi dokunuşlar yap, gereksiz karmaşıklık üretme.
- **Doğrulama:** Her görev bitiminde `dotnet build ModLauncherPro/ModLauncherPro.csproj --no-restore -v minimal` ile `0 Error` doğrula.
