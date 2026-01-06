using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicPlayer.Models;
using MusicPlayer.Services;

namespace MusicPlayer.ViewModels;

public partial class PlaylistManagementViewModel : ObservableObject
{
    private readonly IMusicLibraryService _musicLibraryService;
    private readonly IPlaylistService _playlistService;

    [ObservableProperty]
    private ObservableCollection<Playlist> playlists = new();

    [ObservableProperty]
    private Playlist? selectedPlaylist;

    [ObservableProperty]
    private ObservableCollection<Track> playlistTracks = new();

    [ObservableProperty]
    private string newPlaylistName = string.Empty;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    public PlaylistManagementViewModel(IMusicLibraryService musicLibraryService, IPlaylistService playlistService)
    {
        _musicLibraryService = musicLibraryService;
        _playlistService = playlistService;
    }

    partial void OnSelectedPlaylistChanged(Playlist? value)
    {
        if (value != null)
        {
            LoadPlaylistTracksCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task LoadPlaylistsAsync()
    {
        IsLoading = true;
        try
        {
            var allPlaylists = await _musicLibraryService.GetAllPlaylistsAsync();
            Playlists.Clear();
            foreach (var playlist in allPlaylists)
            {
                Playlists.Add(playlist);
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading playlists: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task CreatePlaylistAsync()
    {
        if (string.IsNullOrWhiteSpace(NewPlaylistName))
            return;

        try
        {
            var playlist = new Playlist
            {
                Name = NewPlaylistName,
                DateCreated = DateTime.UtcNow,
                DateModified = DateTime.UtcNow
            };

            await _musicLibraryService.CreatePlaylistAsync(playlist);
            NewPlaylistName = string.Empty;
            await LoadPlaylistsAsync();
            StatusMessage = "Playlist created successfully";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error creating playlist: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task DeletePlaylistAsync()
    {
        if (SelectedPlaylist == null)
            return;

        try
        {
            await _musicLibraryService.DeletePlaylistAsync(SelectedPlaylist.Id);
            await LoadPlaylistsAsync();
            StatusMessage = "Playlist deleted successfully";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error deleting playlist: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task LoadPlaylistTracksAsync()
    {
        if (SelectedPlaylist == null)
            return;

        try
        {
            var tracks = await _musicLibraryService.GetPlaylistTracksAsync(SelectedPlaylist.Id);
            PlaylistTracks.Clear();
            foreach (var track in tracks)
            {
                PlaylistTracks.Add(track);
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading tracks: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task RemoveTrackFromPlaylistAsync(Track track)
    {
        if (SelectedPlaylist == null || track == null)
            return;

        try
        {
            await _musicLibraryService.RemoveTrackFromPlaylistAsync(SelectedPlaylist.Id, track.Id);
            PlaylistTracks.Remove(track);
            StatusMessage = "Track removed from playlist";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error removing track: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ImportPlaylistAsync(string filePath)
    {
        try
        {
            var playlist = await _playlistService.ImportPlaylistAsync(filePath);
            if (playlist != null)
            {
                await LoadPlaylistsAsync();
                StatusMessage = $"Imported playlist: {playlist.Name}";
            }
            else
            {
                StatusMessage = "Failed to import playlist";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error importing playlist: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ExportPlaylistAsync(string filePath, PlaylistFormat format)
    {
        if (SelectedPlaylist == null)
            return;

        try
        {
            var success = await _playlistService.ExportPlaylistAsync(SelectedPlaylist.Id, filePath, format);
            StatusMessage = success ? "Playlist exported successfully" : "Failed to export playlist";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error exporting playlist: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task AddTracksToPlaylistAsync(IEnumerable<Track> tracks)
    {
        if (SelectedPlaylist == null)
            return;

        try
        {
            var position = PlaylistTracks.Count;
            foreach (var track in tracks)
            {
                await _musicLibraryService.AddTrackToPlaylistAsync(SelectedPlaylist.Id, track.Id, position++);
                PlaylistTracks.Add(track);
            }
            StatusMessage = $"Added {tracks.Count()} tracks to playlist";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error adding tracks: {ex.Message}";
        }
    }
}