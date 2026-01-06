namespace MusicPlayer.Models;

public class PlayerStateChangedEventArgs : EventArgs
{
    public PlaybackState OldState { get; }
    public PlaybackState NewState { get; }
    public Track? CurrentTrack { get; }

    public PlayerStateChangedEventArgs(PlaybackState oldState, PlaybackState newState, Track? currentTrack)
    {
        OldState = oldState;
        NewState = newState;
        CurrentTrack = currentTrack;
    }
}

