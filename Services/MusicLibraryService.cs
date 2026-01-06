using System.Data;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using MusicPlayer.Helpers;
using MusicPlayer.Models;
using MusicPlayer.Services.Database;

namespace MusicPlayer.Services;

public class MusicLibraryService : IMusicLibraryService
{
    private readonly ILogger<MusicLibraryService>? _logger;
    private readonly DatabaseSchema _schema;
    private string? _databasePath;
    private bool _isInitialized;

    public MusicLibraryService(ILogger<MusicLibraryService>? logger = null)
    {
        _logger = logger;
        _schema = new DatabaseSchema(logger);
    }

    private SqliteConnection GetConnection()
    {
        if (string.IsNullOrEmpty(_databasePath))
        {
            throw new InvalidOperationException("Database not initialized. Call InitializeAsync first.");
        }

        return new SqliteConnection($"Data Source={_databasePath}");
    }

    public async Task InitializeAsync(string databasePath)
    {
        if (_isInitialized && _databasePath == databasePath)
        {
            return;
        }

        _databasePath = databasePath;
        
        // Ensure directory exists
        var directory = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var connection = GetConnection();
        await connection.OpenAsync();

        // Run migrations
        await _schema.MigrateToVersionAsync(connection, 2);

        _isInitialized = true;
        _logger?.LogInformation($"Database initialized at: {databasePath}");
    }

    public async Task<bool> IsDatabaseInitializedAsync()
    {
        if (!_isInitialized || string.IsNullOrEmpty(_databasePath))
        {
            return false;
        }

        return File.Exists(_databasePath);
    }

    // Track Operations
    public async Task<int> AddTrackAsync(Track track)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            INSERT INTO Tracks (FilePath, Title, ArtistId, AlbumId, Duration, TrackNumber, Year, Genre, Bitrate, SampleRate, CoverArtPath, PlainLyrics, SyncedLyrics, LyricsSource, LyricsLastUpdated, DateAdded, FileSize)
            VALUES (@FilePath, @Title, @ArtistId, @AlbumId, @Duration, @TrackNumber, @Year, @Genre, @Bitrate, @SampleRate, @CoverArtPath, @PlainLyrics, @SyncedLyrics, @LyricsSource, @LyricsLastUpdated, @DateAdded, @FileSize)";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@FilePath", track.FilePath);
        command.Parameters.AddWithValue("@Title", track.Title);
        command.Parameters.AddWithValue("@ArtistId", (object?)track.ArtistId ?? DBNull.Value);
        command.Parameters.AddWithValue("@AlbumId", (object?)track.AlbumId ?? DBNull.Value);
        command.Parameters.AddWithValue("@Duration", (int)track.Duration.TotalSeconds);
        command.Parameters.AddWithValue("@TrackNumber", (object?)track.TrackNumber ?? DBNull.Value);
        command.Parameters.AddWithValue("@Year", (object?)track.Year ?? DBNull.Value);
        command.Parameters.AddWithValue("@Genre", (object?)track.Genre ?? DBNull.Value);
        command.Parameters.AddWithValue("@Bitrate", (object?)track.Bitrate ?? DBNull.Value);
        command.Parameters.AddWithValue("@SampleRate", (object?)track.SampleRate ?? DBNull.Value);
        command.Parameters.AddWithValue("@CoverArtPath", (object?)track.CoverArtPath ?? DBNull.Value);
        command.Parameters.AddWithValue("@PlainLyrics", (object?)track.PlainLyrics ?? DBNull.Value);
        command.Parameters.AddWithValue("@SyncedLyrics", (object?)track.SyncedLyrics ?? DBNull.Value);
        command.Parameters.AddWithValue("@LyricsSource", (object?)track.LyricsSource ?? DBNull.Value);
        command.Parameters.AddWithValue("@LyricsLastUpdated", track.LyricsLastUpdated?.ToString("yyyy-MM-dd HH:mm:ss") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@DateAdded", track.DateAdded?.ToString("yyyy-MM-dd HH:mm:ss") ?? DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("@FileSize", track.FileSize);

        await command.ExecuteNonQueryAsync();
        return (int)connection.LastInsertRowId;
    }

    public async Task<bool> UpdateTrackAsync(Track track)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            UPDATE Tracks 
            SET FilePath = @FilePath, Title = @Title, ArtistId = @ArtistId, AlbumId = @AlbumId, 
                Duration = @Duration, TrackNumber = @TrackNumber, Year = @Year, Genre = @Genre, 
                Bitrate = @Bitrate, SampleRate = @SampleRate, CoverArtPath = @CoverArtPath, 
                PlainLyrics = @PlainLyrics, SyncedLyrics = @SyncedLyrics, LyricsSource = @LyricsSource, 
                LyricsLastUpdated = @LyricsLastUpdated, FileSize = @FileSize
            WHERE Id = @Id";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", track.Id);
        command.Parameters.AddWithValue("@FilePath", track.FilePath);
        command.Parameters.AddWithValue("@Title", track.Title);
        command.Parameters.AddWithValue("@ArtistId", (object?)track.ArtistId ?? DBNull.Value);
        command.Parameters.AddWithValue("@AlbumId", (object?)track.AlbumId ?? DBNull.Value);
        command.Parameters.AddWithValue("@Duration", (int)track.Duration.TotalSeconds);
        command.Parameters.AddWithValue("@TrackNumber", (object?)track.TrackNumber ?? DBNull.Value);
        command.Parameters.AddWithValue("@Year", (object?)track.Year ?? DBNull.Value);
        command.Parameters.AddWithValue("@Genre", (object?)track.Genre ?? DBNull.Value);
        command.Parameters.AddWithValue("@Bitrate", (object?)track.Bitrate ?? DBNull.Value);
        command.Parameters.AddWithValue("@SampleRate", (object?)track.SampleRate ?? DBNull.Value);
        command.Parameters.AddWithValue("@CoverArtPath", (object?)track.CoverArtPath ?? DBNull.Value);
        command.Parameters.AddWithValue("@PlainLyrics", (object?)track.PlainLyrics ?? DBNull.Value);
        command.Parameters.AddWithValue("@SyncedLyrics", (object?)track.SyncedLyrics ?? DBNull.Value);
        command.Parameters.AddWithValue("@LyricsSource", (object?)track.LyricsSource ?? DBNull.Value);
        command.Parameters.AddWithValue("@LyricsLastUpdated", track.LyricsLastUpdated?.ToString("yyyy-MM-dd HH:mm:ss") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@FileSize", track.FileSize);

        var rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<bool> DeleteTrackAsync(int trackId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "DELETE FROM Tracks WHERE Id = @Id";
        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", trackId);

        var rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<Track?> GetTrackByIdAsync(int trackId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT t.*, a.Name as ArtistName, al.Title as AlbumTitle
            FROM Tracks t
            LEFT JOIN Artists a ON t.ArtistId = a.Id
            LEFT JOIN Albums al ON t.AlbumId = al.Id
            WHERE t.Id = @Id";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", trackId);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapTrackFromReader(reader);
        }

        return null;
    }

    public async Task<Track?> GetTrackByPathAsync(string filePath)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT t.*, a.Name as ArtistName, al.Title as AlbumTitle
            FROM Tracks t
            LEFT JOIN Artists a ON t.ArtistId = a.Id
            LEFT JOIN Albums al ON t.AlbumId = al.Id
            WHERE t.FilePath = @FilePath";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@FilePath", filePath);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapTrackFromReader(reader);
        }

        return null;
    }

    public async Task<IEnumerable<Track>> GetAllTracksAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT t.*, a.Name as ArtistName, al.Title as AlbumTitle
            FROM Tracks t
            LEFT JOIN Artists a ON t.ArtistId = a.Id
            LEFT JOIN Albums al ON t.AlbumId = al.Id
            ORDER BY t.Title";

        using var command = new SqliteCommand(sql, connection);
        using var reader = await command.ExecuteReaderAsync();

        var tracks = new List<Track>();
        while (await reader.ReadAsync())
        {
            tracks.Add(MapTrackFromReader(reader));
        }

        return tracks;
    }

    public async Task<IEnumerable<Track>> GetTracksByAlbumAsync(int albumId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT t.*, a.Name as ArtistName, al.Title as AlbumTitle
            FROM Tracks t
            LEFT JOIN Artists a ON t.ArtistId = a.Id
            LEFT JOIN Albums al ON t.AlbumId = al.Id
            WHERE t.AlbumId = @AlbumId
            ORDER BY t.TrackNumber, t.Title";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@AlbumId", albumId);

        using var reader = await command.ExecuteReaderAsync();

        var tracks = new List<Track>();
        while (await reader.ReadAsync())
        {
            tracks.Add(MapTrackFromReader(reader));
        }

        return tracks;
    }

    public async Task<IEnumerable<Track>> GetTracksByArtistAsync(int artistId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT t.*, a.Name as ArtistName, al.Title as AlbumTitle
            FROM Tracks t
            LEFT JOIN Artists a ON t.ArtistId = a.Id
            LEFT JOIN Albums al ON t.AlbumId = al.Id
            WHERE t.ArtistId = @ArtistId
            ORDER BY al.Title, t.TrackNumber, t.Title";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@ArtistId", artistId);

        using var reader = await command.ExecuteReaderAsync();

        var tracks = new List<Track>();
        while (await reader.ReadAsync())
        {
            tracks.Add(MapTrackFromReader(reader));
        }

        return tracks;
    }

    // Album Operations
    public async Task<int> AddAlbumAsync(Album album)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            INSERT INTO Albums (Title, ArtistId, Year, CoverArtPath, Genre, DateAdded)
            VALUES (@Title, @ArtistId, @Year, @CoverArtPath, @Genre, @DateAdded)";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Title", album.Title);
        command.Parameters.AddWithValue("@ArtistId", (object?)album.ArtistId ?? DBNull.Value);
        command.Parameters.AddWithValue("@Year", (object?)album.Year ?? DBNull.Value);
        command.Parameters.AddWithValue("@CoverArtPath", (object?)album.CoverArtPath ?? DBNull.Value);
        command.Parameters.AddWithValue("@Genre", (object?)album.Genre ?? DBNull.Value);
        command.Parameters.AddWithValue("@DateAdded", album.DateAdded?.ToString("yyyy-MM-dd HH:mm:ss") ?? DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));

        await command.ExecuteNonQueryAsync();
        return (int)connection.LastInsertRowId;
    }

    public async Task<bool> UpdateAlbumAsync(Album album)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            UPDATE Albums 
            SET Title = @Title, ArtistId = @ArtistId, Year = @Year, CoverArtPath = @CoverArtPath, Genre = @Genre
            WHERE Id = @Id";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", album.Id);
        command.Parameters.AddWithValue("@Title", album.Title);
        command.Parameters.AddWithValue("@ArtistId", (object?)album.ArtistId ?? DBNull.Value);
        command.Parameters.AddWithValue("@Year", (object?)album.Year ?? DBNull.Value);
        command.Parameters.AddWithValue("@CoverArtPath", (object?)album.CoverArtPath ?? DBNull.Value);
        command.Parameters.AddWithValue("@Genre", (object?)album.Genre ?? DBNull.Value);

        var rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<Album?> GetAlbumByIdAsync(int albumId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT a.*, ar.Name as ArtistName
            FROM Albums a
            LEFT JOIN Artists ar ON a.ArtistId = ar.Id
            WHERE a.Id = @Id";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", albumId);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapAlbumFromReader(reader);
        }

        return null;
    }

    public async Task<Album?> GetOrCreateAlbumAsync(string title, int? artistId, int? year)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        // Try to find existing album
        var findSql = @"
            SELECT a.*, ar.Name as ArtistName
            FROM Albums a
            LEFT JOIN Artists ar ON a.ArtistId = ar.Id
            WHERE a.Title = @Title AND (a.ArtistId = @ArtistId OR (a.ArtistId IS NULL AND @ArtistId IS NULL))";

        using var findCommand = new SqliteCommand(findSql, connection);
        findCommand.Parameters.AddWithValue("@Title", title);
        findCommand.Parameters.AddWithValue("@ArtistId", (object?)artistId ?? DBNull.Value);

        using var reader = await findCommand.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapAlbumFromReader(reader);
        }

        await reader.CloseAsync();

        // Create new album
        var album = new Album
        {
            Title = title,
            ArtistId = artistId,
            Year = year,
            DateAdded = DateTime.UtcNow
        };

        var id = await AddAlbumAsync(album);
        return await GetAlbumByIdAsync(id);
    }

    public async Task<IEnumerable<Album>> GetAllAlbumsAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT a.*, ar.Name as ArtistName
            FROM Albums a
            LEFT JOIN Artists ar ON a.ArtistId = ar.Id
            ORDER BY a.Title";

        using var command = new SqliteCommand(sql, connection);
        using var reader = await command.ExecuteReaderAsync();

        var albums = new List<Album>();
        while (await reader.ReadAsync())
        {
            albums.Add(MapAlbumFromReader(reader));
        }

        return albums;
    }

    public async Task<IEnumerable<Album>> GetAlbumsByArtistAsync(int artistId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT a.*, ar.Name as ArtistName
            FROM Albums a
            LEFT JOIN Artists ar ON a.ArtistId = ar.Id
            WHERE a.ArtistId = @ArtistId
            ORDER BY a.Year, a.Title";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@ArtistId", artistId);

        using var reader = await command.ExecuteReaderAsync();

        var albums = new List<Album>();
        while (await reader.ReadAsync())
        {
            albums.Add(MapAlbumFromReader(reader));
        }

        return albums;
    }

    // Artist Operations
    public async Task<int> AddArtistAsync(Artist artist)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            INSERT INTO Artists (Name, Biography, CoverArtPath, DateAdded)
            VALUES (@Name, @Biography, @CoverArtPath, @DateAdded)";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Name", artist.Name);
        command.Parameters.AddWithValue("@Biography", (object?)artist.Biography ?? DBNull.Value);
        command.Parameters.AddWithValue("@CoverArtPath", (object?)artist.CoverArtPath ?? DBNull.Value);
        command.Parameters.AddWithValue("@DateAdded", artist.DateAdded?.ToString("yyyy-MM-dd HH:mm:ss") ?? DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));

        await command.ExecuteNonQueryAsync();
        return (int)connection.LastInsertRowId;
    }

    public async Task<bool> UpdateArtistAsync(Artist artist)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            UPDATE Artists 
            SET Name = @Name, Biography = @Biography, CoverArtPath = @CoverArtPath
            WHERE Id = @Id";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", artist.Id);
        command.Parameters.AddWithValue("@Name", artist.Name);
        command.Parameters.AddWithValue("@Biography", (object?)artist.Biography ?? DBNull.Value);
        command.Parameters.AddWithValue("@CoverArtPath", (object?)artist.CoverArtPath ?? DBNull.Value);

        var rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<Artist?> GetArtistByIdAsync(int artistId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "SELECT * FROM Artists WHERE Id = @Id";
        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", artistId);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapArtistFromReader(reader);
        }

        return null;
    }

    public async Task<Artist?> GetOrCreateArtistAsync(string name)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        // Try to find existing artist
        var sql = "SELECT * FROM Artists WHERE Name = @Name";
        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Name", name);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapArtistFromReader(reader);
        }

        await reader.CloseAsync();

        // Create new artist
        var artist = new Artist
        {
            Name = name,
            DateAdded = DateTime.UtcNow
        };

        var id = await AddArtistAsync(artist);
        return await GetArtistByIdAsync(id);
    }

    public async Task<IEnumerable<Artist>> GetAllArtistsAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "SELECT * FROM Artists ORDER BY Name";
        using var command = new SqliteCommand(sql, connection);
        using var reader = await command.ExecuteReaderAsync();

        var artists = new List<Artist>();
        while (await reader.ReadAsync())
        {
            artists.Add(MapArtistFromReader(reader));
        }

        return artists;
    }

    // Playlist Operations
    public async Task<int> CreatePlaylistAsync(Playlist playlist)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            INSERT INTO Playlists (Name, Description, DateCreated, DateModified, CoverArtPath)
            VALUES (@Name, @Description, @DateCreated, @DateModified, @CoverArtPath)";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Name", playlist.Name);
        command.Parameters.AddWithValue("@Description", (object?)playlist.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("@DateCreated", playlist.DateCreated.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("@DateModified", playlist.DateModified.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("@CoverArtPath", (object?)playlist.CoverArtPath ?? DBNull.Value);

        await command.ExecuteNonQueryAsync();
        return (int)connection.LastInsertRowId;
    }

    public async Task<bool> UpdatePlaylistAsync(Playlist playlist)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            UPDATE Playlists 
            SET Name = @Name, Description = @Description, DateModified = @DateModified, CoverArtPath = @CoverArtPath
            WHERE Id = @Id";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", playlist.Id);
        command.Parameters.AddWithValue("@Name", playlist.Name);
        command.Parameters.AddWithValue("@Description", (object?)playlist.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("@DateModified", playlist.DateModified.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("@CoverArtPath", (object?)playlist.CoverArtPath ?? DBNull.Value);

        var rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<bool> DeletePlaylistAsync(int playlistId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "DELETE FROM Playlists WHERE Id = @Id";
        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", playlistId);

        var rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<Playlist?> GetPlaylistByIdAsync(int playlistId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "SELECT * FROM Playlists WHERE Id = @Id";
        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", playlistId);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapPlaylistFromReader(reader);
        }

        return null;
    }

    public async Task<IEnumerable<Playlist>> GetAllPlaylistsAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "SELECT * FROM Playlists ORDER BY Name";
        using var command = new SqliteCommand(sql, connection);
        using var reader = await command.ExecuteReaderAsync();

        var playlists = new List<Playlist>();
        while (await reader.ReadAsync())
        {
            playlists.Add(MapPlaylistFromReader(reader));
        }

        return playlists;
    }

    public async Task<bool> AddTrackToPlaylistAsync(int playlistId, int trackId, int position)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            INSERT OR REPLACE INTO PlaylistTracks (PlaylistId, TrackId, Position, DateAdded)
            VALUES (@PlaylistId, @TrackId, @Position, @DateAdded)";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@PlaylistId", playlistId);
        command.Parameters.AddWithValue("@TrackId", trackId);
        command.Parameters.AddWithValue("@Position", position);
        command.Parameters.AddWithValue("@DateAdded", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));

        try
        {
            await command.ExecuteNonQueryAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> RemoveTrackFromPlaylistAsync(int playlistId, int trackId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "DELETE FROM PlaylistTracks WHERE PlaylistId = @PlaylistId AND TrackId = @TrackId";
        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@PlaylistId", playlistId);
        command.Parameters.AddWithValue("@TrackId", trackId);

        var rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<bool> ReorderPlaylistTracksAsync(int playlistId, Dictionary<int, int> trackPositions)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        using var transaction = connection.BeginTransaction();
        try
        {
            foreach (var kvp in trackPositions)
            {
                var sql = @"
                    UPDATE PlaylistTracks 
                    SET Position = @Position 
                    WHERE PlaylistId = @PlaylistId AND TrackId = @TrackId";

                using var command = new SqliteCommand(sql, connection, transaction);
                command.Parameters.AddWithValue("@PlaylistId", playlistId);
                command.Parameters.AddWithValue("@TrackId", kvp.Key);
                command.Parameters.AddWithValue("@Position", kvp.Value);

                await command.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            return false;
        }
    }

    public async Task<IEnumerable<Track>> GetPlaylistTracksAsync(int playlistId)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT t.*, a.Name as ArtistName, al.Title as AlbumTitle
            FROM PlaylistTracks pt
            JOIN Tracks t ON pt.TrackId = t.Id
            LEFT JOIN Artists a ON t.ArtistId = a.Id
            LEFT JOIN Albums al ON t.AlbumId = al.Id
            WHERE pt.PlaylistId = @PlaylistId
            ORDER BY pt.Position";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@PlaylistId", playlistId);

        using var reader = await command.ExecuteReaderAsync();

        var tracks = new List<Track>();
        while (await reader.ReadAsync())
        {
            tracks.Add(MapTrackFromReader(reader));
        }

        return tracks;
    }

    // Search Operations (FTS5)
    public async Task<IEnumerable<Track>> SearchTracksAsync(string query, int limit = 100)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT t.*, a.Name as ArtistName, al.Title as AlbumTitle
            FROM tracks_fts fts
            JOIN Tracks t ON fts.TrackId = t.Id
            LEFT JOIN Artists a ON t.ArtistId = a.Id
            LEFT JOIN Albums al ON t.AlbumId = al.Id
            WHERE fts MATCH @Query
            ORDER BY rank
            LIMIT @Limit";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Query", query);
        command.Parameters.AddWithValue("@Limit", limit);

        using var reader = await command.ExecuteReaderAsync();

        var tracks = new List<Track>();
        while (await reader.ReadAsync())
        {
            tracks.Add(MapTrackFromReader(reader));
        }

        return tracks;
    }

    public async Task<IEnumerable<Album>> SearchAlbumsAsync(string query, int limit = 100)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT DISTINCT a.*, ar.Name as ArtistName
            FROM tracks_fts fts
            JOIN Tracks t ON fts.TrackId = t.Id
            JOIN Albums a ON t.AlbumId = a.Id
            LEFT JOIN Artists ar ON a.ArtistId = ar.Id
            WHERE fts MATCH @Query
            LIMIT @Limit";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Query", query);
        command.Parameters.AddWithValue("@Limit", limit);

        using var reader = await command.ExecuteReaderAsync();

        var albums = new List<Album>();
        while (await reader.ReadAsync())
        {
            albums.Add(MapAlbumFromReader(reader));
        }

        return albums;
    }

    public async Task<IEnumerable<Artist>> SearchArtistsAsync(string query, int limit = 100)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT DISTINCT ar.*
            FROM tracks_fts fts
            JOIN Tracks t ON fts.TrackId = t.Id
            JOIN Artists ar ON t.ArtistId = ar.Id
            WHERE fts MATCH @Query
            LIMIT @Limit";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@Query", query);
        command.Parameters.AddWithValue("@Limit", limit);

        using var reader = await command.ExecuteReaderAsync();

        var artists = new List<Artist>();
        while (await reader.ReadAsync())
        {
            artists.Add(MapArtistFromReader(reader));
        }

        return artists;
    }

    // Batch Operations
    public async Task<int> AddTracksAsync(IEnumerable<Track> tracks, IProgress<int>? progress = null)
    {
        var trackList = tracks.ToList();
        var total = trackList.Count;
        var added = 0;

        using var connection = GetConnection();
        await connection.OpenAsync();

        using var transaction = connection.BeginTransaction();
        try
        {
            var sql = @"
                INSERT INTO Tracks (FilePath, Title, ArtistId, AlbumId, Duration, TrackNumber, Year, Genre, Bitrate, SampleRate, CoverArtPath, PlainLyrics, SyncedLyrics, LyricsSource, LyricsLastUpdated, DateAdded, FileSize)
                VALUES (@FilePath, @Title, @ArtistId, @AlbumId, @Duration, @TrackNumber, @Year, @Genre, @Bitrate, @SampleRate, @CoverArtPath, @PlainLyrics, @SyncedLyrics, @LyricsSource, @LyricsLastUpdated, @DateAdded, @FileSize)";

            foreach (var track in trackList)
            {
                using var command = new SqliteCommand(sql, connection, transaction);
                command.Parameters.AddWithValue("@FilePath", track.FilePath);
                command.Parameters.AddWithValue("@Title", track.Title);
                command.Parameters.AddWithValue("@ArtistId", (object?)track.ArtistId ?? DBNull.Value);
                command.Parameters.AddWithValue("@AlbumId", (object?)track.AlbumId ?? DBNull.Value);
                command.Parameters.AddWithValue("@Duration", (int)track.Duration.TotalSeconds);
                command.Parameters.AddWithValue("@TrackNumber", (object?)track.TrackNumber ?? DBNull.Value);
                command.Parameters.AddWithValue("@Year", (object?)track.Year ?? DBNull.Value);
                command.Parameters.AddWithValue("@Genre", (object?)track.Genre ?? DBNull.Value);
                command.Parameters.AddWithValue("@Bitrate", (object?)track.Bitrate ?? DBNull.Value);
                command.Parameters.AddWithValue("@SampleRate", (object?)track.SampleRate ?? DBNull.Value);
                command.Parameters.AddWithValue("@CoverArtPath", (object?)track.CoverArtPath ?? DBNull.Value);
                command.Parameters.AddWithValue("@PlainLyrics", (object?)track.PlainLyrics ?? DBNull.Value);
                command.Parameters.AddWithValue("@SyncedLyrics", (object?)track.SyncedLyrics ?? DBNull.Value);
                command.Parameters.AddWithValue("@LyricsSource", (object?)track.LyricsSource ?? DBNull.Value);
                command.Parameters.AddWithValue("@LyricsLastUpdated", track.LyricsLastUpdated?.ToString("yyyy-MM-dd HH:mm:ss") ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@DateAdded", track.DateAdded?.ToString("yyyy-MM-dd HH:mm:ss") ?? DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
                command.Parameters.AddWithValue("@FileSize", track.FileSize);

                await command.ExecuteNonQueryAsync();
                added++;
                progress?.Report(added * 100 / total);
            }

            await transaction.CommitAsync();
            return added;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> DeleteTracksAsync(IEnumerable<int> trackIds)
    {
        var idList = trackIds.ToList();
        if (!idList.Any())
        {
            return true;
        }

        using var connection = GetConnection();
        await connection.OpenAsync();

        using var transaction = connection.BeginTransaction();
        try
        {
            var placeholders = string.Join(",", idList.Select((_, i) => $"@Id{i}"));
            var sql = $"DELETE FROM Tracks WHERE Id IN ({placeholders})";

            using var command = new SqliteCommand(sql, connection, transaction);
            for (int i = 0; i < idList.Count; i++)
            {
                command.Parameters.AddWithValue($"@Id{i}", idList[i]);
            }

            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            return false;
        }
    }

    public async Task RebuildFtsIndexAsync(IProgress<int>? progress = null)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        // Delete existing FTS data
        using var deleteCmd = new SqliteCommand("DELETE FROM tracks_fts", connection);
        await deleteCmd.ExecuteNonQueryAsync();

        // Get all tracks
        var sql = @"
            SELECT t.Id, t.Title, COALESCE(a.Name, '') as ArtistName, 
                   COALESCE(al.Title, '') as AlbumTitle, COALESCE(t.Genre, '') as Genre, t.FilePath
            FROM Tracks t
            LEFT JOIN Artists a ON t.ArtistId = a.Id
            LEFT JOIN Albums al ON t.AlbumId = al.Id";

        using var selectCmd = new SqliteCommand(sql, connection);
        using var reader = await selectCmd.ExecuteReaderAsync();

        var tracks = new List<(int Id, string Title, string ArtistName, string AlbumTitle, string Genre, string FilePath)>();
        while (await reader.ReadAsync())
        {
            tracks.Add((
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5)
            ));
        }

        await reader.CloseAsync();

        // Rebuild FTS index
        var total = tracks.Count;
        var processed = 0;

        var insertSql = @"
            INSERT INTO tracks_fts(TrackId, Title, ArtistName, AlbumTitle, Genre, FilePath)
            VALUES (@TrackId, @Title, @ArtistName, @AlbumTitle, @Genre, @FilePath)";

        foreach (var track in tracks)
        {
            using var insertCmd = new SqliteCommand(insertSql, connection);
            insertCmd.Parameters.AddWithValue("@TrackId", track.Id);
            insertCmd.Parameters.AddWithValue("@Title", track.Title);
            insertCmd.Parameters.AddWithValue("@ArtistName", track.ArtistName);
            insertCmd.Parameters.AddWithValue("@AlbumTitle", track.AlbumTitle);
            insertCmd.Parameters.AddWithValue("@Genre", track.Genre);
            insertCmd.Parameters.AddWithValue("@FilePath", track.FilePath);

            await insertCmd.ExecuteNonQueryAsync();
            processed++;
            progress?.Report(processed * 100 / total);
        }
    }

    // API Cache Operations
    public async Task<string?> GetCachedApiResultAsync(string cacheKey)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = @"
            SELECT JsonData 
            FROM ApiCache 
            WHERE CacheKey = @CacheKey AND ExpiresAt > datetime('now')";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@CacheKey", cacheKey);

        var result = await command.ExecuteScalarAsync();
        return result?.ToString();
    }

    public async Task SetCachedApiResultAsync(string cacheKey, string cacheType, string jsonData, TimeSpan expiresIn)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var expiresAt = DateTime.UtcNow.Add(expiresIn);

        var sql = @"
            INSERT OR REPLACE INTO ApiCache (CacheKey, CacheType, JsonData, ExpiresAt, DateCreated)
            VALUES (@CacheKey, @CacheType, @JsonData, @ExpiresAt, @DateCreated)";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@CacheKey", cacheKey);
        command.Parameters.AddWithValue("@CacheType", cacheType);
        command.Parameters.AddWithValue("@JsonData", jsonData);
        command.Parameters.AddWithValue("@ExpiresAt", expiresAt.ToString("yyyy-MM-dd HH:mm:ss"));
        command.Parameters.AddWithValue("@DateCreated", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));

        await command.ExecuteNonQueryAsync();
    }

    public async Task ClearExpiredCacheAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "DELETE FROM ApiCache WHERE ExpiresAt <= datetime('now')";
        using var command = new SqliteCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    // Statistics
    public async Task<int> GetTotalTracksCountAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "SELECT COUNT(*) FROM Tracks";
        using var command = new SqliteCommand(sql, connection);
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task<int> GetTotalAlbumsCountAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "SELECT COUNT(*) FROM Albums";
        using var command = new SqliteCommand(sql, connection);
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task<int> GetTotalArtistsCountAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "SELECT COUNT(*) FROM Artists";
        using var command = new SqliteCommand(sql, connection);
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task<TimeSpan> GetTotalDurationAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "SELECT SUM(Duration) FROM Tracks";
        using var command = new SqliteCommand(sql, connection);
        var result = await command.ExecuteScalarAsync();

        if (result == null || result == DBNull.Value)
        {
            return TimeSpan.Zero;
        }

        var totalSeconds = Convert.ToInt64(result);
        return TimeSpan.FromSeconds(totalSeconds);
    }

    public async Task<long> GetTotalFileSizeAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        var sql = "SELECT SUM(FileSize) FROM Tracks";
        using var command = new SqliteCommand(sql, connection);
        var result = await command.ExecuteScalarAsync();

        if (result == null || result == DBNull.Value)
        {
            return 0;
        }

        return Convert.ToInt64(result);
    }

    // Helper methods for mapping
    private Track MapTrackFromReader(SqliteDataReader reader)
    {
        return new Track
        {
            Id = reader.GetInt32("Id"),
            FilePath = reader.GetString("FilePath"),
            Title = reader.GetString("Title"),
            ArtistId = reader.IsDBNull("ArtistId") ? null : reader.GetInt32("ArtistId"),
            AlbumId = reader.IsDBNull("AlbumId") ? null : reader.GetInt32("AlbumId"),
            Duration = TimeSpan.FromSeconds(reader.GetInt32("Duration")),
            TrackNumber = reader.IsDBNull("TrackNumber") ? null : reader.GetInt32("TrackNumber"),
            Year = reader.IsDBNull("Year") ? null : reader.GetInt32("Year"),
            Genre = reader.IsDBNull("Genre") ? null : reader.GetString("Genre"),
            Bitrate = reader.IsDBNull("Bitrate") ? null : reader.GetInt32("Bitrate"),
            SampleRate = reader.IsDBNull("SampleRate") ? null : reader.GetInt32("SampleRate"),
            CoverArtPath = reader.IsDBNull("CoverArtPath") ? null : reader.GetString("CoverArtPath"),
            PlainLyrics = reader.IsDBNull("PlainLyrics") ? null : reader.GetString("PlainLyrics"),
            SyncedLyrics = reader.IsDBNull("SyncedLyrics") ? null : reader.GetString("SyncedLyrics"),
            LyricsSource = reader.IsDBNull("LyricsSource") ? null : reader.GetString("LyricsSource"),
            LyricsLastUpdated = reader.IsDBNull("LyricsLastUpdated") ? null : DateTime.Parse(reader.GetString("LyricsLastUpdated")),
            DateAdded = reader.IsDBNull("DateAdded") ? null : DateTime.Parse(reader.GetString("DateAdded")),
            FileSize = reader.GetInt64("FileSize"),
            Artist = reader.IsDBNull("ArtistId") ? null : new Artist
            {
                Id = reader.GetInt32("ArtistId"),
                Name = reader.IsDBNull("ArtistName") ? string.Empty : reader.GetString("ArtistName")
            },
            Album = reader.IsDBNull("AlbumId") ? null : new Album
            {
                Id = reader.GetInt32("AlbumId"),
                Title = reader.IsDBNull("AlbumTitle") ? string.Empty : reader.GetString("AlbumTitle")
            }
        };
    }

    private Album MapAlbumFromReader(SqliteDataReader reader)
    {
        return new Album
        {
            Id = reader.GetInt32("Id"),
            Title = reader.GetString("Title"),
            ArtistId = reader.IsDBNull("ArtistId") ? null : reader.GetInt32("ArtistId"),
            Year = reader.IsDBNull("Year") ? null : reader.GetInt32("Year"),
            CoverArtPath = reader.IsDBNull("CoverArtPath") ? null : reader.GetString("CoverArtPath"),
            Genre = reader.IsDBNull("Genre") ? null : reader.GetString("Genre"),
            DateAdded = reader.IsDBNull("DateAdded") ? null : DateTime.Parse(reader.GetString("DateAdded")),
            Artist = reader.IsDBNull("ArtistId") ? null : new Artist
            {
                Id = reader.GetInt32("ArtistId"),
                Name = reader.IsDBNull("ArtistName") ? string.Empty : reader.GetString("ArtistName")
            }
        };
    }

    private Artist MapArtistFromReader(SqliteDataReader reader)
    {
        return new Artist
        {
            Id = reader.GetInt32("Id"),
            Name = reader.GetString("Name"),
            Biography = reader.IsDBNull("Biography") ? null : reader.GetString("Biography"),
            CoverArtPath = reader.IsDBNull("CoverArtPath") ? null : reader.GetString("CoverArtPath"),
            DateAdded = reader.IsDBNull("DateAdded") ? null : DateTime.Parse(reader.GetString("DateAdded"))
        };
    }

    private Playlist MapPlaylistFromReader(SqliteDataReader reader)
    {
        return new Playlist
        {
            Id = reader.GetInt32("Id"),
            Name = reader.GetString("Name"),
            Description = reader.IsDBNull("Description") ? null : reader.GetString("Description"),
            DateCreated = DateTime.Parse(reader.GetString("DateCreated")),
            DateModified = DateTime.Parse(reader.GetString("DateModified")),
            CoverArtPath = reader.IsDBNull("CoverArtPath") ? null : reader.GetString("CoverArtPath")
        };
    }
}

