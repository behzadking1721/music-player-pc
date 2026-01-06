using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicPlayer.Models;
using MusicPlayer.Services;
using MusicPlayer.Views;
using MusicPlayer.ViewModels;

namespace MusicPlayer.ViewModels;

public partial class TrackListViewModel : ObservableObject
{
    private readonly IAudioPlayerService _audioPlayerService;
    private readonly IMusicLibraryService _musicLibraryService;
    private List<Track> _allTracks = new();

    [ObservableProperty]
    private ObservableCollection<Track> tracks = new();

    [ObservableProperty]
    private Track? selectedTrack;

    [ObservableProperty]
    private string sortBy = "Title";

    [ObservableProperty]
    private bool isAscending = true;

    [ObservableProperty]
    private ObservableCollection<Track> selectedTracks = new();

    public TrackListViewModel()
    {
        _audioPlayerService = App.GetService<IAudioPlayerService>();
        _musicLibraryService = App.GetService<IMusicLibraryService>();
        
        // Load tracks on initialization
        LoadTracksCommand.Execute(null);
    }

    [RelayCommand]
    private async Task LoadTracksAsync()
    {
        try
        {
            var allTracks = await _musicLibraryService.GetAllTracksAsync();
            _allTracks = allTracks.ToList();
            SortTracks();
        }
        catch (Exception ex)
        {
            // Handle error
            System.Diagnostics.Debug.WriteLine($"Error loading tracks: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task PlayTrackAsync(Track? track)
    {
        if (track == null) return;

        try
        {
            await _audioPlayerService.PlayAsync(track);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error playing track: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task AddToQueueAsync(Track? track)
    {
        if (track == null) return;

        try
        {
            await _audioPlayerService.AddToQueueAsync(track);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error adding to queue: {ex.Message}");
        }
    }

    [RelayCommand]
    private void SortAsync(string? sortBy)
    {
        if (string.IsNullOrEmpty(sortBy)) return;

        if (SortBy == sortBy)
        {
            IsAscending = !IsAscending;
        }
        else
        {
            SortBy = sortBy;
            IsAscending = true;
        }

        SortTracks();
    }

    [RelayCommand]
    private void ShowDetailsAsync(Track? track)
    {
        SelectedTrack = track;
        // Also update MainViewModel's SelectedTrack
        var mainViewModel = App.GetService<MainViewModel>();
        mainViewModel.SelectedTrack = track;
    }

    public void FilterTracks(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            SortTracks();
            return;
        }

        var filtered = _allTracks.Where(t =>
            t.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            (t.Artist?.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
            (t.Album?.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)
        ).ToList();

        IEnumerable<Track> sorted = SortBy switch
        {
            "Title" => filtered.OrderBy(t => t.Title),
            "Artist" => filtered.OrderBy(t => t.Artist?.Name ?? string.Empty),
            "Album" => filtered.OrderBy(t => t.Album?.Title ?? string.Empty),
            "Duration" => filtered.OrderBy(t => t.Duration),
            _ => filtered.OrderBy(t => t.Title)
        };

        if (!IsAscending)
        {
            sorted = sorted.Reverse();
        }

        Tracks.Clear();
        foreach (var track in sorted)
        {
            Tracks.Add(track);
        }
    }

    private void SortTracks()
    {
        IEnumerable<Track> sorted = SortBy switch
        {
            "Title" => _allTracks.OrderBy(t => t.Title),
            "Artist" => _allTracks.OrderBy(t => t.Artist?.Name ?? string.Empty),
            "Album" => _allTracks.OrderBy(t => t.Album?.Title ?? string.Empty),
            "Duration" => _allTracks.OrderBy(t => t.Duration),
            _ => _allTracks.OrderBy(t => t.Title)
        };

        if (!IsAscending)
        {
            sorted = sorted.Reverse();
        }

        Tracks.Clear();
        foreach (var track in sorted)
        {
            Tracks.Add(track);
        }
    }

    [RelayCommand]
    private async Task EditTagsAsync()
    {
        var tracksToEdit = SelectedTracks.Count > 0 ? SelectedTracks.ToList() : 
                          SelectedTrack != null ? new List<Track> { SelectedTrack } : new List<Track>();
        
        if (tracksToEdit.Count == 0)
            return;

        var tagEditorViewModel = App.GetService<TagEditorViewModel>();
        var dialog = new TagEditorDialog(tagEditorViewModel);
        
        tagEditorViewModel.LoadTracksCommand.Execute(tracksToEdit);
        await dialog.ShowAsync();
        
        // Refresh tracks after editing
        await LoadTracksAsync();
    }

    [RelayCommand]
    private async Task AddToPlaylistAsync(Playlist playlist)
    {
        var tracksToAdd = SelectedTracks.Count > 0 ? SelectedTracks.ToList() : 
                         SelectedTrack != null ? new List<Track> { SelectedTrack } : new List<Track>();
        
        if (tracksToAdd.Count == 0)
            return;

        try
        {
            var position = 0;
            foreach (var track in tracksToAdd)
            {
                await _musicLibraryService.AddTrackToPlaylistAsync(playlist.Id, track.Id, position++);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error adding to playlist: {ex.Message}");
        }
    }
}

