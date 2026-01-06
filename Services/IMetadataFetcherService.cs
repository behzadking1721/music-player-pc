using MusicPlayer.Models;

namespace MusicPlayer.Services;

public interface IMetadataFetcherService
{
    Task<string?> GenerateFingerprintAsync(string filePath, CancellationToken cancellationToken = default);
    Task<AcoustIdResult?> LookupByFingerprintAsync(string fingerprint, int duration, CancellationToken cancellationToken = default);
    Task<MusicBrainzMetadata?> GetRecordingMetadataAsync(string recordingId, CancellationToken cancellationToken = default);
    Task<MusicBrainzMetadata?> EnrichTrackMetadataAsync(Track track, CancellationToken cancellationToken = default);
    Task<int> EnrichTracksAsync(IEnumerable<Track> tracks, IProgress<EnrichmentProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<string?> GetCoverArtUrlAsync(string releaseId, CancellationToken cancellationToken = default);
}

