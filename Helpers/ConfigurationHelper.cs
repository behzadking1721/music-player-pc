using System.Text.Json;
using Windows.Storage;

namespace MusicPlayer.Helpers;

public static class ConfigurationHelper
{
    private const string AcoustIdApiKeySetting = "AcoustIdApiKey";

    public static string? GetAcoustIdApiKey()
    {
        // 1. Try Environment Variable
        var envKey = Environment.GetEnvironmentVariable("ACOUSTID_API_KEY");
        if (!string.IsNullOrWhiteSpace(envKey))
        {
            return envKey;
        }

        // 2. Try appsettings.json (if exists)
        try
        {
            var appSettingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
            if (File.Exists(appSettingsPath))
            {
                var json = File.ReadAllText(appSettingsPath);
                var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("AcoustIdApiKey", out var keyElement))
                {
                    var key = keyElement.GetString();
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        return key;
                    }
                }
            }
        }
        catch
        {
            // Ignore errors reading appsettings.json
        }

        // 3. Try User Settings
        try
        {
            var localSettings = ApplicationData.Current.LocalSettings;
            if (localSettings.Values.TryGetValue(AcoustIdApiKeySetting, out var value) && value is string key && !string.IsNullOrWhiteSpace(key))
            {
                return key;
            }
        }
        catch
        {
            // Ignore errors reading settings
        }

        return null;
    }

    public static void SetAcoustIdApiKey(string apiKey)
    {
        try
        {
            var localSettings = ApplicationData.Current.LocalSettings;
            localSettings.Values[AcoustIdApiKeySetting] = apiKey;
        }
        catch
        {
            // Ignore errors saving settings
        }
    }
}

