using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using MusicPlayer.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MusicPlayer
{
    public partial class App : Application
    {
        public IHost Host { get; }
        private ITelemetryService? _telemetryService;
        
        public App()
        {
            this.InitializeComponent();
            ConfigureExceptionHandlers();
            
            Host = Microsoft.Extensions.Hosting.Host
                .CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                    // ثبت سرویس‌ها
                    ConfigureServices(services);
                })
                .Build();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // ثبت MainWindow
            services.AddSingleton<MainWindow>();
            
            // ثبت سرویس‌های اسکن
            services.AddSingleton<IScanService, ScanService>();
            
            // ثبت سرویس کتابخانه موسیقی
            services.AddSingleton<IMusicLibraryService, MusicLibraryService>();
            
            // ثبت سرویس پخش صوت
            services.AddSingleton<IAudioPlayerService, AudioPlayerService>();
            
            // ثبت سرویس Metadata Fetcher
            services.AddSingleton<IMetadataFetcherService, MetadataFetcherService>();
            
            // ثبت سرویس Cover Art
            services.AddSingleton<ICoverArtService, CoverArtService>();
            
            // ثبت سرویس Lyrics
            services.AddSingleton<ILyricsService, LyricsService>();
            
            // ثبت سرویس Tag Editor
            services.AddSingleton<ITagEditorService, TagEditorService>();
            
            // ثبت سرویس Playlist
            services.AddSingleton<IPlaylistService, PlaylistService>();
            
            // ثبت سرویس Settings
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<ITelemetryService, TelemetryService>();
            
            // ثبت ViewModels
            services.AddSingleton<ViewModels.MainViewModel>();
            services.AddSingleton<ViewModels.TrackListViewModel>();
            services.AddSingleton<ViewModels.PlayerControlViewModel>();
            services.AddTransient<ViewModels.TagEditorViewModel>();
            services.AddTransient<ViewModels.PlaylistManagementViewModel>();
            services.AddSingleton<ViewModels.SettingsViewModel>();
        }

        private void ConfigureExceptionHandlers()
        {
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
            this.UnhandledException += OnApplicationUnhandledException;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception exception)
            {
                _telemetryService?.TrackException(exception, new Dictionary<string, string>
                {
                    ["handler"] = "AppDomain.UnhandledException",
                    ["is_terminating"] = e.IsTerminating.ToString()
                });
            }
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            _telemetryService?.TrackException(e.Exception, new Dictionary<string, string>
            {
                ["handler"] = "TaskScheduler.UnobservedTaskException"
            });
            e.SetObserved();
        }

        private void OnApplicationUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            _telemetryService?.TrackException(e.Exception, new Dictionary<string, string>
            {
                ["handler"] = "Application.UnhandledException"
            });
            e.Handled = true;
        }

        protected override async void OnLaunched(LaunchActivatedEventArgs args)
        {
            try
            {
                await Host.StartAsync();
                
                _telemetryService = GetService<ITelemetryService>();
                await _telemetryService.InitializeAsync();
            
            // Initialize music library service
            var musicLibraryService = GetService<MusicPlayer.Services.IMusicLibraryService>();
            var databasePath = MusicPlayer.Helpers.DatabaseHelper.GetDefaultDatabasePath();
            await musicLibraryService.InitializeAsync(databasePath);
            
            // Initialize settings service
            var settingsService = GetService<MusicPlayer.Services.ISettingsService>();
            await settingsService.LoadSettingsAsync();
            
            m_window = GetService<MainWindow>();
            
            // Apply settings
            m_window.RequestedTheme = settingsService.CurrentTheme;
            m_window.FlowDirection = settingsService.IsRtlEnabled ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            MusicPlayer.Helpers.LocalizationHelper.SetLanguage(settingsService.CurrentLanguage);
            
            m_window.Activate();
            }
            catch (Exception ex)
            {
                _telemetryService?.TrackException(ex);
                throw;
            }
        }

        private Window m_window;

        public static T GetService<T>() where T : class
        {
            return ((App)Current).Host.Services.GetRequiredService<T>();
        }
    }
}

