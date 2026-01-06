namespace MusicPlayer.Models;

public class PlaylistTrack
{
    public int PlaylistId { get; set; }
    public int TrackId { get; set; }
    public int Position { get; set; }
    public DateTime DateAdded { get; set; }
}

