using MusicPlayer.Helpers;

namespace MusicPlayer.Services;

public interface ICoverArtService
{
    Task<string?> DownloadAndCacheCoverArtAsync(string coverArtUrl, string releaseId, CancellationToken cancellationToken = default);
    Task<string?> GetCachedCoverArtPathAsync(string releaseId, ThumbnailSize size = ThumbnailSize.Medium);
    Task<bool> CoverArtExistsAsync(string releaseId);
    Task<Dictionary<ThumbnailSize, string>> GetAllThumbnailPathsAsync(string releaseId);
    Task ClearCoverArtCacheAsync();
    Task<long> GetCacheSizeAsync();
}