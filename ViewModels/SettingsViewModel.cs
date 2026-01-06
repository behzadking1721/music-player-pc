using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using MusicPlayer.Services;
using MusicPlayer.Helpers;

namespace MusicPlayer.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private ElementTheme selectedTheme = ElementTheme.Default;

    [ObservableProperty]
    private string selectedLanguage = "en-US";

    [ObservableProperty]
    private bool isRtlEnabled = false;

    [ObservableProperty]
    private bool isAccessibilityEnabled = false;

    [ObservableProperty]
    private double fontScale = 1.0;

    [ObservableProperty]
    private bool isKeyboardNavigationEnabled = false;

    public ObservableCollection<string> AvailableLanguages { get; } = new() { "en-US", "fa-IR" };
    public ObservableCollection<ElementTheme> AvailableThemes { get; } = new() { ElementTheme.Light, ElementTheme.Dark, ElementTheme.Default };

    public SettingsViewModel(ISettingsService settingsService)
    {
        _settingsService = settingsService;
        LoadSettingsCommand.Execute(null);
    }

    [RelayCommand]
    private async Task LoadSettingsAsync()
    {
        await _settingsService.LoadSettingsAsync();
        SelectedTheme = _settingsService.CurrentTheme;
        SelectedLanguage = _settingsService.CurrentLanguage;
        IsRtlEnabled = _settingsService.IsRtlEnabled;
        IsAccessibilityEnabled = _settingsService.IsAccessibilityEnabled;
        FontScale = _settingsService.FontScale;
        IsKeyboardNavigationEnabled = _settingsService.IsKeyboardNavigationEnabled;
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        _settingsService.CurrentTheme = SelectedTheme;
        _settingsService.CurrentLanguage = SelectedLanguage;
        _settingsService.IsRtlEnabled = IsRtlEnabled;
        _settingsService.IsAccessibilityEnabled = IsAccessibilityEnabled;
        _settingsService.FontScale = FontScale;
        _settingsService.IsKeyboardNavigationEnabled = IsKeyboardNavigationEnabled;

        await _settingsService.SaveSettingsAsync();
        
        ApplyTheme();
        ApplyRtl();
        ApplyLanguage();
        ApplyFontScale();
        ApplyAccessibilitySettings();
    }

    [RelayCommand]
    private void ApplyTheme()
    {
        var window = App.GetService<MainWindow>();
        window.RequestedTheme = SelectedTheme;
    }

    [RelayCommand]
    private void ApplyLanguage()
    {
        LocalizationHelper.SetLanguage(SelectedLanguage);
    }

    [RelayCommand]
    private void ApplyRtl()
    {
        var window = App.GetService<MainWindow>();
        window.FlowDirection = IsRtlEnabled ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }

    [RelayCommand]
    private async Task ResetToDefaultsAsync()
    {
        SelectedTheme = ElementTheme.Default;
        SelectedLanguage = "en-US";
        IsRtlEnabled = false;
        IsAccessibilityEnabled = false;
        FontScale = 1.0;
        IsKeyboardNavigationEnabled = false;
        
        await SaveSettingsAsync();
    }

    private void ApplyFontScale()
    {
        Application.Current.Resources["ScaledFontSize"] = 14 * FontScale;
    }

    private void ApplyAccessibilitySettings()
    {
        // Accessibility settings will be applied through the main window
        var window = App.GetService<MainWindow>();
        // Additional accessibility features can be implemented here
    }
}