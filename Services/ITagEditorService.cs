using MusicPlayer.Models;

namespace MusicPlayer.Services;

public interface ITagEditorService
{
    Task<bool> UpdateTrackTagsAsync(Track track, CancellationToken cancellationToken = default);
    Task<int> UpdateMultipleTracksTagsAsync(IEnumerable<Track> tracks, IProgress<int>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> AutoFillTagsFromMetadataAsync(Track track, MusicBrainzMetadata metadata, CancellationToken cancellationToken = default);
    Task<bool> ValidateTagsAsync(Track track);
    Task<Dictionary<string, string>> ReadTagsFromFileAsync(string filePath);
}