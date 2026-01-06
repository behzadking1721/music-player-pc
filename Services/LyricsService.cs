using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using MusicPlayer.Models;
using Polly;
using Polly.Retry;

namespace MusicPlayer.Services;

public class LyricsService : ILyricsService
{
    private readonly IMusicLibraryService _musicLibraryService;
    private readonly ILogger<LyricsService>? _logger;
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _rateLimiter;
    private readonly AsyncRetryPolicy _retryPolicy;

    public LyricsService(IMusicLibraryService musicLibraryService, ILogger<LyricsService>? logger = null)
    {
        _musicLibraryService = musicLibraryService;
        _logger = logger;
        
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "MusicPlayer/1.0.0");
        
        _rateLimiter = new SemaphoreSlim(1, 1);
        
        _retryPolicy = Policy
            .Handle<HttpRequestException>()
            .Handle<TaskCanceledException>()
            .WaitAndRetryAsync(
                3,
                retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (exception, timeSpan, retryCount, context) =>
                {
                    _logger?.LogWarning(exception, "Retry {RetryCount} after {TimeSpan} seconds", retryCount, timeSpan.TotalSeconds);
                });
    }

    public async Task<LyricsResult?> FetchLyricsAsync(string artist, string title, int durationSeconds, CancellationToken cancellationToken = default)
    {
        try
        {
            await _rateLimiter.WaitAsync(cancellationToken);
            
            try
            {
                // Try Musixmatch API (unofficial)
                var result = await TryMusixmatchAsync(artist, title, cancellationToken);
                if (result?.IsAvailable == true)
                {
                    return result;
                }

                // Try LRC Library
                result = await TryLrcLibraryAsync(artist, title, durationSeconds, cancellationToken);
                if (result?.IsAvailable == true)
                {
                    return result;
                }

                return new LyricsResult { IsAvailable = false, Source = "None" };
            }
            finally
            {
                _rateLimiter.Release();
                await Task.Delay(1000, cancellationToken); // Rate limiting
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error fetching lyrics for {Artist} - {Title}", artist, title);
            return null;
        }
    }

    private async Task<LyricsResult?> TryMusixmatchAsync(string artist, string title, CancellationToken cancellationToken)
    {
        try
        {
            var query = Uri.EscapeDataString($"{artist} {title}");
            var url = $"https://api.musixmatch.com/ws/1.1/matcher.lyrics.get?format=json&callback=callback&q_track={Uri.EscapeDataString(title)}&q_artist={Uri.EscapeDataString(artist)}";
            
            var response = await _retryPolicy.ExecuteAsync(async () =>
            {
                var httpResponse = await _httpClient.GetAsync(url, cancellationToken);
                return await httpResponse.Content.ReadAsStringAsync(cancellationToken);
            });

            // Parse response (simplified - would need proper API key for full implementation)
            if (response.Contains("lyrics_body"))
            {
                return new LyricsResult
                {
                    PlainLyrics = "Lyrics found but API key required for full access",
                    Source = "Musixmatch",
                    IsAvailable = false
                };
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Musixmatch API failed for {Artist} - {Title}", artist, title);
        }
        
        return null;
    }

    private async Task<LyricsResult?> TryLrcLibraryAsync(string artist, string title, int durationSeconds, CancellationToken cancellationToken)
    {
        try
        {
            var url = $"https://lrclib.net/api/get?artist_name={Uri.EscapeDataString(artist)}&track_name={Uri.EscapeDataString(title)}&duration={durationSeconds}";
            
            var response = await _retryPolicy.ExecuteAsync(async () =>
            {
                var httpResponse = await _httpClient.GetAsync(url, cancellationToken);
                httpResponse.EnsureSuccessStatusCode();
                return await httpResponse.Content.ReadAsStringAsync(cancellationToken);
            });

            var jsonDoc = JsonDocument.Parse(response);
            var root = jsonDoc.RootElement;
            
            var plainLyrics = root.TryGetProperty("plainLyrics", out var plain) ? plain.GetString() : null;
            var syncedLyrics = root.TryGetProperty("syncedLyrics", out var synced) ? synced.GetString() : null;
            
            if (!string.IsNullOrEmpty(plainLyrics) || !string.IsNullOrEmpty(syncedLyrics))
            {
                return new LyricsResult
                {
                    PlainLyrics = plainLyrics,
                    SyncedLyrics = syncedLyrics,
                    Source = "LRCLib",
                    IsAvailable = true
                };
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "LRCLib API failed for {Artist} - {Title}", artist, title);
        }
        
        return null;
    }

    public async Task<LyricsResult?> GetCachedLyricsAsync(int trackId)
    {
        try
        {
            var track = await _musicLibraryService.GetTrackByIdAsync(trackId);
            if (track == null)
                return null;

            if (string.IsNullOrEmpty(track.PlainLyrics) && string.IsNullOrEmpty(track.SyncedLyrics))
                return null;

            return new LyricsResult
            {
                PlainLyrics = track.PlainLyrics,
                SyncedLyrics = track.SyncedLyrics,
                Source = track.LyricsSource ?? "Unknown",
                IsAvailable = true
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting cached lyrics for track {TrackId}", trackId);
            return null;
        }
    }

    public async Task SaveLyricsToTrackAsync(int trackId, LyricsResult lyrics)
    {
        try
        {
            var track = await _musicLibraryService.GetTrackByIdAsync(trackId);
            if (track == null)
                return;

            track.PlainLyrics = lyrics.PlainLyrics;
            track.SyncedLyrics = lyrics.SyncedLyrics;
            track.LyricsSource = lyrics.Source;
            track.LyricsLastUpdated = DateTime.UtcNow;

            await _musicLibraryService.UpdateTrackAsync(track);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error saving lyrics for track {TrackId}", trackId);
        }
    }

    public async Task<List<LrcLine>> ParseLrcLyricsAsync(string lrcContent)
    {
        await Task.CompletedTask;
        
        var lines = new List<LrcLine>();
        if (string.IsNullOrEmpty(lrcContent))
            return lines;

        var regex = new Regex(@"\[(\d{2}):(\d{2})\.(\d{2})\](.+)", RegexOptions.Compiled);
        
        foreach (var line in lrcContent.Split('\n'))
        {
            var match = regex.Match(line.Trim());
            if (match.Success)
            {
                var minutes = int.Parse(match.Groups[1].Value);
                var seconds = int.Parse(match.Groups[2].Value);
                var centiseconds = int.Parse(match.Groups[3].Value);
                var text = match.Groups[4].Value.Trim();
                
                var timestamp = new TimeSpan(0, 0, minutes, seconds, centiseconds * 10);
                lines.Add(new LrcLine { Timestamp = timestamp, Text = text });
            }
        }
        
        // Ensure sorted by timestamp for binary search
        return lines.OrderBy(l => l.Timestamp).ToList();
    }

    public async Task<LrcLine?> GetCurrentLrcLineAsync(List<LrcLine> lrcLines, TimeSpan currentPosition)
    {
        await Task.CompletedTask;
        
        if (lrcLines == null || lrcLines.Count == 0)
            return null;

        // Binary search for optimal O(log n) performance
        int left = 0, right = lrcLines.Count - 1;
        int result = -1;
        
        while (left <= right)
        {
            int mid = (left + right) / 2;
            if (lrcLines[mid].Timestamp <= currentPosition)
            {
                result = mid;
                left = mid + 1;
            }
            else
            {
                right = mid - 1;
            }
        }
        
        return result >= 0 ? lrcLines[result] : null;
    }
}