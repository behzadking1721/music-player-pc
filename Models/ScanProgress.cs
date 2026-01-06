namespace MusicPlayer.Models;

public class ScanProgress
{
    public int TotalFiles { get; set; }
    public int ProcessedFiles { get; set; }
    public int CurrentFileIndex { get; set; }
    public string? CurrentFilePath { get; set; }
    public bool IsComplete { get; set; }
    public string? ErrorMessage { get; set; }
    
    public double ProgressPercentage => TotalFiles > 0 
        ? (double)ProcessedFiles / TotalFiles * 100 
        : 0;
}

