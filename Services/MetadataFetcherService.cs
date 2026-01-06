using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MusicPlayer.Helpers;
using MusicPlayer.Models;
using NAudio.Wave;
using Polly;
using Polly.Retry;

namespace MusicPlayer.Services;

public class MetadataFetcherService : IMetadataFetcherService
{
    private readonly IMusicLibraryService _musicLibraryService;
    private readonly ICoverArtService _coverArtService;
    private readonly ILyricsService _lyricsService;
    private readonly ILogger<MetadataFetcherService>? _logger;
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _rateLimiter;
    private readonly AsyncRetryPolicy _retryPolicy;

    public MetadataFetcherService(IMusicLibraryService musicLibraryService, ICoverArtService coverArtService, ILyricsService lyricsService, ILogger<MetadataFetcherService>? logger = null)
    {
        _musicLibraryService = musicLibraryService;
        _coverArtService = coverArtService;
        _lyricsService = lyricsService;
        _logger = logger;

        // Configure HttpClient with User-Agent
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "MusicPlayer/1.0.0 (https://github.com/yourrepo)");

        // Rate limiter: 1 request per second
        _rateLimiter = new SemaphoreSlim(1, 1);

        // Retry policy with exponential backoff: 3 attempts, 2^attempt seconds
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

        // Configure AcoustID API Key
        var apiKey = ConfigurationHelper.GetAcoustIdApiKey();
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            try
            {
                AcoustID.Configuration.ClientKey = apiKey;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Failed to set AcoustID API key");
            }
        }
        else
        {
            _logger?.LogWarning("AcoustID API key not configured");
        }
    }

    public async Task<string?> GenerateFingerprintAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                _logger?.LogWarning("Invalid file path: {FilePath}", filePath);
                return null;
            }

            return await Task.Run(() =>
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    // Read audio file with NAudio
                    using var audioFileReader = new AudioFileReader(filePath);
                    
                    var inputSampleRate = audioFileReader.WaveFormat.SampleRate;
                    var inputChannels = audioFileReader.WaveFormat.Channels;
                    var targetSampleRate = 11025;
                    var targetChannels = 1; // Mono
                    
                    // Setup resampler
                    var resampler = new WdlResampler.WdlResampler();
                    resampler.SetMode(true, 2, false);
                    resampler.SetRates(inputSampleRate, targetSampleRate);
                    
                    var samples = new List<short>();
                    var bufferSize = 4096;
                    var inputBuffer = new float[bufferSize * inputChannels];

                    int samplesRead;
                    while ((samplesRead = audioFileReader.Read(inputBuffer, 0, bufferSize * inputChannels)) > 0)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        // Downmix to mono
                        var monoBuffer = new float[samplesRead / inputChannels];
                        for (int i = 0; i < monoBuffer.Length; i++)
                        {
                            float sum = 0;
                            for (int ch = 0; ch < inputChannels; ch++)
                            {
                                sum += inputBuffer[i * inputChannels + ch];
                            }
                            monoBuffer[i] = sum / inputChannels;
                        }

                        // Resample to target sample rate
                        var resampledBuffer = new float[monoBuffer.Length * targetSampleRate / inputSampleRate + 1024];
                        var outputSamples = resampler.ResamplePrepare(monoBuffer.Length, 1, out var inNeeded, out var outAvailable);
                        resampler.ResampleOut(monoBuffer, monoBuffer.Length, resampledBuffer, outputSamples, 1);

                        // Convert to 16-bit PCM
                        for (int i = 0; i < outputSamples; i++)
                        {
                            var sample = (short)(Math.Max(-1.0f, Math.Min(1.0f, resampledBuffer[i])) * 32767.0f);
                            samples.Add(sample);
                        }
                    }

                    // Use AcoustID.NET Chromaprint
                    using var context = new AcoustID.Chromaprint.ChromaprintContext(AcoustID.Chromaprint.Algorithm.Default);
                    context.Start(targetSampleRate, targetChannels);
                    
                    var audioData = samples.ToArray();
                    context.Feed(audioData, audioData.Length);
                    context.Finish();

                    var fingerprint = context.GetFingerprint();
                    _logger?.LogInformation("Generated fingerprint for: {FilePath}", filePath);
                    return fingerprint;
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error generating fingerprint for: {FilePath}", filePath);
                    return null;
                }
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error generating fingerprint for: {FilePath}", filePath);
            return null;
        }
    }

    public async Task<AcoustIdResult?> LookupByFingerprintAsync(string fingerprint, int duration, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(fingerprint))
            {
                _logger?.LogWarning("Invalid fingerprint");
                return null;
            }

            var cacheKey = $"acoustid:{fingerprint}";
            
            // Check cache
            var cachedResult = await _musicLibraryService.GetCachedApiResultAsync(cacheKey);
            if (!string.IsNullOrWhiteSpace(cachedResult))
            {
                try
                {
                    var result = JsonSerializer.Deserialize<AcoustIdResult>(cachedResult);
                    _logger?.LogInformation("AcoustID lookup result retrieved from cache");
                    return result;
                }
                catch (JsonException ex)
                {
                    _logger?.LogWarning(ex, "Failed to deserialize cached AcoustID result");
                }
            }

            // Lookup using AcoustID.NET with recordings metadata
            var lookupService = new AcoustID.Web.LookupService();
            var response = await lookupService.LookupAsync(fingerprint, duration, 
                new[] { AcoustID.Web.LookupMetaData.Recordings, AcoustID.Web.LookupMetaData.ReleaseGroups }, 
                cancellationToken: cancellationToken);
            
            if (response == null || response.Results == null || response.Results.Count == 0)
            {
                _logger?.LogInformation("No AcoustID matches found for fingerprint");
                return null;
            }

            // Get best match with populated recordings
            var bestMatch = response.Results
                .Where(r => r.Recordings != null && r.Recordings.Count > 0)
                .OrderByDescending(r => r.Score)
                .FirstOrDefault();
            
            if (bestMatch == null || bestMatch.Recordings == null || bestMatch.Recordings.Count == 0)
            {
                _logger?.LogInformation("No AcoustID matches with recordings found");
                return null;
            }

            var result = new AcoustIdResult
            {
                Fingerprint = fingerprint,
                Duration = duration,
                RecordingIds = bestMatch.Recordings.Select(r => r.Id).Where(id => !string.IsNullOrWhiteSpace(id)).ToList(),
                Score = bestMatch.Score
            };

            // Cache result for 30 days
            var jsonData = JsonSerializer.Serialize(result);
            await _musicLibraryService.SetCachedApiResultAsync(cacheKey, "AcoustID", jsonData, TimeSpan.FromDays(30));

            _logger?.LogInformation("AcoustID lookup successful, score: {Score}", bestMatch.Score);
            return result;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error looking up fingerprint in AcoustID");
            return null;
        }
    }

    public async Task<MusicBrainzMetadata?> GetRecordingMetadataAsync(string recordingId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(recordingId))
            {
                _logger?.LogWarning("Invalid recording ID");
                return null;
            }

            var cacheKey = $"musicbrainz:recording:{recordingId}";
            
            // Check cache
            var cachedResult = await _musicLibraryService.GetCachedApiResultAsync(cacheKey);
            if (!string.IsNullOrWhiteSpace(cachedResult))
            {
                try
                {
                    var metadata = JsonSerializer.Deserialize<MusicBrainzMetadata>(cachedResult);
                    _logger?.LogInformation("MusicBrainz metadata retrieved from cache for: {RecordingId}", recordingId);
                    return metadata;
                }
                catch (JsonException ex)
                {
                    _logger?.LogWarning(ex, "Failed to deserialize cached MusicBrainz metadata");
                }
            }

            // Rate limiting: wait for semaphore
            await _rateLimiter.WaitAsync(cancellationToken);
            try
            {
                var url = $"https://musicbrainz.org/ws/2/recording/{recordingId}?inc=artists+releases+release-groups+genres+media&fmt=json";
                
                // Use retry policy
                var response = await _retryPolicy.ExecuteAsync(async () =>
                {
                    var httpResponse = await _httpClient.GetAsync(url, cancellationToken);
                    httpResponse.EnsureSuccessStatusCode();
                    return await httpResponse.Content.ReadFromJsonAsync<MusicBrainzRecording>(cancellationToken: cancellationToken);
                });

                if (response == null)
                {
                    _logger?.LogWarning("MusicBrainz API returned null response for: {RecordingId}", recordingId);
                    return null;
                }

                // Convert to MusicBrainzMetadata
                var metadata = new MusicBrainzMetadata
                {
                    RecordingId = response.Id,
                    Title = response.Title,
                    Duration = response.Length
                };

                // Extract artist
                if (response.ArtistCredit != null && response.ArtistCredit.Count > 0)
                {
                    var artist = response.ArtistCredit[0].Artist;
                    if (artist != null)
                    {
                        metadata.ArtistId = artist.Id;
                        metadata.ArtistName = artist.Name;
                    }
                }

                // Extract release info and track number
                if (response.Releases != null && response.Releases.Count > 0)
                {
                    var release = response.Releases[0];
                    metadata.ReleaseId = release.Id;
                    metadata.AlbumTitle = release.Title;
                    metadata.ReleaseDate = release.Date;

                    // Fetch detailed release info for track position if not available
                    if (release.Media == null || !release.Media.Any(m => m.Track?.Any(t => t.Recording?.Id == recordingId) == true))
                    {
                        try
                        {
                            var releaseUrl = $"https://musicbrainz.org/ws/2/release/{release.Id}?inc=recordings+media&fmt=json";
                            var releaseResponse = await _httpClient.GetFromJsonAsync<MusicBrainzRelease>(releaseUrl, cancellationToken);
                            if (releaseResponse?.Media != null)
                            {
                                foreach (var medium in releaseResponse.Media)
                                {
                                    var track = medium.Track?.FirstOrDefault(t => t.Recording?.Id == recordingId);
                                    if (track != null)
                                    {
                                        metadata.TrackNumber = track.Position;
                                        break;
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogWarning(ex, "Failed to fetch detailed release info for track number");
                        }
                    }
                    else
                    {
                        // Extract track number from existing media data
                        foreach (var medium in release.Media)
                        {
                            var track = medium.Track?.FirstOrDefault(t => t.Recording?.Id == recordingId);
                            if (track != null)
                            {
                                metadata.TrackNumber = track.Position;
                                break;
                            }
                        }
                    }
                }

                // Extract genres
                if (response.Genres != null)
                {
                    metadata.Genres = response.Genres
                        .Where(g => !string.IsNullOrWhiteSpace(g.Name))
                        .Select(g => g.Name!)
                        .ToList();
                }

                // Cache result for 90 days
                var jsonData = JsonSerializer.Serialize(metadata);
                await _musicLibraryService.SetCachedApiResultAsync(cacheKey, "MusicBrainz", jsonData, TimeSpan.FromDays(90));

                // Rate limit: wait 1 second
                await Task.Delay(1000, cancellationToken);

                _logger?.LogInformation("MusicBrainz metadata retrieved for: {RecordingId}", recordingId);
                return metadata;
            }
            finally
            {
                _rateLimiter.Release();
            }
        }
        catch (HttpRequestException ex)
        {
            _logger?.LogError(ex, "HTTP error retrieving MusicBrainz metadata for: {RecordingId}", recordingId);
            return null;
        }
        catch (TaskCanceledException ex)
        {
            _logger?.LogWarning(ex, "Request cancelled for MusicBrainz metadata: {RecordingId}", recordingId);
            return null;
        }
        catch (JsonException ex)
        {
            _logger?.LogError(ex, "JSON deserialization error for MusicBrainz metadata: {RecordingId}", recordingId);
            return null;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error retrieving MusicBrainz metadata for: {RecordingId}", recordingId);
            return null;
        }
    }

    public async Task<string?> GetCoverArtUrlAsync(string releaseId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(releaseId))
            {
                _logger?.LogWarning("Invalid release ID");
                return null;
            }

            var cacheKey = $"coverart:{releaseId}";
            
            // Check cache
            var cachedResult = await _musicLibraryService.GetCachedApiResultAsync(cacheKey);
            if (!string.IsNullOrWhiteSpace(cachedResult))
            {
                try
                {
                    var cachedData = JsonSerializer.Deserialize<JsonElement>(cachedResult);
                    if (cachedData.TryGetProperty("url", out var urlElement))
                    {
                        var url = urlElement.GetString();
                        _logger?.LogInformation("Cover art URL retrieved from cache for: {ReleaseId}", releaseId);
                        return url;
                    }
                }
                catch (JsonException ex)
                {
                    _logger?.LogWarning(ex, "Failed to deserialize cached cover art URL");
                }
            }

            var url = $"https://coverartarchive.org/release/{releaseId}";
            
            // Use retry policy
            var response = await _retryPolicy.ExecuteAsync(async () =>
            {
                var httpResponse = await _httpClient.GetAsync(url, cancellationToken);
                httpResponse.EnsureSuccessStatusCode();
                return await httpResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
            });

            if (response.ValueKind != JsonValueKind.Object)
            {
                _logger?.LogWarning("Cover Art Archive API returned invalid response for: {ReleaseId}", releaseId);
                return null;
            }

            // Extract cover art URL
            string? coverArtUrl = null;
            if (response.TryGetProperty("images", out var imagesElement) && imagesElement.ValueKind == JsonValueKind.Array)
            {
                var images = imagesElement.EnumerateArray();
                var firstImage = images.FirstOrDefault();
                if (firstImage.ValueKind == JsonValueKind.Object)
                {
                    // Try thumbnails.large first
                    if (firstImage.TryGetProperty("thumbnails", out var thumbnails) && 
                        thumbnails.TryGetProperty("large", out var largeThumbnail))
                    {
                        coverArtUrl = largeThumbnail.GetString();
                    }
                    // Fallback to image property
                    else if (firstImage.TryGetProperty("image", out var imageProp))
                    {
                        coverArtUrl = imageProp.GetString();
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(coverArtUrl))
            {
                _logger?.LogInformation("No cover art found for release: {ReleaseId}", releaseId);
                return null;
            }

            // Cache URL for 365 days
            var cacheData = JsonSerializer.Serialize(new { url = coverArtUrl });
            await _musicLibraryService.SetCachedApiResultAsync(cacheKey, "CoverArt", cacheData, TimeSpan.FromDays(365));

            _logger?.LogInformation("Cover art URL retrieved for: {ReleaseId}", releaseId);
            return coverArtUrl;
        }
        catch (HttpRequestException ex)
        {
            _logger?.LogError(ex, "HTTP error retrieving cover art for: {ReleaseId}", releaseId);
            return null;
        }
        catch (TaskCanceledException ex)
        {
            _logger?.LogWarning(ex, "Request cancelled for cover art: {ReleaseId}", releaseId);
            return null;
        }
        catch (JsonException ex)
        {
            _logger?.LogError(ex, "JSON deserialization error for cover art: {ReleaseId}", releaseId);
            return null;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error retrieving cover art for: {ReleaseId}", releaseId);
            return null;
        }
    }

    public async Task<MusicBrainzMetadata?> EnrichTrackMetadataAsync(Track track, CancellationToken cancellationToken = default)
    {
        try
        {
            if (track == null || string.IsNullOrWhiteSpace(track.FilePath))
            {
                _logger?.LogWarning("Invalid track for enrichment");
                return null;
            }

            // Generate fingerprint
            var fingerprint = await GenerateFingerprintAsync(track.FilePath, cancellationToken);
            if (string.IsNullOrWhiteSpace(fingerprint))
            {
                _logger?.LogWarning("Failed to generate fingerprint for: {FilePath}", track.FilePath);
                return null;
            }

            var duration = (int)track.Duration.TotalSeconds;

            // Lookup by fingerprint
            var acoustIdResult = await LookupByFingerprintAsync(fingerprint, duration, cancellationToken);
            if (acoustIdResult == null || acoustIdResult.RecordingIds == null || acoustIdResult.RecordingIds.Count == 0)
            {
                _logger?.LogInformation("No AcoustID matches found for track: {FilePath}", track.FilePath);
                return null;
            }

            // Get metadata for first recording ID
            var recordingId = acoustIdResult.RecordingIds[0];
            var metadata = await GetRecordingMetadataAsync(recordingId, cancellationToken);
            if (metadata == null)
            {
                _logger?.LogWarning("Failed to retrieve MusicBrainz metadata for recording: {RecordingId}", recordingId);
                return null;
            }

            // Get cover art URL if release ID is available
            if (!string.IsNullOrWhiteSpace(metadata.ReleaseId))
            {
                var coverArtUrl = await GetCoverArtUrlAsync(metadata.ReleaseId, cancellationToken);
                if (!string.IsNullOrWhiteSpace(coverArtUrl))
                {
                    var coverArtPath = await _coverArtService.DownloadAndCacheCoverArtAsync(coverArtUrl, metadata.ReleaseId, cancellationToken);
                    if (!string.IsNullOrWhiteSpace(coverArtPath))
                    {
                        track.CoverArtPath = coverArtPath;
                    }
                }
            }

            // Get lyrics if artist and title are available
            if (!string.IsNullOrWhiteSpace(metadata.ArtistName) && !string.IsNullOrWhiteSpace(metadata.Title))
            {
                var lyrics = await _lyricsService.FetchLyricsAsync(metadata.ArtistName, metadata.Title, (int)track.Duration.TotalSeconds, cancellationToken);
                if (lyrics?.IsAvailable == true)
                {
                    await _lyricsService.SaveLyricsToTrackAsync(track.Id, lyrics);
                    track.PlainLyrics = lyrics.PlainLyrics;
                    track.SyncedLyrics = lyrics.SyncedLyrics;
                    track.LyricsSource = lyrics.Source;
                    track.LyricsLastUpdated = DateTime.UtcNow;
                }
            }

            // Update track metadata
            if (!string.IsNullOrWhiteSpace(metadata.Title))
            {
                track.Title = metadata.Title;
            }

            if (!string.IsNullOrWhiteSpace(metadata.ArtistName))
            {
                // Get or create artist
                var artist = await _musicLibraryService.GetOrCreateArtistAsync(metadata.ArtistName);
                if (artist != null)
                {
                    track.ArtistId = artist.Id;
                }
            }

            if (!string.IsNullOrWhiteSpace(metadata.AlbumTitle) && !string.IsNullOrWhiteSpace(metadata.ArtistName))
            {
                // Get or create album
                var artist = await _musicLibraryService.GetOrCreateArtistAsync(metadata.ArtistName);
                var album = await _musicLibraryService.GetOrCreateAlbumAsync(
                    metadata.AlbumTitle,
                    artist?.Id,
                    !string.IsNullOrWhiteSpace(metadata.ReleaseDate) && int.TryParse(metadata.ReleaseDate.Substring(0, 4), out var year) ? year : null);
                if (album != null)
                {
                    track.AlbumId = album.Id;
                }
            }

            if (!string.IsNullOrWhiteSpace(metadata.ReleaseDate) && metadata.ReleaseDate.Length >= 4 && int.TryParse(metadata.ReleaseDate.Substring(0, 4), out var releaseYear))
            {
                track.Year = releaseYear;
            }

            if (metadata.Genres != null && metadata.Genres.Count > 0)
            {
                track.Genre = string.Join(", ", metadata.Genres);
            }

            if (metadata.TrackNumber != null)
            {
                track.TrackNumber = metadata.TrackNumber;
            }

            _logger?.LogInformation("Track metadata enriched successfully: {FilePath}", track.FilePath);
            return metadata;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error enriching track metadata: {FilePath}", track.FilePath);
            return null;
        }
    }

    public async Task<int> EnrichTracksAsync(IEnumerable<Track> tracks, IProgress<EnrichmentProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var trackList = tracks.ToList();
        var total = trackList.Count;
        var successful = 0;
        var failed = 0;

        try
        {
            for (int i = 0; i < trackList.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var track = trackList[i];
                var progressInfo = new EnrichmentProgress
                {
                    TotalTracks = total,
                    ProcessedTracks = i,
                    SuccessfulTracks = successful,
                    FailedTracks = failed,
                    CurrentTrackTitle = track.Title,
                    CurrentOperation = "Enriching metadata...",
                    IsComplete = false
                };

                progress?.Report(progressInfo);

                try
                {
                    var metadata = await EnrichTrackMetadataAsync(track, cancellationToken);
                    if (metadata != null)
                    {
                        // Update track in database
                        await _musicLibraryService.UpdateTrackAsync(track);
                        successful++;
                    }
                    else
                    {
                        failed++;
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error enriching track: {FilePath}", track.FilePath);
                    failed++;
                    
                    var errorProgress = new EnrichmentProgress
                    {
                        TotalTracks = total,
                        ProcessedTracks = i + 1,
                        SuccessfulTracks = successful,
                        FailedTracks = failed,
                        CurrentTrackTitle = track.Title,
                        CurrentOperation = "Error occurred",
                        IsComplete = false,
                        ErrorMessage = ex.Message
                    };
                    progress?.Report(errorProgress);
                }
            }

            var finalProgress = new EnrichmentProgress
            {
                TotalTracks = total,
                ProcessedTracks = total,
                SuccessfulTracks = successful,
                FailedTracks = failed,
                CurrentTrackTitle = null,
                CurrentOperation = "Complete",
                IsComplete = true
            };
            progress?.Report(finalProgress);

            _logger?.LogInformation("Enrichment completed: {Successful} successful, {Failed} failed out of {Total}", successful, failed, total);
            return successful;
        }
        catch (OperationCanceledException)
        {
            _logger?.LogInformation("Enrichment cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during batch enrichment");
            throw;
        }
    }
}

