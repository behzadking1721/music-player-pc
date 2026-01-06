namespace MusicPlayer.Models;

public class ApiCache
{
    public int Id { get; set; }
    public string CacheKey { get; set; } = string.Empty;
    public string CacheType { get; set; } = string.Empty; // "MusicBrainz", "CoverArt", "Lyrics"
    public string JsonData { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime DateCreated { get; set; }
}

