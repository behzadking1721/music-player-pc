using MusicPlayer.Models;

namespace MusicPlayer.Services;

public interface IMusicLibraryService
{
    // Initialization
    Task InitializeAsync(string databasePath);
    Task<bool> IsDatabaseInitializedAsync();

    // Track Operations
    Task<int> AddTrackAsync(Track track);
    Task<bool> UpdateTrackAsync(Track track);
    Task<bool> DeleteTrackAsync(int trackId);
    Task<Track?> GetTrackByIdAsync(int trackId);
    Task<Track?> GetTrackByPathAsync(string filePath);
    Task<IEnumerable<Track>> GetAllTracksAsync();
    Task<IEnumerable<Track>> GetTracksByAlbumAsync(int albumId);
    Task<IEnumerable<Track>> GetTracksByArtistAsync(int artistId);

    // Album Operations
    Task<int> AddAlbumAsync(Album album);
    Task<bool> UpdateAlbumAsync(Album album);
    Task<Album?> GetAlbumByIdAsync(int albumId);
    Task<Album?> GetOrCreateAlbumAsync(string title, int? artistId, int? year);
    Task<IEnumerable<Album>> GetAllAlbumsAsync();
    Task<IEnumerable<Album>> GetAlbumsByArtistAsync(int artistId);

    // Artist Operations
    Task<int> AddArtistAsync(Artist artist);
    Task<bool> UpdateArtistAsync(Artist artist);
    Task<Artist?> GetArtistByIdAsync(int artistId);
    Task<Artist?> GetOrCreateArtistAsync(string name);
    Task<IEnumerable<Artist>> GetAllArtistsAsync();

    // Playlist Operations
    Task<int> CreatePlaylistAsync(Playlist playlist);
    Task<bool> UpdatePlaylistAsync(Playlist playlist);
    Task<bool> DeletePlaylistAsync(int playlistId);
    Task<Playlist?> GetPlaylistByIdAsync(int playlistId);
    Task<IEnumerable<Playlist>> GetAllPlaylistsAsync();
    Task<bool> AddTrackToPlaylistAsync(int playlistId, int trackId, int position);
    Task<bool> RemoveTrackFromPlaylistAsync(int playlistId, int trackId);
    Task<bool> ReorderPlaylistTracksAsync(int playlistId, Dictionary<int, int> trackPositions);
    Task<IEnumerable<Track>> GetPlaylistTracksAsync(int playlistId);

    // Search Operations (FTS5)
    Task<IEnumerable<Track>> SearchTracksAsync(string query, int limit = 100);
    Task<IEnumerable<Album>> SearchAlbumsAsync(string query, int limit = 100);
    Task<IEnumerable<Artist>> SearchArtistsAsync(string query, int limit = 100);

    // Batch Operations
    Task<int> AddTracksAsync(IEnumerable<Track> tracks, IProgress<int>? progress = null);
    Task<bool> DeleteTracksAsync(IEnumerable<int> trackIds);
    Task RebuildFtsIndexAsync(IProgress<int>? progress = null);

    // API Cache Operations
    Task<string?> GetCachedApiResultAsync(string cacheKey);
    Task SetCachedApiResultAsync(string cacheKey, string cacheType, string jsonData, TimeSpan expiresIn);
    Task ClearExpiredCacheAsync();

    // Statistics
    Task<int> GetTotalTracksCountAsync();
    Task<int> GetTotalAlbumsCountAsync();
    Task<int> GetTotalArtistsCountAsync();
    Task<TimeSpan> GetTotalDurationAsync();
    Task<long> GetTotalFileSizeAsync();
}

