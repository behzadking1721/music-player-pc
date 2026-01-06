namespace MusicPlayer.Models;

public class AcoustIdResult
{
    public string? Fingerprint { get; set; }
    public int Duration { get; set; }
    public List<string> RecordingIds { get; set; } = new();
    public double Score { get; set; }
}

public class AcoustIdMatch
{
    public double Score { get; set; }
    public string? Id { get; set; }
}

