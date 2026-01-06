using Microsoft.Extensions.Logging;
using MusicPlayer.Helpers;
using Windows.Storage;

namespace MusicPlayer.Services;

public class CoverArtService : ICoverArtService
{
    private readonly IMusicLibraryService _musicLibraryService;
    private readonly ILogger<CoverArtService>? _logger;
    private readonly HttpClient _httpClient;
    private readonly string _cacheFolder;

    public CoverArtService(IMusicLibraryService musicLibraryService, ILogger<CoverArtService>? logger = null)
    {
        _musicLibraryService = musicLibraryService;
        _logger = logger;
        _httpClient = new HttpClient();
        _cacheFolder = Path.Combine(ApplicationData.Current.LocalFolder.Path, "CoverArtCache");
        Directory.CreateDirectory(_cacheFolder);
    }

    public async Task<string?> DownloadAndCacheCoverArtAsync(string coverArtUrl, string releaseId, CancellationToken cancellationToken = default)
    {
        try
        {
            var originalPath = Path.Combine(_cacheFolder, $"{releaseId}_original.jpg");
            
            if (File.Exists(originalPath))
            {
                return await GetCachedCoverArtPathAsync(releaseId, ThumbnailSize.Medium);
            }

            var response = await _httpClient.GetAsync(coverArtUrl, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var imageBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            await File.WriteAllBytesAsync(originalPath, imageBytes, cancellationToken);
            
            var basePath = Path.Combine(_cacheFolder, releaseId);
            await ImageHelper.GenerateAllThumbnailsAsync(originalPath, basePath);
            
            return Path.Combine(_cacheFolder, $"{releaseId}_{(int)ThumbnailSize.Medium}.jpg");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to download cover art for release: {ReleaseId}", releaseId);
            return null;
        }
    }

    public async Task<string?> GetCachedCoverArtPathAsync(string releaseId, ThumbnailSize size = ThumbnailSize.Medium)
    {
        await Task.CompletedTask;
        var fileName = size == ThumbnailSize.Original 
            ? $"{releaseId}_original.jpg" 
            : $"{releaseId}_{(int)size}.jpg";
        var path = Path.Combine(_cacheFolder, fileName);
        return File.Exists(path) ? path : null;
    }

    public async Task<bool> CoverArtExistsAsync(string releaseId)
    {
        await Task.CompletedTask;
        var originalPath = Path.Combine(_cacheFolder, $"{releaseId}_original.jpg");
        return File.Exists(originalPath);
    }

    public async Task<Dictionary<ThumbnailSize, string>> GetAllThumbnailPathsAsync(string releaseId)
    {
        await Task.CompletedTask;
        var results = new Dictionary<ThumbnailSize, string>();
        var sizes = new[] { ThumbnailSize.Small, ThumbnailSize.Medium, ThumbnailSize.Large, ThumbnailSize.Original };
        
        foreach (var size in sizes)
        {
            var path = await GetCachedCoverArtPathAsync(releaseId, size);
            if (path != null)
            {
                results[size] = path;
            }
        }
        
        return results;
    }

    public async Task ClearCoverArtCacheAsync()
    {
        await Task.Run(() =>
        {
            if (Directory.Exists(_cacheFolder))
            {
                Directory.Delete(_cacheFolder, true);
                Directory.CreateDirectory(_cacheFolder);
            }
        });
    }

    public async Task<long> GetCacheSizeAsync()
    {
        return await Task.Run(() =>
        {
            if (!Directory.Exists(_cacheFolder))
                return 0L;
                
            return Directory.GetFiles(_cacheFolder, "*", SearchOption.AllDirectories)
                .Sum(file => new FileInfo(file).Length);
        });
    }
}