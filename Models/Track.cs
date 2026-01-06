namespace MusicPlayer.Models;

public class Track
{
    public int Id { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int? ArtistId { get; set; }
    public Artist? Artist { get; set; }
    public int? AlbumId { get; set; }
    public Album? Album { get; set; }
    public TimeSpan Duration { get; set; }
    public int? TrackNumber { get; set; }
    public int? Year { get; set; }
    public string? Genre { get; set; }
    public int? Bitrate { get; set; }
    public int? SampleRate { get; set; }
    public string? CoverArtPath { get; set; }
    public string? PlainLyrics { get; set; }
    public string? SyncedLyrics { get; set; }
    public string? LyricsSource { get; set; }
    public DateTime? LyricsLastUpdated { get; set; }
    public DateTime? DateAdded { get; set; }
    public long FileSize { get; set; }
}

