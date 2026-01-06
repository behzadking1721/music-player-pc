using MusicPlayer.Models;

namespace MusicPlayer.Services;

public interface ILyricsService
{
    Task<LyricsResult?> FetchLyricsAsync(string artist, string title, int durationSeconds, CancellationToken cancellationToken = default);
    Task<LyricsResult?> GetCachedLyricsAsync(int trackId);
    Task SaveLyricsToTrackAsync(int trackId, LyricsResult lyrics);
    Task<List<LrcLine>> ParseLrcLyricsAsync(string lrcContent);
    Task<LrcLine?> GetCurrentLrcLineAsync(List<LrcLine> lrcLines, TimeSpan currentPosition);
}