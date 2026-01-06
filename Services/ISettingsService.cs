using Microsoft.UI.Xaml;

namespace MusicPlayer.Services;

public interface ISettingsService
{
    ElementTheme CurrentTheme { get; set; }
    string CurrentLanguage { get; set; }
    bool IsRtlEnabled { get; set; }
    bool IsAccessibilityEnabled { get; set; }
    double FontScale { get; set; }
    bool IsKeyboardNavigationEnabled { get; set; }
    
    event EventHandler<string> SettingChanged;
    
    Task LoadSettingsAsync();
    Task SaveSettingsAsync();
}