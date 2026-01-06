using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using MusicPlayer.Models;

namespace MusicPlayer.Services;

public class PlaylistService : IPlaylistService
{
    private readonly IMusicLibraryService _musicLibraryService;
    private readonly ILogger<PlaylistService>? _logger;

    public PlaylistService(IMusicLibraryService musicLibraryService, ILogger<PlaylistService>? logger = null)
    {
        _musicLibraryService = musicLibraryService;
        _logger = logger;
    }

    public async Task<Playlist?> ImportPlaylistAsync(string filePath, PlaylistFormat? format = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var detectedFormat = format ?? await DetectPlaylistFormatAsync(filePath);
            if (!detectedFormat.HasValue)
                return null;

            var trackPaths = await ParsePlaylistFileAsync(filePath, detectedFormat.Value);
            var playlistName = Path.GetFileNameWithoutExtension(filePath);
            
            var playlist = new Playlist
            {
                Name = playlistName,
                DateCreated = DateTime.UtcNow,
                DateModified = DateTime.UtcNow
            };

            var playlistId = await _musicLibraryService.CreatePlaylistAsync(playlist);
            var position = 0;

            foreach (var trackPath in trackPaths)
            {
                var track = await _musicLibraryService.GetTrackByPathAsync(trackPath);
                if (track != null)
                {
                    await _musicLibraryService.AddTrackToPlaylistAsync(playlistId, track.Id, position++);
                }
            }

            return await _musicLibraryService.GetPlaylistByIdAsync(playlistId);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error importing playlist: {FilePath}", filePath);
            return null;
        }
    }

    public async Task<bool> ExportPlaylistAsync(int playlistId, string filePath, PlaylistFormat format, CancellationToken cancellationToken = default)
    {
        try
        {
            var tracks = await _musicLibraryService.GetPlaylistTracksAsync(playlistId);
            return await GeneratePlaylistFileAsync(tracks, filePath, format);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error exporting playlist: {PlaylistId}", playlistId);
            return false;
        }
    }

    public async Task<PlaylistFormat?> DetectPlaylistFormatAsync(string filePath)
    {
        await Task.CompletedTask;
        
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".m3u" => PlaylistFormat.M3U,
            ".m3u8" => PlaylistFormat.M3U8,
            ".pls" => PlaylistFormat.PLS,
            ".xspf" => PlaylistFormat.XSPF,
            _ => null
        };
    }

    public async Task<List<string>> ParsePlaylistFileAsync(string filePath, PlaylistFormat format)
    {
        var paths = new List<string>();
        var playlistDir = Path.GetDirectoryName(filePath) ?? string.Empty;

        try
        {
            var content = await File.ReadAllTextAsync(filePath);
            
            switch (format)
            {
                case PlaylistFormat.M3U:
                case PlaylistFormat.M3U8:
                    foreach (var line in content.Split('\n'))
                    {
                        var trimmed = line.Trim();
                        if (!string.IsNullOrEmpty(trimmed) && !trimmed.StartsWith("#"))
                        {
                            var path = Path.IsPathRooted(trimmed) ? trimmed : Path.Combine(playlistDir, trimmed);
                            paths.Add(Path.GetFullPath(path));
                        }
                    }
                    break;

                case PlaylistFormat.PLS:
                    foreach (var line in content.Split('\n'))
                    {
                        var trimmed = line.Trim();
                        if (trimmed.StartsWith("File") && trimmed.Contains("="))
                        {
                            var path = trimmed.Split('=', 2)[1];
                            path = Path.IsPathRooted(path) ? path : Path.Combine(playlistDir, path);
                            paths.Add(Path.GetFullPath(path));
                        }
                    }
                    break;

                case PlaylistFormat.XSPF:
                    var doc = XDocument.Parse(content);
                    var ns = XNamespace.Get("http://xspf.org/ns/0/");
                    var locations = doc.Descendants(ns + "location");
                    foreach (var location in locations)
                    {
                        var uri = location.Value;
                        if (uri.StartsWith("file://"))
                        {
                            var path = Uri.UnescapeDataString(uri.Substring(7));
                            paths.Add(Path.GetFullPath(path));
                        }
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error parsing playlist file: {FilePath}", filePath);
        }

        return paths;
    }

    public async Task<bool> GeneratePlaylistFileAsync(IEnumerable<Track> tracks, string filePath, PlaylistFormat format, bool useRelativePaths = false)
    {
        try
        {
            var playlistDir = Path.GetDirectoryName(filePath) ?? string.Empty;
            var content = new StringBuilder();

            switch (format)
            {
                case PlaylistFormat.M3U:
                case PlaylistFormat.M3U8:
                    content.AppendLine("#EXTM3U");
                    foreach (var track in tracks)
                    {
                        var duration = (int)track.Duration.TotalSeconds;
                        var artist = track.Artist?.Name ?? "Unknown Artist";
                        content.AppendLine($"#EXTINF:{duration},{artist} - {track.Title}");
                        
                        var path = useRelativePaths ? Path.GetRelativePath(playlistDir, track.FilePath) : track.FilePath;
                        content.AppendLine(path);
                    }
                    break;

                case PlaylistFormat.PLS:
                    content.AppendLine("[playlist]");
                    var trackList = tracks.ToList();
                    content.AppendLine($"NumberOfEntries={trackList.Count}");
                    
                    for (int i = 0; i < trackList.Count; i++)
                    {
                        var track = trackList[i];
                        var path = useRelativePaths ? Path.GetRelativePath(playlistDir, track.FilePath) : track.FilePath;
                        content.AppendLine($"File{i + 1}={path}");
                        content.AppendLine($"Title{i + 1}={track.Title}");
                        content.AppendLine($"Length{i + 1}={track.Duration.TotalSeconds:F0}");
                    }
                    break;

                case PlaylistFormat.XSPF:
                    var doc = new XDocument(
                        new XDeclaration("1.0", "UTF-8", null),
                        new XElement(XNamespace.Get("http://xspf.org/ns/0/") + "playlist",
                            new XAttribute("version", "1"),
                            new XElement(XNamespace.Get("http://xspf.org/ns/0/") + "trackList",
                                tracks.Select(track => new XElement(XNamespace.Get("http://xspf.org/ns/0/") + "track",
                                    new XElement(XNamespace.Get("http://xspf.org/ns/0/") + "location", 
                                        "file://" + Uri.EscapeDataString(useRelativePaths ? Path.GetRelativePath(playlistDir, track.FilePath) : track.FilePath)),
                                    new XElement(XNamespace.Get("http://xspf.org/ns/0/") + "title", track.Title),
                                    new XElement(XNamespace.Get("http://xspf.org/ns/0/") + "creator", track.Artist?.Name ?? "Unknown Artist"),
                                    new XElement(XNamespace.Get("http://xspf.org/ns/0/") + "duration", (int)(track.Duration.TotalMilliseconds))
                                ))
                            )
                        )
                    );
                    content.Append(doc.ToString());
                    break;
            }

            var encoding = format == PlaylistFormat.M3U8 ? Encoding.UTF8 : Encoding.Default;
            await File.WriteAllTextAsync(filePath, content.ToString(), encoding);
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error generating playlist file: {FilePath}", filePath);
            return false;
        }
    }
}