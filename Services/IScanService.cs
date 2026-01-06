using MusicPlayer.Models;

namespace MusicPlayer.Services;

public interface IScanService
{
    Task<IEnumerable<Track>> ScanFolderAsync(string folderPath, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<Track?> ScanFileAsync(string filePath, CancellationToken cancellationToken = default);
    IEnumerable<string> GetSupportedExtensions();
}

