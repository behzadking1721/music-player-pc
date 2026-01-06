using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MusicPlayer.Services
{
    public interface ITelemetryService
    {
        Task InitializeAsync();
        void TrackEvent(string eventName, Dictionary<string, string>? properties = null);
        void TrackException(Exception exception, Dictionary<string, string>? properties = null);
        void TrackMetric(string name, double value, Dictionary<string, string>? properties = null);
        void SetUserId(string userId);
        void Flush();
    }

    public static class TelemetryEvents
    {
        public const string AppStart = "AppStart";
        public const string AppStop = "AppStop";
        public const string TrackPlayed = "TrackPlayed";
        public const string TrackPaused = "TrackPaused";
        public const string TrackSkipped = "TrackSkipped";
        public const string PlaylistCreated = "PlaylistCreated";
        public const string SettingsChanged = "SettingsChanged";
        public const string ErrorOccurred = "ErrorOccurred";
        public const string LibraryScanned = "LibraryScanned";
        public const string MetadataFetched = "MetadataFetched";
    }

    public static class TelemetryMetrics
    {
        public const string StartupTime = "StartupTime";
        public const string LibraryLoadTime = "LibraryLoadTime";
        public const string ScanTime = "ScanTime";
        public const string MetadataFetchTime = "MetadataFetchTime";
        public const string TrackDuration = "TrackDuration";
    }
}