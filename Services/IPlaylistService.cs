using MusicPlayer.Models;

namespace MusicPlayer.Services;

public interface IPlaylistService
{
    Task<Playlist?> ImportPlaylistAsync(string filePath, PlaylistFormat? format = null, CancellationToken cancellationToken = default);
    Task<bool> ExportPlaylistAsync(int playlistId, string filePath, PlaylistFormat format, CancellationToken cancellationToken = default);
    Task<PlaylistFormat?> DetectPlaylistFormatAsync(string filePath);
    Task<List<string>> ParsePlaylistFileAsync(string filePath, PlaylistFormat format);
    Task<bool> GeneratePlaylistFileAsync(IEnumerable<Track> tracks, string filePath, PlaylistFormat format, bool useRelativePaths = false);
}