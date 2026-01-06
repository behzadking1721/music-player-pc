namespace MusicPlayer.Models;

public class Album
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int? ArtistId { get; set; }
    public Artist? Artist { get; set; }
    public int? Year { get; set; }
    public string? CoverArtPath { get; set; }
    public string? Genre { get; set; }
    public DateTime? DateAdded { get; set; }
}

