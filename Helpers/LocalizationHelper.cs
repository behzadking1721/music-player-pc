using Windows.ApplicationModel.Resources;
using Windows.Globalization;

namespace MusicPlayer.Helpers;

public static class LocalizationHelper
{
    private static ResourceLoader? _resourceLoader;

    static LocalizationHelper()
    {
        _resourceLoader = ResourceLoader.GetForCurrentView();
    }

    public static string GetString(string key)
    {
        try
        {
            return _resourceLoader?.GetString(key) ?? key;
        }
        catch
        {
            return key;
        }
    }

    public static void SetLanguage(string languageCode)
    {
        ApplicationLanguages.PrimaryLanguageOverride = languageCode;
    }
}