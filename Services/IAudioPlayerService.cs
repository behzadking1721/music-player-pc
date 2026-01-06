using MusicPlayer.Models;

namespace MusicPlayer.Services;

public interface IAudioPlayerService
{
    // Properties
    PlaybackState CurrentState { get; }
    Track? CurrentTrack { get; }
    TimeSpan Position { get; set; }
    TimeSpan Duration { get; }
    float Volume { get; set; }
    bool IsShuffle { get; set; }
    RepeatMode RepeatMode { get; set; }
    IReadOnlyList<Track> Queue { get; }

    // Events
    event EventHandler<PlayerStateChangedEventArgs>? StateChanged;
    event EventHandler<PlaybackProgressEventArgs>? ProgressChanged;
    event EventHandler<Track>? TrackChanged;
    event EventHandler? QueueChanged;

    // Playback Control Methods
    Task PlayAsync(Track track);
    Task PlayAsync();
    Task PauseAsync();
    Task StopAsync();
    Task NextAsync();
    Task PreviousAsync();
    Task SeekAsync(TimeSpan position);

    // Queue Management Methods
    Task SetQueueAsync(IEnumerable<Track> tracks, int startIndex = 0);
    Task AddToQueueAsync(Track track);
    Task AddToQueueAsync(IEnumerable<Track> tracks);
    Task InsertInQueueAsync(int index, Track track);
    Task RemoveFromQueueAsync(int index);
    Task ClearQueueAsync();
    Task ShuffleQueueAsync();

    // Playlist Management Methods
    Task LoadPlaylistAsync(Playlist playlist, int startIndex = 0);
    Playlist? CurrentPlaylist { get; }
    Task SaveQueueToPlaylistAsync(Playlist playlist);
}

