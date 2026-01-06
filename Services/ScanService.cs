using System.IO;
using TagLib;
using MusicPlayer.Models;
using Microsoft.Extensions.Logging;

namespace MusicPlayer.Services;

public class ScanService : IScanService
{
    private readonly ILogger<ScanService>? _logger;
    private static readonly string[] SupportedExtensions = { ".mp3", ".flac", ".wav", ".m4a", ".aac", ".ogg", ".wma" };

    public ScanService(ILogger<ScanService>? logger = null)
    {
        _logger = logger;
    }

    public IEnumerable<string> GetSupportedExtensions()
    {
        return SupportedExtensions;
    }

    public async Task<IEnumerable<Track>> ScanFolderAsync(string folderPath, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
        {
            _logger?.LogWarning("Invalid folder path: {FolderPath}", folderPath);
            throw new ArgumentException("Invalid folder path", nameof(folderPath));
        }

        var tracks = new List<Track>();
        var allFiles = Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories)
            .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .ToArray();

        var scanProgress = new ScanProgress
        {
            TotalFiles = allFiles.Length,
            ProcessedFiles = 0,
            CurrentFileIndex = 0,
            IsComplete = false
        };

        progress?.Report(scanProgress);

        for (int i = 0; i < allFiles.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            scanProgress.CurrentFileIndex = i + 1;
            scanProgress.CurrentFilePath = allFiles[i];

            try
            {
                var track = await ScanFileAsync(allFiles[i], cancellationToken);
                if (track != null)
                {
                    tracks.Add(track);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error scanning file: {FilePath}", allFiles[i]);
                scanProgress.ErrorMessage = $"Error scanning {Path.GetFileName(allFiles[i])}: {ex.Message}";
            }

            scanProgress.ProcessedFiles = i + 1;
            progress?.Report(scanProgress);
        }

        scanProgress.IsComplete = true;
        progress?.Report(scanProgress);

        return tracks;
    }

    public async Task<Track?> ScanFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            _logger?.LogWarning("Invalid file path: {FilePath}", filePath);
            return null;
        }

        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        if (!SupportedExtensions.Contains(extension))
        {
            _logger?.LogWarning("Unsupported file extension: {Extension} for file: {FilePath}", extension, filePath);
            return null;
        }

        return await Task.Run(() =>
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                TagLib.File? tagFile = null;
                try
                {
                    tagFile = TagLib.File.Create(filePath);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Failed to create TagLib file for: {FilePath}", filePath);
                    return null;
                }

                if (tagFile == null)
                {
                    _logger?.LogWarning("Failed to create TagLib file for: {FilePath}", filePath);
                    return null;
                }

                try
                {
                    var track = new Track
                {
                    FilePath = filePath,
                    Title = tagFile.Tag.Title ?? Path.GetFileNameWithoutExtension(filePath),
                    Duration = tagFile.Properties.Duration,
                    TrackNumber = (int?)tagFile.Tag.Track,
                    Year = (int?)tagFile.Tag.Year,
                    Genre = tagFile.Tag.FirstGenre,
                    Bitrate = tagFile.Properties.AudioBitrate,
                    SampleRate = tagFile.Properties.AudioSampleRate,
                    DateAdded = DateTime.Now,
                    FileSize = new FileInfo(filePath).Length
                    };

                    // Extract artist information
                    if (tagFile.Tag.Performers != null && tagFile.Tag.Performers.Length > 0)
                    {
                        // For now, we'll store the first artist name as a string
                        // The ArtistId will be set when the track is added to the library
                        track.Artist = new Artist
                        {
                            Name = tagFile.Tag.Performers[0]
                        };
                    }

                    // Extract album information
                    if (!string.IsNullOrWhiteSpace(tagFile.Tag.Album))
                    {
                        track.Album = new Album
                        {
                            Title = tagFile.Tag.Album,
                            Year = (int?)tagFile.Tag.Year,
                            Genre = tagFile.Tag.FirstGenre
                        };
                    }

                    // Extract cover art
                    if (tagFile.Tag.Pictures != null && tagFile.Tag.Pictures.Length > 0)
                    {
                        var picture = tagFile.Tag.Pictures[0];
                        if (picture != null && picture.Data != null && picture.Data.Data != null)
                        {
                            // Save cover art to a temporary location or cache
                            // For now, we'll just note that cover art exists
                            // In a full implementation, you'd save it and store the path
                            track.CoverArtPath = ExtractCoverArt(filePath, picture);
                        }
                    }

                    return track;
                }
                finally
                {
                    tagFile?.Dispose();
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error reading tags from file: {FilePath}", filePath);
                return null;
            }
        }, cancellationToken);
    }

    private string? ExtractCoverArt(string filePath, IPicture picture)
    {
        try
        {
            if (picture?.Data?.Data == null)
                return null;

            var albumArtDirectory = Path.Combine(Path.GetDirectoryName(filePath) ?? string.Empty, ".albumart");
            Directory.CreateDirectory(albumArtDirectory);

            var extension = picture.MimeType switch
            {
                "image/jpeg" => ".jpg",
                "image/png" => ".png",
                "image/gif" => ".gif",
                "image/bmp" => ".bmp",
                _ => ".jpg"
            };

            var coverArtPath = Path.Combine(albumArtDirectory, $"{Path.GetFileNameWithoutExtension(filePath)}{extension}");
            File.WriteAllBytes(coverArtPath, picture.Data.Data);

            return coverArtPath;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error extracting cover art from: {FilePath}", filePath);
            return null;
        }
    }
}

