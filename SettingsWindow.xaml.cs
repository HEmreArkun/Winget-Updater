using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace WingetUpdater;

public partial class SettingsWindow : Window
{
    public string SelectedLanguage { get; private set; } = "en";
    public bool IsDarkTheme { get; private set; }

    public SettingsWindow(string language, bool darkTheme)
    {
        InitializeComponent();
        SelectedLanguage = language;
        IsDarkTheme = darkTheme;
        LanguageCombo.SelectedIndex = language == "tr" ? 1 : 0;
        ThemeCombo.SelectedIndex = darkTheme ? 1 : 0;
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        bool tr = SelectedLanguage == "tr";
        Title = tr ? "Ayarlar" : "Settings";
        Header.Text = tr ? "AYARLAR" : "SETTINGS";
        LanguageLabel.Text = tr ? "Dil" : "Language";
        ThemeLabel.Text = tr ? "Tema" : "Theme";
        ((ComboBoxItem)LanguageCombo.Items[0]).Content = "English";
        ((ComboBoxItem)LanguageCombo.Items[1]).Content = "Türkçe";
        ((ComboBoxItem)ThemeCombo.Items[0]).Content = tr ? "Aydınlık" : "Light";
        ((ComboBoxItem)ThemeCombo.Items[1]).Content = tr ? "Karanlık" : "Dark";
        CancelButton.Content = tr ? "İptal" : "Cancel";
        SaveButton.Content = tr ? "Kaydet" : "Save";
    }

    private void Github_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("https://github.com/HEmreArkun") { UseShellExecute = true });
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        SelectedLanguage = ((ComboBoxItem)LanguageCombo.SelectedItem).Tag?.ToString() ?? "en";
        IsDarkTheme = ((ComboBoxItem)ThemeCombo.SelectedItem).Tag?.ToString() == "dark";
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
