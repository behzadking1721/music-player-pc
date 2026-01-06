namespace MusicPlayer.Models;

public class LyricsResult
{
    public string? PlainLyrics { get; set; }
    public string? SyncedLyrics { get; set; }
    public string Source { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}