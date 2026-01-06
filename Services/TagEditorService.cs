using Microsoft.Extensions.Logging;
using MusicPlayer.Models;
using TagLib;

namespace MusicPlayer.Services;

public class TagEditorService : ITagEditorService
{
    private readonly IMusicLibraryService _musicLibraryService;
    private readonly ILogger<TagEditorService>? _logger;

    public TagEditorService(IMusicLibraryService musicLibraryService, ILogger<TagEditorService>? logger = null)
    {
        _musicLibraryService = musicLibraryService;
        _logger = logger;
    }

    public async Task<bool> UpdateTrackTagsAsync(Track track, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!System.IO.File.Exists(track.FilePath))
                return false;

            using var file = TagLib.File.Create(track.FilePath);
            var tag = file.Tag;

            tag.Title = track.Title;
            tag.Performers = !string.IsNullOrEmpty(track.Artist?.Name) ? new[] { track.Artist.Name } : new string[0];
            tag.Album = track.Album?.Title ?? string.Empty;
            tag.Year = (uint)(track.Year ?? 0);
            tag.Genres = !string.IsNullOrEmpty(track.Genre) ? new[] { track.Genre } : new string[0];
            tag.Track = (uint)(track.TrackNumber ?? 0);

            if (!string.IsNullOrEmpty(track.CoverArtPath) && System.IO.File.Exists(track.CoverArtPath))
            {
                var coverData = await System.IO.File.ReadAllBytesAsync(track.CoverArtPath, cancellationToken);
                var picture = new Picture(new ByteVector(coverData))
                {
                    Type = PictureType.FrontCover,
                    MimeType = GetMimeType(track.CoverArtPath)
                };
                tag.Pictures = new IPicture[] { picture };
            }
            else
            {
                tag.Pictures = Array.Empty<IPicture>();
            }

            file.Save();
            await _musicLibraryService.UpdateTrackAsync(track);
            
            _logger?.LogInformation("Updated tags for track: {FilePath}", track.FilePath);
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error updating tags for track: {FilePath}", track.FilePath);
            return false;
        }
    }

    public async Task<int> UpdateMultipleTracksTagsAsync(IEnumerable<Track> tracks, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        var trackList = tracks.ToList();
        var updated = 0;

        for (int i = 0; i < trackList.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            if (await UpdateTrackTagsAsync(trackList[i], cancellationToken))
                updated++;
                
            progress?.Report((i + 1) * 100 / trackList.Count);
        }

        return updated;
    }

    public async Task<bool> AutoFillTagsFromMetadataAsync(Track track, MusicBrainzMetadata metadata, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(metadata.Title))
            track.Title = metadata.Title;
        if (!string.IsNullOrEmpty(metadata.ArtistName))
        {
            var artist = await _musicLibraryService.GetOrCreateArtistAsync(metadata.ArtistName);
            track.ArtistId = artist?.Id;
        }
        if (!string.IsNullOrEmpty(metadata.AlbumTitle))
        {
            var album = await _musicLibraryService.GetOrCreateAlbumAsync(metadata.AlbumTitle, track.ArtistId, null);
            track.AlbumId = album?.Id;
        }
        if (metadata.TrackNumber.HasValue)
            track.TrackNumber = metadata.TrackNumber;

        return await UpdateTrackTagsAsync(track, cancellationToken);
    }

    public async Task<bool> ValidateTagsAsync(Track track)
    {
        await Task.CompletedTask;
        return !string.IsNullOrWhiteSpace(track.Title);
    }

    public async Task<Dictionary<string, string>> ReadTagsFromFileAsync(string filePath)
    {
        var tags = new Dictionary<string, string>();
        
        try
        {
            if (!System.IO.File.Exists(filePath))
                return tags;

            using var file = TagLib.File.Create(filePath);
            var tag = file.Tag;

            tags["Title"] = tag.Title ?? string.Empty;
            tags["Artist"] = tag.FirstPerformer ?? string.Empty;
            tags["Album"] = tag.Album ?? string.Empty;
            tags["Year"] = tag.Year.ToString();
            tags["Genre"] = tag.FirstGenre ?? string.Empty;
            tags["TrackNumber"] = tag.Track.ToString();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error reading tags from file: {FilePath}", filePath);
        }

        await Task.CompletedTask;
        return tags;
    }

    private static string GetMimeType(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".bmp" => "image/bmp",
            _ => "image/jpeg"
        };
    }
}