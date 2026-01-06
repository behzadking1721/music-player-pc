namespace MusicPlayer.Models;

public class Artist
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Biography { get; set; }
    public string? CoverArtPath { get; set; }
    public DateTime? DateAdded { get; set; }
}

