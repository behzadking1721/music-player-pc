using Microsoft.Extensions.Logging;
using Sentry;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading.Tasks;

namespace MusicPlayer.Services
{
    public class TelemetryService : ITelemetryService, IDisposable
    {
        private readonly ISettingsService _settingsService;
        private readonly ILogger<TelemetryService> _logger;
        private bool _isInitialized;
        private readonly Stopwatch _startupStopwatch;

        public TelemetryService(ISettingsService settingsService, ILogger<TelemetryService> logger)
        {
            _settingsService = settingsService;
            _logger = logger;
            _startupStopwatch = Stopwatch.StartNew();
        }

        public async Task InitializeAsync()
        {
            try
            {
                if (!_settingsService.EnableCrashReporting && !_settingsService.EnableTelemetry)
                {
                    _logger.LogInformation("Telemetry disabled by user settings");
                    return;
                }

                var dsn = Environment.GetEnvironmentVariable("SENTRY_DSN");
                if (string.IsNullOrEmpty(dsn))
                {
                    _logger.LogWarning("SENTRY_DSN not configured");
                    return;
                }

                SentrySdk.Init(options =>
                {
                    options.Dsn = dsn;
                    options.Environment = GetEnvironment();
                    options.Release = GetVersion();
                    options.TracesSampleRate = 0.1;
                    options.ProfilesSampleRate = 0.1;
                    options.SendDefaultPii = false;
                    options.AttachStacktrace = true;
                    options.AutoSessionTracking = true;
                    options.IsGlobalModeEnabled = true;
                });

                SentrySdk.ConfigureScope(scope =>
                {
                    scope.SetTag("app.name", "MusicPlayerPC");
                    scope.SetTag("app.version", GetVersion());
                    scope.SetTag("os.name", Environment.OSVersion.Platform.ToString());
                    scope.SetTag("os.version", Environment.OSVersion.Version.ToString());
                    scope.SetTag("runtime.version", Environment.Version.ToString());
                });

                _isInitialized = true;
                _logger.LogInformation("Telemetry initialized successfully");

                // Track startup time
                _startupStopwatch.Stop();
                TrackMetric(TelemetryMetrics.StartupTime, _startupStopwatch.ElapsedMilliseconds);
                TrackEvent(TelemetryEvents.AppStart, new Dictionary<string, string>
                {
                    ["startup_time"] = _startupStopwatch.ElapsedMilliseconds.ToString(),
                    ["version"] = GetVersion()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize telemetry");
            }
        }

        public void TrackEvent(string eventName, Dictionary<string, string>? properties = null)
        {
            if (!_isInitialized || !_settingsService.EnableTelemetry) return;

            try
            {
                SentrySdk.AddBreadcrumb(eventName, "event", data: properties);
                
                using var transaction = SentrySdk.StartTransaction(eventName, "event");
                if (properties != null)
                {
                    foreach (var prop in properties)
                    {
                        transaction.SetTag(prop.Key, prop.Value);
                    }
                }
                transaction.Finish();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to track event: {EventName}", eventName);
            }
        }

        public void TrackException(Exception exception, Dictionary<string, string>? properties = null)
        {
            if (!_isInitialized || !_settingsService.EnableCrashReporting) return;

            try
            {
                SentrySdk.ConfigureScope(scope =>
                {
                    if (properties != null)
                    {
                        foreach (var prop in properties)
                        {
                            scope.SetTag(prop.Key, SanitizeValue(prop.Value));
                        }
                    }
                });

                SentrySdk.CaptureException(exception);
                _logger.LogError(exception, "Exception tracked to telemetry");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to track exception");
            }
        }

        public void TrackMetric(string name, double value, Dictionary<string, string>? properties = null)
        {
            if (!_isInitialized || !_settingsService.EnableTelemetry) return;

            try
            {
                using var transaction = SentrySdk.StartTransaction(name, "metric");
                transaction.SetMeasurement(name, value);
                
                if (properties != null)
                {
                    foreach (var prop in properties)
                    {
                        transaction.SetTag(prop.Key, prop.Value);
                    }
                }
                
                transaction.Finish();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to track metric: {MetricName}", name);
            }
        }

        public void SetUserId(string userId)
        {
            if (!_isInitialized) return;

            try
            {
                SentrySdk.ConfigureScope(scope =>
                {
                    scope.User = new User { Id = SanitizeUserId(userId) };
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set user ID");
            }
        }

        public void Flush()
        {
            if (!_isInitialized) return;

            try
            {
                SentrySdk.FlushAsync(TimeSpan.FromSeconds(5)).Wait();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to flush telemetry");
            }
        }

        private static string GetVersion()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version;
            return version?.ToString() ?? "1.0.0";
        }

        private static string GetEnvironment()
        {
#if DEBUG
            return "development";
#else
            return "production";
#endif
        }

        private static string SanitizeValue(string value)
        {
            // Remove file paths and personal information
            if (value.Contains("\\") || value.Contains("/"))
            {
                return "[FILE_PATH]";
            }
            
            if (value.Contains("@"))
            {
                return "[EMAIL]";
            }

            return value;
        }

        private static string SanitizeUserId(string userId)
        {
            // Generate anonymous hash-based ID
            return userId.GetHashCode().ToString();
        }

        public void Dispose()
        {
            try
            {
                TrackEvent(TelemetryEvents.AppStop);
                Flush();
                SentrySdk.Close();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing telemetry service");
            }
        }
    }
}