using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using WingetUpdater.Models;
using WingetUpdater.Services;

namespace WingetUpdater;

public partial class MainWindow : Window
{
    private readonly WingetService _winget = new();
    private IReadOnlyList<UpdateItem> _cachedUpdates = Array.Empty<UpdateItem>();
    private bool _busy;
    private string _language = "en";
    private bool _darkTheme;

    public MainWindow()
    {
        InitializeComponent();
        ApplyLanguage();
        ApplyTheme();
        AppendLog(_language == "tr"
            ? "Hazır. Güncellemeleri kontrol etmek ve yüklemek için ilk butona tıklayın."
            : "Ready. Select the first button to check for and install updates.");
    }

    private async void CheckAndInstallButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;

        SetBusy(true);
        _cachedUpdates = Array.Empty<UpdateItem>();
        LogBox.Clear();

        bool tr = _language == "tr";
        AppendLog(tr ? "Güncellemeler kontrol ediliyor..." : "Checking for updates...");

        var progress = new Progress<string>(AppendLog);
        try
        {
            // Keep the scan output and parsed package list in memory for this app session.
            var checkResult = await _winget.CheckUpdatesAsync(progress, CancellationToken.None, _language);
            _cachedUpdates = checkResult.Updates;

            AppendLog(tr
                ? $"Kontrol tamamlandı. Bulunan güncelleme: {_cachedUpdates.Count}"
                : $"Check completed. Updates detected: {_cachedUpdates.Count}");

            // Let WinGet perform its own final applicability check and upgrade all available packages.
            // This avoids relying on a fragile parsed table to determine which packages WinGet can upgrade.
            AppendLog(tr ? "\nGüncellemeler yükleniyor..." : "\nInstalling updates...");
            var installResult = await _winget.UpgradeAllAsync(progress, CancellationToken.None, _language);

            AppendLog(tr
                ? $"\nYükleme komutu tamamlandı. Çıkış kodu: {installResult.ExitCode}"
                : $"\nUpgrade command finished. Exit code: {installResult.ExitCode}");

            if (installResult.ExitCode == 0)
            {
                AppendLog(tr
                    ? "İşlem tamamlandı. Sonuçları temizlemek için ortadaki butonu kullanabilirsiniz."
                    : "Operation completed. Use the middle button to clear the results.");
            }
            else
            {
                AppendLog(tr
                    ? "Bazı güncellemeler yüklenememiş olabilir. Ayrıntılar yukarıdaki Winget çıktısında gösteriliyor."
                    : "Some updates may not have installed. Review the WinGet output above for details.");
            }
        }
        catch (Exception ex)
        {
            AppendLog((tr ? "HATA: " : "ERROR: ") + ex.Message);
            MessageBox.Show(ex.Message, "Winget Updater", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;

        _cachedUpdates = Array.Empty<UpdateItem>();
        LogBox.Clear();
        AppendLog(_language == "tr"
            ? "Güncelleme listesi ve işlem çıktısı temizlendi."
            : "The update list and operation output have been cleared.");
    }

    private void WindowsUpdateButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:windowsupdate") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Winget Updater", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var settings = new SettingsWindow(_language, _darkTheme) { Owner = this };
        if (settings.ShowDialog() == true)
        {
            _language = settings.SelectedLanguage;
            _darkTheme = settings.IsDarkTheme;
            ApplyLanguage();
            ApplyTheme();
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        CheckAndInstallButton.IsEnabled = !busy;
        ClearButton.IsEnabled = !busy;
        WindowsUpdateButton.IsEnabled = !busy;
        SettingsButton.IsEnabled = !busy;
    }

    private void AppendLog(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        LogBox.AppendText(message + Environment.NewLine);
        LogBox.ScrollToEnd();
    }

    private void ApplyLanguage()
    {
        bool tr = _language == "tr";
        CheckAndInstallButton.Content = tr
            ? "GÜNCELLEMELERİ YÜKLE"
            : "INSTALL UPDATES";
        ClearButton.Content = tr ? "GÜNCELLEME LİSTESİNİ TEMİZLE" : "CLEAR UPDATE LIST";
        WindowsUpdateButton.Content = tr ? "WINDOWS UPDATE'İ AÇ" : "OPEN WINDOWS UPDATE";
        CheckAndInstallDescription.Text = tr
            ? "Winget ile güncellemeleri kontrol eder ve bulunan güncellemeleri otomatik yükler."
            : "Checks for updates with WinGet and automatically installs available updates.";
        ClearDescription.Text = tr
            ? "Son kontrol sonuçlarını, işlem çıktısını ve bellekte tutulan listeyi temizler."
            : "Clears the latest check results, operation output, and the in-memory update list.";
        WindowsDescription.Text = tr
            ? "Windows'un kendi güncelleme sayfasını Ayarlar uygulamasında açar."
            : "Opens the Windows Update page in Windows Settings.";
        LogTitle.Text = tr ? "İşlemler" : "Operations";
    }

    private void ApplyTheme()
    {
        Resources["WindowBackground"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_darkTheme ? "#202124" : "#E2E2E2"));
        Resources["MainText"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_darkTheme ? "#F1F1F1" : "#4A4A4A"));
        Resources["PanelBackground"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_darkTheme ? "#111111" : "#050505"));
    }
}
