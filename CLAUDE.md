# ModLauncherPro — Claude Code Proje Rehberi

Windows 11 için geliştirilmiş, tek örnekli (single-instance) çalışma/oyun profili başlatıcısı ve sistem otomasyon uygulaması.

## Teknoloji Yığını ve Derleme (Tech Stack & Build)
- **Hedef Framework:** `.NET 11.0-windows` (C# / WPF + WinForms Tray)
- **Proje Dosyası:** `ModLauncherPro/ModLauncherPro.csproj` (Çözüm: `ModLauncherPro.slnx`)
- **NuGet Paketleri:** `WPF-UI 4.3.0`, `AudioSwitcher.AudioApi.CoreAudio 3.0.3`
- **Veri Kaydı:** `%APPDATA%\ModLauncherPro\data.json` (`Storage.cs`)
- **Tek Örnek & Başlangıç:** `App.xaml.cs` üzerinde `Mutex` (`ModLauncherPro_SingleInstance`) + `EventWaitHandle` (`ModLauncherPro_ShowEvent`); Windows başlangıcı için `--tray` argümanı.

### Derleme ve Doğrulama Komutu
Her kod değişikliğinden sonra mutlaka çalıştır:
```powershell
dotnet build ModLauncherPro/ModLauncherPro.csproj --no-restore -v minimal
```

## Proje Yapısı (Architecture Map)
```text
ModLauncherPro/
├── App.xaml / App.xaml.cs          # Tek-örnek kilidi, --tray başlangıcı, global exception handler
├── MainWindow.xaml / .xaml.cs      # Ana pencere (58.7 KB XAML / 34.9 KB C# — modülerleştirilecek)
├── SettingsWindow.xaml / .xaml.cs  # Uygulama ayarları penceresi
├── Models/
│   ├── AppData.cs                  # AppSettings, TodoItem, CalendarEvent, AppData kök modeli
│   ├── Mode.cs                     # Mod tanımı, Pomodoro, engelli işlemler, ses/güç ayarları
│   ├── ModeAction.cs               # ActionType (App, Url, CloseApp, WaitDelay, RunScript)
│   ├── FocusSessionLog.cs          # Odaklanma oturumu log modeli
│   └── NotifyBase.cs               # INotifyPropertyChanged taban sınıfı
└── Services/
    ├── ModeRunner.cs               # Aksiyon çalıştırıcı (App, Url, CloseApp)
    ├── SystemAutomationService.cs  # Aksiyon + güç planı + ses cihazı + PowerShell çalıştırıcı
    ├── SystemControlService.cs     # Sistem seviyesi ses/kontrol yardımcıları
    ├── FocusAndProfileService.cs   # Pomodoro sayacı, focus logları, profil export/import, hotkey çakışma kontrolü
    ├── HotkeyService.cs            # Global klavye kısayolları
    ├── TrayService.cs              # System Tray ikonu ve menüsü
    ├── Storage.cs                  # Atomic JSON kaydetme/yükleme ve export/import
    ├── Loc.cs                      # Türkçe / İngilizce yerelleştirme (TR/EN)
    ├── ThemeHelper.cs              # Tema geçiş yardımcısı
    ├── StartupHelper.cs            # Windows başlangıç kaydı yardımcısı
    └── BrowserFinder.cs            # Yüklü tarayıcıları bulma
```

## Öncelikli Tespit Edilen Hatalar ve Teknik Borç (Known Issues)
1. **Göreli Dosya Yolu Hatası (`Services/FocusAndProfileService.cs`):**
   - `focus_logs.json` göreli yoldan okunup yazılıyor. Uygulama Windows başlangıcında `--tray` ile açıldığında çalışma dizini `System32` olabileceği için loglama başarısız olur/yanlış yere yazar. `Storage` gibi `%APPDATA%\ModLauncherPro\focus_logs.json` kullanmalı.
2. **Bölünmüş Aksiyon Çalıştırıcılar (`ModeRunner` vs `SystemAutomationService`):**
   - `ModeRunner` yalnızca `App`, `Url`, `CloseApp` aksiyonlarını destekliyor (`WaitDelay` ve `RunScript` eksik).
   - `SystemAutomationService.ExecuteModeActionsAsync` tüm 5 aksiyonu + güç/ses cihazı/ses düzeyi ayarlarını çalıştırıyor ama tüm hataları sessizce (`catch { }`) yutuyor, `Url` doğrulaması/otomatik `https://` eklemesi yapmıyor ve `Process` nesnelerini dispose etmiyor.
   - İkisi temiz, güvenli tek bir çalıştırıcı mimarisinde birleştirilmeli.
3. **Uyumsuz Çift Export/Import Formatı:**
   - `Storage.Export/Import` `AppData` zarfı kullanırken `FocusAndProfileService.ExportProfiles/ImportProfiles` ham `List<Mode>` serileştiriyor. Tek bir tutarlı şema kullanılmalı.
4. **Küçük Temizlikler:**
   - `ModLauncherPro.csproj` içinde `<RootNamespace>ModLauncher</RootNamespace>` tanımlıyken tüm sınıflar `namespace ModLauncherPro;` kullanıyor.
   - `Models/AppData.cs` içinde kullanılmayan `using Microsoft.VisualBasic.Logging;` mevcut.
5. **Monolitik Ana Pencere:**
   - `MainWindow.xaml` (58.7 KB) ve `MainWindow.xaml.cs` (34.9 KB) sorumluluklarına göre (`Modes`, `Focus/Pomodoro`, `Todo & Calendar`, `Startup/Favorites` vb.) ayrı `UserControl`/ViewModel parçalarına bölünmeli.

## Geliştirme Yol Haritası (4 Faz)
- **Faz 1 — Hata Avı ve Kararlılık:** Yukarıdaki 1–4 numaralı bilinen hataları çöz, hata raporlamayı ve kaynak yönetimini (`IDisposable`) düzelt.
- **Faz 2 — Sadeleştirme ve Modülerleştirme:** `MainWindow` kodunu ve XAML'i temiz `UserControl` bileşenlerine ayır; iş mantığını servislere/ViewModel'lere taşı.
- **Faz 3 — UI/UX Yenileme (`WPF-UI 4.3.0`):** `context7` ile güncel WPF-UI 4.3.0 bileşenlerini kontrol ederek modern Fluent/Mica görünümü, tutarlı tipografi, boşluk (spacing) ve mikro etkileşimlerle arayüzü yenile (TR/EN desteğini koruyarak).
- **Faz 4 — Yeni Özellikler ve Bakım:** Kullanıcının seçeceği yeni otomasyon/odaklanma özelliklerini ekle.

## Çalışma ve İletişim Kuralları
- **Dil:** Açıklamaları Türkçe mantığıyla, teknik terimleri İngilizce karşılıklarıyla (ör. *bağımlılık (dependency)*, *olay işleyici (event handler)*) net ve doğrudan yap; gereksiz uzatma yapma.
- **Disiplin:** Değişiklik öncesi plan çıkar (`superpowers`), sadece ilgili dosyalara cerrahi dokunuşlar yap (`andrej-karpathy-skills`), yeni özelliklerde gereksiz karmaşıklık üretme.
- **Kütüphane Doğrulaması:** `WPF-UI 4.3.0` veya `.NET 11` API'lerinde tahmine dayanma; gerekiyorsa `context7` üzerinden doğrula.
- **Doğrulama:** Her faz/görev bitiminde `dotnet build ModLauncherPro/ModLauncherPro.csproj --no-restore -v minimal` çalıştırarak `0 Error` ile teslim et; ardından `/commit` ve `/revise-claude-md` ile kaydet.
