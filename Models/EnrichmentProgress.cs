namespace MusicPlayer.Models;

public class EnrichmentProgress
{
    public int TotalTracks { get; set; }
    public int ProcessedTracks { get; set; }
    public int SuccessfulTracks { get; set; }
    public int FailedTracks { get; set; }
    public string? CurrentTrackTitle { get; set; }
    public string? CurrentOperation { get; set; }
    public bool IsComplete { get; set; }
    public string? ErrorMessage { get; set; }
}

