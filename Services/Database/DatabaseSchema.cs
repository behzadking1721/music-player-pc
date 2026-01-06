using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace MusicPlayer.Services.Database;

public class DatabaseSchema
{
    private readonly ILogger<DatabaseSchema>? _logger;

    public DatabaseSchema(ILogger<DatabaseSchema>? logger = null)
    {
        _logger = logger;
    }

    public async Task CreateTablesAsync(SqliteConnection connection)
    {
        var commands = new[]
        {
            // Artists table
            @"CREATE TABLE IF NOT EXISTS Artists (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Biography TEXT,
                CoverArtPath TEXT,
                DateAdded TEXT
            )",

            // Albums table
            @"CREATE TABLE IF NOT EXISTS Albums (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                ArtistId INTEGER,
                Year INTEGER,
                CoverArtPath TEXT,
                Genre TEXT,
                DateAdded TEXT,
                FOREIGN KEY (ArtistId) REFERENCES Artists(Id) ON DELETE SET NULL
            )",

            // Tracks table
            @"CREATE TABLE IF NOT EXISTS Tracks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FilePath TEXT NOT NULL UNIQUE,
                Title TEXT NOT NULL,
                ArtistId INTEGER,
                AlbumId INTEGER,
                Duration INTEGER NOT NULL,
                TrackNumber INTEGER,
                Year INTEGER,
                Genre TEXT,
                Bitrate INTEGER,
                SampleRate INTEGER,
                CoverArtPath TEXT,
                DateAdded TEXT,
                FileSize INTEGER NOT NULL,
                FOREIGN KEY (ArtistId) REFERENCES Artists(Id) ON DELETE SET NULL,
                FOREIGN KEY (AlbumId) REFERENCES Albums(Id) ON DELETE SET NULL
            )",

            // Playlists table
            @"CREATE TABLE IF NOT EXISTS Playlists (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT,
                DateCreated TEXT NOT NULL,
                DateModified TEXT NOT NULL,
                CoverArtPath TEXT
            )",

            // PlaylistTracks table
            @"CREATE TABLE IF NOT EXISTS PlaylistTracks (
                PlaylistId INTEGER NOT NULL,
                TrackId INTEGER NOT NULL,
                Position INTEGER NOT NULL,
                DateAdded TEXT NOT NULL,
                PRIMARY KEY (PlaylistId, TrackId),
                FOREIGN KEY (PlaylistId) REFERENCES Playlists(Id) ON DELETE CASCADE,
                FOREIGN KEY (TrackId) REFERENCES Tracks(Id) ON DELETE CASCADE
            )",

            // ApiCache table
            @"CREATE TABLE IF NOT EXISTS ApiCache (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CacheKey TEXT NOT NULL UNIQUE,
                CacheType TEXT NOT NULL,
                JsonData TEXT NOT NULL,
                ExpiresAt TEXT NOT NULL,
                DateCreated TEXT NOT NULL
            )",

            // DatabaseVersion table
            @"CREATE TABLE IF NOT EXISTS DatabaseVersion (
                Version INTEGER NOT NULL PRIMARY KEY
            )"
        };

        foreach (var command in commands)
        {
            using var cmd = new SqliteCommand(command, connection);
            await cmd.ExecuteNonQueryAsync();
        }

        _logger?.LogInformation("All tables created successfully");
    }

    public async Task CreateIndexesAsync(SqliteConnection connection)
    {
        var commands = new[]
        {
            // Indexes on foreign keys
            "CREATE INDEX IF NOT EXISTS idx_tracks_artistid ON Tracks(ArtistId)",
            "CREATE INDEX IF NOT EXISTS idx_tracks_albumid ON Tracks(AlbumId)",
            "CREATE INDEX IF NOT EXISTS idx_albums_artistid ON Albums(ArtistId)",
            "CREATE INDEX IF NOT EXISTS idx_playlisttracks_playlistid ON PlaylistTracks(PlaylistId)",
            "CREATE INDEX IF NOT EXISTS idx_playlisttracks_trackid ON PlaylistTracks(TrackId)",
            
            // Indexes for common queries
            "CREATE INDEX IF NOT EXISTS idx_tracks_dateadded ON Tracks(DateAdded)",
            "CREATE INDEX IF NOT EXISTS idx_albums_dateadded ON Albums(DateAdded)",
            "CREATE INDEX IF NOT EXISTS idx_artists_dateadded ON Artists(DateAdded)",
            "CREATE INDEX IF NOT EXISTS idx_apicache_cachekey ON ApiCache(CacheKey)",
            "CREATE INDEX IF NOT EXISTS idx_apicache_expiresat ON ApiCache(ExpiresAt)"
        };

        foreach (var command in commands)
        {
            using var cmd = new SqliteCommand(command, connection);
            await cmd.ExecuteNonQueryAsync();
        }

        _logger?.LogInformation("All indexes created successfully");
    }

    public async Task CreateFtsIndexesAsync(SqliteConnection connection)
    {
        // Create FTS5 virtual table for tracks
        var ftsCommand = @"
            CREATE VIRTUAL TABLE IF NOT EXISTS tracks_fts USING fts5(
                TrackId UNINDEXED,
                Title,
                ArtistName,
                AlbumTitle,
                Genre,
                FilePath,
                content='Tracks',
                content_rowid='Id'
            )";

        using var cmd = new SqliteCommand(ftsCommand, connection);
        await cmd.ExecuteNonQueryAsync();

        // Create triggers to maintain FTS index
        var triggers = new[]
        {
            @"
            CREATE TRIGGER IF NOT EXISTS tracks_fts_insert AFTER INSERT ON Tracks BEGIN
                INSERT INTO tracks_fts(TrackId, Title, ArtistName, AlbumTitle, Genre, FilePath)
                SELECT 
                    t.Id,
                    t.Title,
                    COALESCE(a.Name, ''),
                    COALESCE(al.Title, ''),
                    COALESCE(t.Genre, ''),
                    t.FilePath
                FROM Tracks t
                LEFT JOIN Artists a ON t.ArtistId = a.Id
                LEFT JOIN Albums al ON t.AlbumId = al.Id
                WHERE t.Id = NEW.Id;
            END",

            @"
            CREATE TRIGGER IF NOT EXISTS tracks_fts_delete AFTER DELETE ON Tracks BEGIN
                DELETE FROM tracks_fts WHERE TrackId = OLD.Id;
            END",

            @"
            CREATE TRIGGER IF NOT EXISTS tracks_fts_update AFTER UPDATE ON Tracks BEGIN
                DELETE FROM tracks_fts WHERE TrackId = OLD.Id;
                INSERT INTO tracks_fts(TrackId, Title, ArtistName, AlbumTitle, Genre, FilePath)
                SELECT 
                    t.Id,
                    t.Title,
                    COALESCE(a.Name, ''),
                    COALESCE(al.Title, ''),
                    COALESCE(t.Genre, ''),
                    t.FilePath
                FROM Tracks t
                LEFT JOIN Artists a ON t.ArtistId = a.Id
                LEFT JOIN Albums al ON t.AlbumId = al.Id
                WHERE t.Id = NEW.Id;
            END"
        };

        foreach (var trigger in triggers)
        {
            using var cmd = new SqliteCommand(trigger, connection);
            await cmd.ExecuteNonQueryAsync();
        }

        _logger?.LogInformation("FTS5 indexes and triggers created successfully");
    }

    private async Task MigrateToVersion2Async(SqliteConnection connection)
    {
        var commands = new[]
        {
            "ALTER TABLE Tracks ADD COLUMN PlainLyrics TEXT",
            "ALTER TABLE Tracks ADD COLUMN SyncedLyrics TEXT", 
            "ALTER TABLE Tracks ADD COLUMN LyricsSource TEXT",
            "ALTER TABLE Tracks ADD COLUMN LyricsLastUpdated TEXT"
        };

        foreach (var command in commands)
        {
            using var cmd = new SqliteCommand(command, connection);
            await cmd.ExecuteNonQueryAsync();
        }

        _logger?.LogInformation("Added lyrics columns to Tracks table");
    }

    public async Task<int> GetCurrentVersionAsync(SqliteConnection connection)
    {
        // Check if DatabaseVersion table exists and has a version
        using var cmd = new SqliteCommand("SELECT Version FROM DatabaseVersion LIMIT 1", connection);
        var result = await cmd.ExecuteScalarAsync();
        
        if (result == null || result == DBNull.Value)
        {
            return 0;
        }
        
        return Convert.ToInt32(result);
    }

    public async Task SetVersionAsync(SqliteConnection connection, int version)
    {
        using var cmd = new SqliteCommand("INSERT OR REPLACE INTO DatabaseVersion (Version) VALUES (@version)", connection);
        cmd.Parameters.AddWithValue("@version", version);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task MigrateToVersionAsync(SqliteConnection connection, int targetVersion)
    {
        var currentVersion = await GetCurrentVersionAsync(connection);
        
        if (currentVersion >= targetVersion)
        {
            _logger?.LogInformation($"Database already at version {currentVersion}, no migration needed");
            return;
        }

        // Perform migrations
        // Version 1: Initial schema
        if (currentVersion < 1)
        {
            await CreateTablesAsync(connection);
            await CreateIndexesAsync(connection);
            await CreateFtsIndexesAsync(connection);
            await SetVersionAsync(connection, 1);
            _logger?.LogInformation("Migrated database to version 1");
        }

        // Future migrations can be added here
        if (currentVersion < 2)
        {
            await MigrateToVersion2Async(connection);
            await SetVersionAsync(connection, 2);
            _logger?.LogInformation("Migrated database to version 2");
        }
    }
}

