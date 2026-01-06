using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using MusicPlayer.Models;
using MusicPlayer.Services;
using System.Collections.ObjectModel;
using System.IO;
using Windows.Storage;

namespace MusicPlayer.ViewModels;

public partial class PlayerControlViewModel : ObservableObject
{
    private readonly IAudioPlayerService _audioPlayerService;
    private readonly ILyricsService _lyricsService;
    private bool _isUpdatingPosition = false;
    private DateTime _lastLyricsUpdate = DateTime.MinValue;

    [ObservableProperty]
    private Track? currentTrack;

    [ObservableProperty]
    private PlaybackState currentState;

    [ObservableProperty]
    private TimeSpan position;

    [ObservableProperty]
    private TimeSpan duration;

    [ObservableProperty]
    private double positionSeconds;

    [ObservableProperty]
    private double durationSeconds;

    [ObservableProperty]
    private float volume;

    [ObservableProperty]
    private bool isShuffle;

    [ObservableProperty]
    private RepeatMode repeatMode;

    [ObservableProperty]
    private string currentTrackTitle = string.Empty;

    [ObservableProperty]
    private string currentTrackArtist = string.Empty;

    [ObservableProperty]
    private BitmapImage? currentTrackCover;

    [ObservableProperty]
    private string? plainLyrics;

    [ObservableProperty]
    private ObservableCollection<LrcLine> lrcLines = new();

    [ObservableProperty]
    private LrcLine? currentLrcLine;

    [ObservableProperty]
    private bool hasLyrics;

    [ObservableProperty]
    private bool isSyncedLyricsAvailable;

    public PlayerControlViewModel()
    {
        _audioPlayerService = App.GetService<IAudioPlayerService>();
        _lyricsService = App.GetService<ILyricsService>();

        // Initialize from service
        CurrentState = _audioPlayerService.CurrentState;
        CurrentTrack = _audioPlayerService.CurrentTrack;
        Position = _audioPlayerService.Position;
        Duration = _audioPlayerService.Duration;
        Volume = _audioPlayerService.Volume;
        IsShuffle = _audioPlayerService.IsShuffle;
        RepeatMode = _audioPlayerService.RepeatMode;

        UpdatePositionSeconds();
        UpdateDurationSeconds();
        UpdateTrackInfo();

        // Subscribe to events
        _audioPlayerService.StateChanged += OnStateChanged;
        _audioPlayerService.ProgressChanged += OnProgressChanged;
        _audioPlayerService.TrackChanged += OnTrackChanged;
    }

    [RelayCommand]
    private async Task PlayPauseAsync()
    {
        try
        {
            if (CurrentState == PlaybackState.Playing)
            {
                await _audioPlayerService.PauseAsync();
            }
            else
            {
                await _audioPlayerService.PlayAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in PlayPause: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task StopAsync()
    {
        try
        {
            await _audioPlayerService.StopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error stopping: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task NextAsync()
    {
        try
        {
            await _audioPlayerService.NextAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error going to next: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task PreviousAsync()
    {
        try
        {
            await _audioPlayerService.PreviousAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error going to previous: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ToggleShuffle()
    {
        _audioPlayerService.IsShuffle = !_audioPlayerService.IsShuffle;
        IsShuffle = _audioPlayerService.IsShuffle;
    }

    [RelayCommand]
    private void ToggleRepeat()
    {
        RepeatMode = RepeatMode switch
        {
            RepeatMode.None => RepeatMode.One,
            RepeatMode.One => RepeatMode.All,
            RepeatMode.All => RepeatMode.None,
            _ => RepeatMode.None
        };
        _audioPlayerService.RepeatMode = RepeatMode;
    }

    partial void OnPositionSecondsChanged(double value)
    {
        if (!_isUpdatingPosition && Duration.TotalSeconds > 0)
        {
            var newPosition = TimeSpan.FromSeconds(value);
            _audioPlayerService.Position = newPosition;
            Position = newPosition;
        }
    }

    partial void OnVolumeChanged(float value)
    {
        _audioPlayerService.Volume = value;
    }

    private void OnStateChanged(object? sender, PlayerStateChangedEventArgs e)
    {
        CurrentState = e.NewState;
    }

    private void OnProgressChanged(object? sender, PlaybackProgressEventArgs e)
    {
        _isUpdatingPosition = true;
        Position = e.Position;
        Duration = e.Duration;
        UpdatePositionSeconds();
        UpdateDurationSeconds();
        UpdateCurrentLrcLine(e.Position);
        _isUpdatingPosition = false;
    }

    private void OnTrackChanged(object? sender, Track track)
    {
        CurrentTrack = track;
        UpdateTrackInfo();
        LoadCoverArtAsync();
        LoadLyricsAsync();
    }

    private void UpdateTrackInfo()
    {
        if (CurrentTrack != null)
        {
            CurrentTrackTitle = CurrentTrack.Title;
            CurrentTrackArtist = CurrentTrack.Artist?.Name ?? "Unknown Artist";
        }
        else
        {
            CurrentTrackTitle = string.Empty;
            CurrentTrackArtist = string.Empty;
        }
    }

    private async void LoadCoverArtAsync()
    {
        if (CurrentTrack?.CoverArtPath == null || !File.Exists(CurrentTrack.CoverArtPath))
        {
            CurrentTrackCover = null;
            return;
        }

        try
        {
            var file = await StorageFile.GetFileFromPathAsync(CurrentTrack.CoverArtPath);
            var bitmap = new BitmapImage();
            await bitmap.SetSourceAsync(await file.OpenReadAsync());
            CurrentTrackCover = bitmap;
        }
        catch
        {
            CurrentTrackCover = null;
        }
    }

    private void UpdatePositionSeconds()
    {
        PositionSeconds = Position.TotalSeconds;
    }

    private void UpdateDurationSeconds()
    {
        DurationSeconds = Duration.TotalSeconds;
    }

    private async void LoadLyricsAsync()
    {
        if (CurrentTrack == null)
        {
            PlainLyrics = null;
            LrcLines.Clear();
            HasLyrics = false;
            IsSyncedLyricsAvailable = false;
            return;
        }

        try
        {
            var lyrics = await _lyricsService.GetCachedLyricsAsync(CurrentTrack.Id);
            if (lyrics?.IsAvailable != true && !string.IsNullOrEmpty(CurrentTrack.Artist?.Name) && !string.IsNullOrEmpty(CurrentTrack.Title))
            {
                lyrics = await _lyricsService.FetchLyricsAsync(CurrentTrack.Artist.Name, CurrentTrack.Title, (int)CurrentTrack.Duration.TotalSeconds);
                if (lyrics?.IsAvailable == true)
                {
                    await _lyricsService.SaveLyricsToTrackAsync(CurrentTrack.Id, lyrics);
                }
            }

            if (lyrics?.IsAvailable == true)
            {
                PlainLyrics = lyrics.PlainLyrics;
                HasLyrics = true;
                
                if (!string.IsNullOrEmpty(lyrics.SyncedLyrics))
                {
                    var lrcLines = await _lyricsService.ParseLrcLyricsAsync(lyrics.SyncedLyrics);
                    LrcLines.Clear();
                    foreach (var line in lrcLines)
                    {
                        LrcLines.Add(line);
                    }
                    IsSyncedLyricsAvailable = true;
                }
                else
                {
                    LrcLines.Clear();
                    IsSyncedLyricsAvailable = false;
                }
            }
            else
            {
                PlainLyrics = null;
                LrcLines.Clear();
                HasLyrics = false;
                IsSyncedLyricsAvailable = false;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading lyrics: {ex.Message}");
            PlainLyrics = null;
            LrcLines.Clear();
            HasLyrics = false;
            IsSyncedLyricsAvailable = false;
        }
    }

    private async void UpdateCurrentLrcLine(TimeSpan position)
    {
        // Throttle updates to every 250ms
        var now = DateTime.UtcNow;
        if ((now - _lastLyricsUpdate).TotalMilliseconds < 250)
            return;
            
        _lastLyricsUpdate = now;
        
        if (LrcLines.Count > 0)
        {
            CurrentLrcLine = await _lyricsService.GetCurrentLrcLineAsync(LrcLines.ToList(), position);
            
            // Notify UI to update highlighting if lyrics panel is bound
            OnPropertyChanged(nameof(CurrentLrcLine));
        }
    }

    [RelayCommand]
    private async Task RefreshLyricsAsync()
    {
        if (CurrentTrack?.Artist?.Name != null && CurrentTrack.Title != null)
        {
            var lyrics = await _lyricsService.FetchLyricsAsync(CurrentTrack.Artist.Name, CurrentTrack.Title, (int)CurrentTrack.Duration.TotalSeconds);
            if (lyrics?.IsAvailable == true)
            {
                await _lyricsService.SaveLyricsToTrackAsync(CurrentTrack.Id, lyrics);
                LoadLyricsAsync();
            }
        }
    }
}

