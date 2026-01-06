using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using MusicPlayer.Models;
using NAudio.Wave;

namespace MusicPlayer.Services;

public class AudioPlayerService : IAudioPlayerService, IDisposable
{
    private readonly ILogger<AudioPlayerService>? _logger;
    private readonly IMusicLibraryService? _musicLibraryService;
    private AudioFileReader? _audioFileReader;
    private AudioFileReader? _nextAudioFileReader;
    private WaveOutEvent? _waveOut;
    private DispatcherTimer? _progressTimer;
    private readonly List<Track> _queue = new();
    private int _currentIndex = -1;
    private PlaybackState _currentState = PlaybackState.Stopped;
    private float _volume = 0.5f;
    private bool _isShuffle;
    private RepeatMode _repeatMode = RepeatMode.None;
    private readonly object _lockObject = new();
    private bool _disposed = false;
    private bool _isStopping = false;
    private Playlist? _currentPlaylist;
    private bool _isTransitioning = false;

    // Events
    public event EventHandler<PlayerStateChangedEventArgs>? StateChanged;
    public event EventHandler<PlaybackProgressEventArgs>? ProgressChanged;
    public event EventHandler<Track>? TrackChanged;
    public event EventHandler? QueueChanged;

    public AudioPlayerService(ILogger<AudioPlayerService>? logger = null, IMusicLibraryService? musicLibraryService = null)
    {
        _logger = logger;
        _musicLibraryService = musicLibraryService;

        // Create DispatcherTimer for progress updates
        var dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        if (dispatcherQueue != null)
        {
            _progressTimer = new DispatcherTimer();
            _progressTimer.Interval = TimeSpan.FromMilliseconds(100);
            _progressTimer.Tick += OnProgressTimerTick;
        }
        else
        {
            _logger?.LogWarning("DispatcherQueue not available, progress updates may not work correctly");
        }
    }

    // Properties
    public PlaybackState CurrentState
    {
        get
        {
            lock (_lockObject)
            {
                return _currentState;
            }
        }
    }

    public Track? CurrentTrack
    {
        get
        {
            lock (_lockObject)
            {
                if (_currentIndex >= 0 && _currentIndex < _queue.Count)
                {
                    return _queue[_currentIndex];
                }
                return null;
            }
        }
    }

    public TimeSpan Position
    {
        get
        {
            lock (_lockObject)
            {
                return _audioFileReader?.CurrentTime ?? TimeSpan.Zero;
            }
        }
        set
        {
            _ = SeekAsync(value);
        }
    }

    public TimeSpan Duration
    {
        get
        {
            lock (_lockObject)
            {
                return _audioFileReader?.TotalTime ?? TimeSpan.Zero;
            }
        }
    }

    public float Volume
    {
        get
        {
            lock (_lockObject)
            {
                return _volume;
            }
        }
        set
        {
            lock (_lockObject)
            {
                _volume = Math.Clamp(value, 0.0f, 1.0f);
                if (_waveOut != null)
                {
                    _waveOut.Volume = _volume;
                }
            }
        }
    }

    public bool IsShuffle
    {
        get
        {
            lock (_lockObject)
            {
                return _isShuffle;
            }
        }
        set
        {
            lock (_lockObject)
            {
                _isShuffle = value;
                OnQueueChanged();
            }
        }
    }

    public RepeatMode RepeatMode
    {
        get
        {
            lock (_lockObject)
            {
                return _repeatMode;
            }
        }
        set
        {
            lock (_lockObject)
            {
                _repeatMode = value;
                OnQueueChanged();
            }
        }
    }

    public IReadOnlyList<Track> Queue
    {
        get
        {
            lock (_lockObject)
            {
                return _queue.AsReadOnly();
            }
        }
    }

    public Playlist? CurrentPlaylist
    {
        get
        {
            lock (_lockObject)
            {
                return _currentPlaylist;
            }
        }
    }

    private void EnsureWaveOutInitialized()
    {
        if (_waveOut == null)
        {
            _waveOut = new WaveOutEvent();
            _waveOut.PlaybackStopped += OnPlaybackStopped;
        }
    }

    private Track? GetNextTrackForPreload()
    {
        if (_queue.Count == 0 || _currentIndex < 0)
            return null;

        int nextIndex = _currentIndex + 1;
        if (nextIndex >= _queue.Count)
        {
            if (_repeatMode == RepeatMode.All)
            {
                nextIndex = 0;
            }
            else
            {
                return null;
            }
        }

        return _queue[nextIndex];
    }

    private void PreloadNextTrack()
    {
        try
        {
            var nextTrack = GetNextTrackForPreload();
            if (nextTrack != null && !string.IsNullOrWhiteSpace(nextTrack.FilePath) && File.Exists(nextTrack.FilePath))
            {
                _nextAudioFileReader?.Dispose();
                _nextAudioFileReader = new AudioFileReader(nextTrack.FilePath);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to preload next track");
            _nextAudioFileReader?.Dispose();
            _nextAudioFileReader = null;
        }
    }

    // Playback Control Methods
    public async Task PlayAsync(Track track)
    {
        if (track == null)
        {
            _logger?.LogWarning("Attempted to play null track");
            return;
        }

        if (string.IsNullOrWhiteSpace(track.FilePath) || !File.Exists(track.FilePath))
        {
            _logger?.LogError("Track file not found: {FilePath}", track.FilePath);
            return;
        }

        try
        {
            await StopAsync();

            lock (_lockObject)
            {
                // Dispose old current reader (but reuse WaveOutEvent)
                _audioFileReader?.Dispose();
                _nextAudioFileReader?.Dispose();
                _nextAudioFileReader = null;

                // Create new AudioFileReader
                _audioFileReader = new AudioFileReader(track.FilePath);

                // Ensure WaveOutEvent exists and reuse it
                EnsureWaveOutInitialized();
                
                // Stop and reinit with new source (required for NAudio, but we keep the same WaveOutEvent instance)
                if (_waveOut.PlaybackState != NAudio.Wave.PlaybackState.Stopped)
                {
                    _waveOut.Stop();
                }
                _waveOut.Init(_audioFileReader);

                // Set volume
                _waveOut.Volume = _volume;

                // Start playback
                _waveOut.Play();

                // Update state
                var oldState = _currentState;
                _currentState = PlaybackState.Playing;

                // Start progress timer
                _progressTimer?.Start();

                // Preload next track for gapless playback
                PreloadNextTrack();

                // Raise events
                OnStateChanged(oldState, _currentState, track);
                OnTrackChanged(track);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error playing track: {FilePath}", track.FilePath);
            lock (_lockObject)
            {
                _currentState = PlaybackState.Stopped;
                OnStateChanged(PlaybackState.Loading, PlaybackState.Stopped, null);
            }
        }
    }

    private async Task PlayNextTrackGaplessAsync(Track nextTrack)
    {
        if (nextTrack == null || string.IsNullOrWhiteSpace(nextTrack.FilePath) || !File.Exists(nextTrack.FilePath))
        {
            return;
        }

        try
        {
            lock (_lockObject)
            {
                _isTransitioning = true;

                // If we have a preloaded next track, use it; otherwise create a new one
                AudioFileReader? newReader = _nextAudioFileReader;
                if (newReader != null)
                {
                    // Reset the preloaded reader to the beginning
                    newReader.Position = 0;
                }
                else
                {
                    newReader = new AudioFileReader(nextTrack.FilePath);
                }

                // Dispose old current reader
                _audioFileReader?.Dispose();

                // Swap to the next reader
                _audioFileReader = newReader;
                _nextAudioFileReader = null;

                // Reinit WaveOutEvent with new source (this is the minimal gap we can achieve with NAudio)
                if (_waveOut != null)
                {
                    if (_waveOut.PlaybackState != PlaybackState.Stopped)
                    {
                        _waveOut.Stop();
                    }
                    _waveOut.Init(_audioFileReader);
                    _waveOut.Volume = _volume;
                    _waveOut.Play();
                }

                // Update state
                var oldState = _currentState;
                _currentState = PlaybackState.Playing;

                // Start progress timer
                _progressTimer?.Start();

                // Preload next track
                PreloadNextTrack();

                _isTransitioning = false;

                // Raise events
                OnStateChanged(oldState, _currentState, nextTrack);
                OnTrackChanged(nextTrack);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error playing next track gapless: {FilePath}", nextTrack.FilePath);
            lock (_lockObject)
            {
                _isTransitioning = false;
                _currentState = PlaybackState.Stopped;
            }
        }
    }

    public async Task PlayAsync()
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                if (_waveOut != null && _currentState == PlaybackState.Paused)
                {
                    _waveOut.Play();
                    var oldState = _currentState;
                    _currentState = PlaybackState.Playing;
                    _progressTimer?.Start();
                    OnStateChanged(oldState, _currentState, CurrentTrack);
                }
            }
        });
    }

    public async Task PauseAsync()
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                if (_waveOut != null && _currentState == PlaybackState.Playing)
                {
                    _waveOut.Pause();
                    var oldState = _currentState;
                    _currentState = PlaybackState.Paused;
                    _progressTimer?.Stop();
                    OnStateChanged(oldState, _currentState, CurrentTrack);
                }
            }
        });
    }

    public async Task StopAsync()
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                _isStopping = true;
                try
                {
                    if (_waveOut != null)
                    {
                        _waveOut.Stop();
                        var oldState = _currentState;
                        _currentState = PlaybackState.Stopped;
                        _progressTimer?.Stop();
                        OnStateChanged(oldState, _currentState, CurrentTrack);
                    }
                }
                finally
                {
                    _isStopping = false;
                }
            }
        });
    }

    public async Task NextAsync()
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                if (_queue.Count == 0)
                {
                    return;
                }

                if (_isShuffle)
                {
                    // Random next track
                    var random = new Random();
                    _currentIndex = random.Next(_queue.Count);
                }
                else
                {
                    // Next track in queue
                    _currentIndex++;
                    if (_currentIndex >= _queue.Count)
                    {
                        if (_repeatMode == RepeatMode.All)
                        {
                            _currentIndex = 0;
                        }
                        else
                        {
                            _currentIndex = _queue.Count - 1;
                            return;
                        }
                    }
                }

                if (_currentIndex >= 0 && _currentIndex < _queue.Count)
                {
                    var nextTrack = _queue[_currentIndex];
                    // Use gapless transition if we're currently playing, otherwise use regular PlayAsync
                    if (_currentState == PlaybackState.Playing && _waveOut != null && _waveOut.PlaybackState == NAudio.Wave.PlaybackState.Playing)
                    {
                        _ = PlayNextTrackGaplessAsync(nextTrack);
                    }
                    else
                    {
                        _ = PlayAsync(nextTrack);
                    }
                }
            }
        });
    }

    public async Task PreviousAsync()
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                if (_queue.Count == 0)
                {
                    return;
                }

                // If position is more than 3 seconds, seek to beginning
                if (_audioFileReader != null && _audioFileReader.CurrentTime.TotalSeconds > 3)
                {
                    _audioFileReader.CurrentTime = TimeSpan.Zero;
                    OnProgressChanged();
                    return;
                }

                // Previous track
                if (_isShuffle)
                {
                    // Random previous track
                    var random = new Random();
                    _currentIndex = random.Next(_queue.Count);
                }
                else
                {
                    _currentIndex--;
                    if (_currentIndex < 0)
                    {
                        if (_repeatMode == RepeatMode.All)
                        {
                            _currentIndex = _queue.Count - 1;
                        }
                        else
                        {
                            _currentIndex = 0;
                            return;
                        }
                    }
                }

                if (_currentIndex >= 0 && _currentIndex < _queue.Count)
                {
                    var previousTrack = _queue[_currentIndex];
                    _ = PlayAsync(previousTrack);
                }
            }
        });
    }

    public async Task SeekAsync(TimeSpan position)
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                if (_audioFileReader != null)
                {
                    _audioFileReader.CurrentTime = position;
                    OnProgressChanged();
                }
            }
        });
    }

    // Queue Management Methods
    public async Task SetQueueAsync(IEnumerable<Track> tracks, int startIndex = 0)
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                _queue.Clear();
                _queue.AddRange(tracks);
                _currentIndex = Math.Clamp(startIndex, -1, _queue.Count - 1);
                // Clear current playlist when queue is set manually
                _currentPlaylist = null;
                OnQueueChanged();

                if (_currentIndex >= 0 && _currentIndex < _queue.Count)
                {
                    var track = _queue[_currentIndex];
                    _ = PlayAsync(track);
                }
            }
        });
    }

    public async Task AddToQueueAsync(Track track)
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                _queue.Add(track);
                OnQueueChanged();
            }
        });
    }

    public async Task AddToQueueAsync(IEnumerable<Track> tracks)
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                _queue.AddRange(tracks);
                OnQueueChanged();
            }
        });
    }

    public async Task InsertInQueueAsync(int index, Track track)
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                var clampedIndex = Math.Clamp(index, 0, _queue.Count);
                _queue.Insert(clampedIndex, track);

                // Adjust current index if needed
                if (clampedIndex <= _currentIndex)
                {
                    _currentIndex++;
                }

                OnQueueChanged();
            }
        });
    }

    public async Task RemoveFromQueueAsync(int index)
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                if (index < 0 || index >= _queue.Count)
                {
                    return;
                }

                _queue.RemoveAt(index);

                // Adjust current index if needed
                if (index < _currentIndex)
                {
                    _currentIndex--;
                }
                else if (index == _currentIndex)
                {
                    // If current track was removed, stop playback
                    _ = StopAsync();
                    _currentIndex = -1;
                }

                OnQueueChanged();
            }
        });
    }

    public async Task ClearQueueAsync()
    {
        await Task.Run(async () =>
        {
            lock (_lockObject)
            {
                _queue.Clear();
                _currentIndex = -1;
                _currentPlaylist = null;
                OnQueueChanged();
            }
            await StopAsync();
        });
    }

    public async Task ShuffleQueueAsync()
    {
        await Task.Run(() =>
        {
            lock (_lockObject)
            {
                if (_queue.Count <= 1)
                {
                    return;
                }

                var currentTrack = CurrentTrack;
                var tracksToShuffle = _queue.ToList();

                // Remove current track from shuffle
                if (currentTrack != null && _currentIndex >= 0)
                {
                    tracksToShuffle.RemoveAt(_currentIndex);
                }

                // Shuffle the rest using Fisher-Yates algorithm
                var random = new Random();
                for (int i = tracksToShuffle.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (tracksToShuffle[i], tracksToShuffle[j]) = (tracksToShuffle[j], tracksToShuffle[i]);
                }

                // Reinsert current track at its position
                if (currentTrack != null && _currentIndex >= 0)
                {
                    tracksToShuffle.Insert(_currentIndex, currentTrack);
                }

                _queue.Clear();
                _queue.AddRange(tracksToShuffle);

                OnQueueChanged();
            }
        });
    }

    // Playlist Management Methods
    public async Task LoadPlaylistAsync(Playlist playlist, int startIndex = 0)
    {
        if (playlist == null)
        {
            _logger?.LogWarning("Attempted to load null playlist");
            return;
        }

        if (_musicLibraryService == null)
        {
            _logger?.LogError("MusicLibraryService not available, cannot load playlist");
            return;
        }

        try
        {
            var tracks = await _musicLibraryService.GetPlaylistTracksAsync(playlist.Id);
            var trackList = tracks.ToList();

            lock (_lockObject)
            {
                _currentPlaylist = playlist;
            }

            await SetQueueAsync(trackList, startIndex);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error loading playlist: {PlaylistId}", playlist.Id);
            lock (_lockObject)
            {
                _currentPlaylist = null;
            }
        }
    }

    public async Task SaveQueueToPlaylistAsync(Playlist playlist)
    {
        if (playlist == null)
        {
            _logger?.LogWarning("Attempted to save queue to null playlist");
            return;
        }

        if (_musicLibraryService == null)
        {
            _logger?.LogError("MusicLibraryService not available, cannot save queue to playlist");
            return;
        }

        try
        {
            lock (_lockObject)
            {
                var trackPositions = new Dictionary<int, int>();
                for (int i = 0; i < _queue.Count; i++)
                {
                    trackPositions[_queue[i].Id] = i;
                }

                _ = _musicLibraryService.ReorderPlaylistTracksAsync(playlist.Id, trackPositions);
                _currentPlaylist = playlist;
            }

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error saving queue to playlist: {PlaylistId}", playlist.Id);
        }
    }

    // Event Handlers
    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        lock (_lockObject)
        {
            if (_disposed || _isTransitioning)
            {
                return;
            }

            // Don't auto-advance if we're manually stopping
            if (_isStopping || (_currentState == PlaybackState.Stopped && _repeatMode == RepeatMode.None))
            {
                return;
            }

            // Handle repeat modes - use gapless transition when possible
            switch (_repeatMode)
            {
                case RepeatMode.One:
                    // Replay current track
                    if (CurrentTrack != null)
                    {
                        _ = PlayNextTrackGaplessAsync(CurrentTrack);
                    }
                    break;

                case RepeatMode.All:
                    // Play next track (with wrap around) - use gapless transition
                    var nextTrackAll = GetNextTrackForPreload();
                    if (nextTrackAll != null)
                    {
                        _currentIndex = (_currentIndex + 1) % _queue.Count;
                        _ = PlayNextTrackGaplessAsync(nextTrackAll);
                    }
                    break;

                case RepeatMode.None:
                default:
                    // Play next if available, otherwise stop
                    if (_currentIndex + 1 < _queue.Count)
                    {
                        var nextTrack = GetNextTrackForPreload();
                        if (nextTrack != null)
                        {
                            _currentIndex++;
                            _ = PlayNextTrackGaplessAsync(nextTrack);
                        }
                    }
                    else
                    {
                        _ = StopAsync();
                    }
                    break;
            }
        }
    }

    private void OnProgressTimerTick(object? sender, object e)
    {
        lock (_lockObject)
        {
            if (_audioFileReader != null && _currentState == PlaybackState.Playing)
            {
                OnProgressChanged();

                // Preload next track when current track is near the end (within last 5 seconds)
                if (_nextAudioFileReader == null && _audioFileReader.TotalTime.TotalSeconds > 0)
                {
                    var remaining = _audioFileReader.TotalTime - _audioFileReader.CurrentTime;
                    if (remaining.TotalSeconds <= 5.0)
                    {
                        PreloadNextTrack();
                    }
                }
            }
        }
    }

    // Event Raisers
    private void OnStateChanged(PlaybackState oldState, PlaybackState newState, Track? track)
    {
        StateChanged?.Invoke(this, new PlayerStateChangedEventArgs(oldState, newState, track));
    }

    private void OnProgressChanged()
    {
        if (_audioFileReader != null)
        {
            var position = _audioFileReader.CurrentTime;
            var duration = _audioFileReader.TotalTime;
            ProgressChanged?.Invoke(this, new PlaybackProgressEventArgs(position, duration));
        }
    }

    private void OnTrackChanged(Track track)
    {
        TrackChanged?.Invoke(this, track);
    }

    private void OnQueueChanged()
    {
        QueueChanged?.Invoke(this, EventArgs.Empty);
    }

    // Dispose Pattern
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (_lockObject)
        {
            _disposed = true;
            _isStopping = true;

            // Stop playback
            _ = StopAsync();

            // Dispose timer
            _progressTimer?.Stop();
            _progressTimer = null;

            // Dispose audio resources
            _audioFileReader?.Dispose();
            _audioFileReader = null;
            _nextAudioFileReader?.Dispose();
            _nextAudioFileReader = null;

            _waveOut?.Dispose();
            _waveOut = null;
        }

        GC.SuppressFinalize(this);
    }
}

