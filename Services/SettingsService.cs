using Microsoft.UI.Xaml;
using Windows.Storage;

namespace MusicPlayer.Services;

public class SettingsService : ISettingsService
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly ApplicationDataContainer _localSettings = ApplicationData.Current.LocalSettings;

    public ElementTheme CurrentTheme { get; set; } = ElementTheme.Default;
    public string CurrentLanguage { get; set; } = "en-US";
    public bool IsRtlEnabled { get; set; } = false;
    public bool IsAccessibilityEnabled { get; set; } = false;
    public double FontScale { get; set; } = 1.0;
    public bool IsKeyboardNavigationEnabled { get; set; } = false;
    public bool EnableCrashReporting { get; set; } = true;
    public bool EnableTelemetry { get; set; } = true;

    public event EventHandler<string>? SettingChanged;

    public async Task LoadSettingsAsync()
    {
        await _semaphore.WaitAsync();
        try
        {
            CurrentTheme = Enum.TryParse<ElementTheme>(_localSettings.Values["Theme"]?.ToString(), out var theme) ? theme : ElementTheme.Default;
            CurrentLanguage = _localSettings.Values["Language"]?.ToString() ?? "en-US";
            IsRtlEnabled = (bool?)_localSettings.Values["IsRtl"] ?? false;
            IsAccessibilityEnabled = (bool?)_localSettings.Values["IsAccessibility"] ?? false;
            FontScale = (double?)_localSettings.Values["FontScale"] ?? 1.0;
            IsKeyboardNavigationEnabled = (bool?)_localSettings.Values["IsKeyboardNavigation"] ?? false;
            EnableCrashReporting = (bool?)_localSettings.Values["EnableCrashReporting"] ?? true;
            EnableTelemetry = (bool?)_localSettings.Values["EnableTelemetry"] ?? true;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task SaveSettingsAsync()
    {
        await _semaphore.WaitAsync();
        try
        {
            _localSettings.Values["Theme"] = CurrentTheme.ToString();
            _localSettings.Values["Language"] = CurrentLanguage;
            _localSettings.Values["IsRtl"] = IsRtlEnabled;
            _localSettings.Values["IsAccessibility"] = IsAccessibilityEnabled;
            _localSettings.Values["FontScale"] = FontScale;
            _localSettings.Values["IsKeyboardNavigation"] = IsKeyboardNavigationEnabled;
            _localSettings.Values["EnableCrashReporting"] = EnableCrashReporting;
            _localSettings.Values["EnableTelemetry"] = EnableTelemetry;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public void NotifySettingChanged(string settingName)
    {
        SettingChanged?.Invoke(this, settingName);
    }
}