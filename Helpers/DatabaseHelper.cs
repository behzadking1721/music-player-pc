using System.IO;
using Microsoft.Data.Sqlite;

namespace MusicPlayer.Helpers;

public static class DatabaseHelper
{
    /// <summary>
    /// Gets the default database path in the local app data folder.
    /// </summary>
    public static string GetDefaultDatabasePath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appDataFolder = Path.Combine(localAppData, "MusicPlayer");
        
        // Ensure directory exists
        Directory.CreateDirectory(appDataFolder);
        
        return Path.Combine(appDataFolder, "MusicLibrary.db");
    }

    /// <summary>
    /// Creates a backup of the database to the specified path.
    /// </summary>
    public static async Task BackupDatabaseAsync(string sourcePath, string backupPath)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("Source database file not found.", sourcePath);
        }

        // Ensure backup directory exists
        var backupDir = Path.GetDirectoryName(backupPath);
        if (!string.IsNullOrEmpty(backupDir))
        {
            Directory.CreateDirectory(backupDir);
        }

        // Use SQLite backup API for proper backup
        using var sourceConnection = new SqliteConnection($"Data Source={sourcePath}");
        await sourceConnection.OpenAsync();

        using var backupConnection = new SqliteConnection($"Data Source={backupPath}");
        await backupConnection.OpenAsync();

        sourceConnection.BackupDatabase(backupConnection);
    }

    /// <summary>
    /// Vacuums the database to reclaim space and optimize performance.
    /// </summary>
    public static async Task VacuumDatabaseAsync(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException("Database file not found.", databasePath);
        }

        using var connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync();

        using var command = new SqliteCommand("VACUUM", connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Gets the size of the database file in bytes.
    /// </summary>
    public static long GetDatabaseSize(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            return 0;
        }

        var fileInfo = new FileInfo(databasePath);
        return fileInfo.Length;
    }

    /// <summary>
    /// Gets a formatted string representation of the database size.
    /// </summary>
    public static string GetFormattedDatabaseSize(string databasePath)
    {
        var size = GetDatabaseSize(databasePath);
        
        if (size < 1024)
            return $"{size} B";
        else if (size < 1024 * 1024)
            return $"{size / 1024.0:F2} KB";
        else if (size < 1024 * 1024 * 1024)
            return $"{size / (1024.0 * 1024.0):F2} MB";
        else
            return $"{size / (1024.0 * 1024.0 * 1024.0):F2} GB";
    }
}

