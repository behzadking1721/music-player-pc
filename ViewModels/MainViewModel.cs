using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using MusicPlayer.Models;
using MusicPlayer.Services;
using MusicPlayer.Views;
using MusicPlayer.ViewModels;

namespace MusicPlayer.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IAudioPlayerService _audioPlayerService;
    private readonly IMusicLibraryService _musicLibraryService;
    private readonly IScanService _scanService;
    private readonly IMetadataFetcherService _metadataFetcherService;
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private string title = "Music Player";

    [ObservableProperty]
    private ObservableCollection<Track> tracks = new();

    [ObservableProperty]
    private Track? selectedTrack;

    [ObservableProperty]
    private string searchQuery = string.Empty;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool isEnriching;

    [ObservableProperty]
    private string enrichmentStatus = string.Empty;

    [ObservableProperty]
    private int enrichmentProgress;

    public MainViewModel()
    {
        _audioPlayerService = App.GetService<IAudioPlayerService>();
        _musicLibraryService = App.GetService<IMusicLibraryService>();
        _scanService = App.GetService<IScanService>();
        _metadataFetcherService = App.GetService<IMetadataFetcherService>();
        _settingsService = App.GetService<ISettingsService>();

        // Subscribe to events
        _audioPlayerService.TrackChanged += OnTrackChanged;
        _audioPlayerService.QueueChanged += OnQueueChanged;

        // Initialize: Load library asynchronously
        _ = LoadLibraryAsync();
    }

    [RelayCommand]
    private async Task LoadLibraryAsync()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Loading library...";

            var allTracks = await _musicLibraryService.GetAllTracksAsync();
            
            Tracks.Clear();
            foreach (var track in allTracks)
            {
                Tracks.Add(track);
            }

            StatusMessage = $"Loaded {Tracks.Count} tracks";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading library: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ScanFolderAsync()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Selecting folder to scan...";

            // TODO: Use FolderPicker in future phase
            StatusMessage = "Folder scanning will be implemented in next phase";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error scanning folder: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task SearchAsync(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            await LoadLibraryAsync();
            return;
        }

        try
        {
            IsLoading = true;
            StatusMessage = $"Searching for: {query}...";

            var searchResults = await _musicLibraryService.SearchTracksAsync(query);
            
            Tracks.Clear();
            foreach (var track in searchResults)
            {
                Tracks.Add(track);
            }

            StatusMessage = $"Found {Tracks.Count} tracks";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error searching: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task PlayTrackAsync(Track? track)
    {
        if (track == null) return;

        try
        {
            await _audioPlayerService.PlayAsync(track);
            StatusMessage = $"Playing: {track.Title}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error playing track: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadLibraryAsync();
    }

    private void OnTrackChanged(object? sender, Track track)
    {
        // Update UI if needed
    }

    private void OnQueueChanged(object? sender, EventArgs e)
    {
        // Update UI if needed
    }

    [RelayCommand]
    private async Task EnrichSelectedTrackAsync()
    {
        if (SelectedTrack == null) return;

        try
        {
            IsEnriching = true;
            EnrichmentStatus = $"Enriching: {SelectedTrack.Title}...";
            EnrichmentProgress = 0;

            var metadata = await _metadataFetcherService.EnrichTrackMetadataAsync(SelectedTrack);
            if (metadata != null)
            {
                await _musicLibraryService.UpdateTrackAsync(SelectedTrack);
                EnrichmentStatus = "Metadata enriched successfully";
                await LoadLibraryAsync();
            }
            else
            {
                EnrichmentStatus = "Failed to enrich metadata";
            }

            EnrichmentProgress = 100;
        }
        catch (Exception ex)
        {
            EnrichmentStatus = $"Error: {ex.Message}";
        }
        finally
        {
            IsEnriching = false;
        }
    }

    [RelayCommand]
    private async Task EnrichAllTracksAsync()
    {
        try
        {
            IsEnriching = true;
            EnrichmentStatus = "Loading tracks...";
            EnrichmentProgress = 0;

            var allTracks = await _musicLibraryService.GetAllTracksAsync();
            
            // Filter tracks without complete metadata (optional: filter tracks that need enrichment)
            var tracksToEnrich = allTracks.ToList();

            EnrichmentStatus = $"Enriching {tracksToEnrich.Count} tracks...";

            var progress = new Progress<EnrichmentProgress>(progressInfo =>
            {
                EnrichmentProgress = progressInfo.TotalTracks > 0 
                    ? (progressInfo.ProcessedTracks * 100) / progressInfo.TotalTracks 
                    : 0;
                EnrichmentStatus = progressInfo.IsComplete 
                    ? $"Complete: {progressInfo.SuccessfulTracks} successful, {progressInfo.FailedTracks} failed"
                    : $"{progressInfo.ProcessedTracks}/{progressInfo.TotalTracks}: {progressInfo.CurrentTrackTitle}";
            });

            var successful = await _metadataFetcherService.EnrichTracksAsync(tracksToEnrich, progress);

            EnrichmentStatus = $"Enrichment complete: {successful} tracks enriched";
            EnrichmentProgress = 100;

            await LoadLibraryAsync();
        }
        catch (Exception ex)
        {
            EnrichmentStatus = $"Error: {ex.Message}";
        }
        finally
        {
            IsEnriching = false;
        }
    }

    [RelayCommand]
    private async Task OpenTagEditorAsync()
    {
        var tagEditorViewModel = App.GetService<TagEditorViewModel>();
        var dialog = new TagEditorDialog(tagEditorViewModel);
        
        if (SelectedTrack != null)
        {
            tagEditorViewModel.LoadTracksCommand.Execute(new[] { SelectedTrack });
        }
        
        await dialog.ShowAsync();
    }

    [RelayCommand]
    private async Task OpenSettingsAsync()
    {
        var settingsViewModel = App.GetService<SettingsViewModel>();
        var dialog = new SettingsDialog(settingsViewModel);
        await dialog.ShowAsync();
    }
}

