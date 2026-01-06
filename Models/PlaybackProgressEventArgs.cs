namespace MusicPlayer.Models;

public class PlaybackProgressEventArgs : EventArgs
{
    public TimeSpan Position { get; }
    public TimeSpan Duration { get; }
    public double ProgressPercentage { get; }

    public PlaybackProgressEventArgs(TimeSpan position, TimeSpan duration)
    {
        Position = position;
        Duration = duration;
        ProgressPercentage = duration.TotalSeconds > 0 
            ? (position.TotalSeconds / duration.TotalSeconds) * 100.0 
            : 0.0;
    }
}

