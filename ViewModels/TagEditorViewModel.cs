using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicPlayer.Models;
using MusicPlayer.Services;

namespace MusicPlayer.ViewModels;

public partial class TagEditorViewModel : ObservableObject
{
    private readonly ITagEditorService _tagEditorService;
    private readonly IMetadataFetcherService _metadataFetcherService;
    private readonly IMusicLibraryService _musicLibraryService;

    [ObservableProperty]
    private ObservableCollection<Track> selectedTracks = new();

    [ObservableProperty]
    private Track? currentTrack;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string artist = string.Empty;

    [ObservableProperty]
    private string album = string.Empty;

    [ObservableProperty]
    private int? year;

    [ObservableProperty]
    private string genre = string.Empty;

    [ObservableProperty]
    private int? trackNumber;

    [ObservableProperty]
    private string coverArtPath = string.Empty;

    [ObservableProperty]
    private bool isMultiEdit;

    [ObservableProperty]
    private bool isSaving;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private int progress;

    public TagEditorViewModel(ITagEditorService tagEditorService, IMetadataFetcherService metadataFetcherService, IMusicLibraryService musicLibraryService)
    {
        _tagEditorService = tagEditorService;
        _metadataFetcherService = metadataFetcherService;
        _musicLibraryService = musicLibraryService;
    }

    [RelayCommand]
    private void LoadTracks(IEnumerable<Track> tracks)
    {
        SelectedTracks.Clear();
        foreach (var track in tracks)
        {
            SelectedTracks.Add(track);
        }

        IsMultiEdit = SelectedTracks.Count > 1;
        
        if (SelectedTracks.Count == 1)
        {
            CurrentTrack = SelectedTracks[0];
            LoadTrackData(CurrentTrack);
        }
        else if (IsMultiEdit)
        {
            LoadCommonData();
        }
    }

    [RelayCommand]
    private async Task SaveTagsAsync()
    {
        if (SelectedTracks.Count == 0)
            return;

        IsSaving = true;
        StatusMessage = "Saving tags...";
        
        try
        {
            if (IsMultiEdit)
            {
                await ApplyChangesToTracks();
                var updated = await _tagEditorService.UpdateMultipleTracksTagsAsync(SelectedTracks, 
                    new Progress<int>(p => Progress = p));
                StatusMessage = $"Updated {updated} of {SelectedTracks.Count} tracks";
            }
            else if (CurrentTrack != null)
            {
                await ApplyChangesToTrack(CurrentTrack);
                var success = await _tagEditorService.UpdateTrackTagsAsync(CurrentTrack);
                StatusMessage = success ? "Tags saved successfully" : "Failed to save tags";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsSaving = false;
        }
    }

    [RelayCommand]
    private async Task AutoFillFromMusicBrainzAsync()
    {
        if (CurrentTrack == null || IsMultiEdit)
            return;

        StatusMessage = "Fetching metadata...";
        
        try
        {
            var metadata = await _metadataFetcherService.EnrichTrackMetadataAsync(CurrentTrack);
            if (metadata != null)
            {
                await _tagEditorService.AutoFillTagsFromMetadataAsync(CurrentTrack, metadata);
                LoadTrackData(CurrentTrack);
                StatusMessage = "Auto-filled from MusicBrainz";
            }
            else
            {
                StatusMessage = "No metadata found";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void SelectCoverArt()
    {
        // This will be handled in the code-behind with FileOpenPicker
    }

    private void LoadTrackData(Track track)
    {
        Title = track.Title;
        Artist = track.Artist?.Name ?? string.Empty;
        Album = track.Album?.Title ?? string.Empty;
        Year = track.Year;
        Genre = track.Genre ?? string.Empty;
        TrackNumber = track.TrackNumber;
        CoverArtPath = track.CoverArtPath ?? string.Empty;
    }

    private void LoadCommonData()
    {
        // Load common values, leave different ones empty
        var firstTrack = SelectedTracks[0];
        
        Title = SelectedTracks.All(t => t.Title == firstTrack.Title) ? firstTrack.Title : string.Empty;
        Artist = SelectedTracks.All(t => t.Artist?.Name == firstTrack.Artist?.Name) ? firstTrack.Artist?.Name ?? string.Empty : string.Empty;
        Album = SelectedTracks.All(t => t.Album?.Title == firstTrack.Album?.Title) ? firstTrack.Album?.Title ?? string.Empty : string.Empty;
        Year = SelectedTracks.All(t => t.Year == firstTrack.Year) ? firstTrack.Year : null;
        Genre = SelectedTracks.All(t => t.Genre == firstTrack.Genre) ? firstTrack.Genre ?? string.Empty : string.Empty;
        TrackNumber = null; // Don't set track number for multi-edit
    }

    private async void ApplyChangesToTracks()
    {
        foreach (var track in SelectedTracks)
        {
            await ApplyChangesToTrack(track);
        }
    }

    private async void ApplyChangesToTrack(Track track)
    {
        if (!string.IsNullOrEmpty(Title))
            track.Title = Title;
            
        if (!string.IsNullOrEmpty(Artist))
        {
            var artist = await _musicLibraryService.GetOrCreateArtistAsync(Artist);
            track.ArtistId = artist?.Id;
            track.Artist = artist;
        }
        
        if (!string.IsNullOrEmpty(Album))
        {
            var album = await _musicLibraryService.GetOrCreateAlbumAsync(Album, track.ArtistId, Year);
            track.AlbumId = album?.Id;
            track.Album = album;
        }
        
        if (Year.HasValue)
            track.Year = Year;
        if (!string.IsNullOrEmpty(Genre))
            track.Genre = Genre;
        if (TrackNumber.HasValue)
            track.TrackNumber = TrackNumber;
        if (!string.IsNullOrEmpty(CoverArtPath))
            track.CoverArtPath = CoverArtPath;
    }
}