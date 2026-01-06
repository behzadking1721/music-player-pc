using Microsoft.UI.Xaml.Controls;
using MusicPlayer.Models;
using MusicPlayer.ViewModels;
using Windows.Storage.Pickers;

namespace MusicPlayer.Views;

public sealed partial class PlaylistManagementView : UserControl
{
    public PlaylistManagementViewModel ViewModel { get; }

    public PlaylistManagementView()
    {
        this.InitializeComponent();
        ViewModel = App.GetService<PlaylistManagementViewModel>();
        DataContext = ViewModel;
        
        Loaded += (s, e) => ViewModel.LoadPlaylistsCommand.Execute(null);
    }

    private string GetPlaylistTitle(string? playlistName)
    {
        return string.IsNullOrEmpty(playlistName) ? "Select a playlist" : playlistName;
    }

    private string GetTrackCount(int count)
    {
        return count == 1 ? "1 track" : $"{count} tracks";
    }

    private bool IsStatusVisible(string statusMessage)
    {
        return !string.IsNullOrEmpty(statusMessage);
    }

    private async void ImportPlaylist_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".m3u");
        picker.FileTypeFilter.Add(".m3u8");
        picker.FileTypeFilter.Add(".pls");
        picker.FileTypeFilter.Add(".xspf");

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.GetService<MainWindow>());
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var file = await picker.PickSingleFileAsync();
        if (file != null)
        {
            await ViewModel.ImportPlaylistCommand.ExecuteAsync(file.Path);
        }
    }

    private async void ExportPlaylist_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (ViewModel.SelectedPlaylist == null)
            return;

        var picker = new FileSavePicker();
        picker.FileTypeChoices.Add("M3U Playlist", new[] { ".m3u" });
        picker.FileTypeChoices.Add("M3U8 Playlist", new[] { ".m3u8" });
        picker.FileTypeChoices.Add("PLS Playlist", new[] { ".pls" });
        picker.FileTypeChoices.Add("XSPF Playlist", new[] { ".xspf" });
        picker.SuggestedFileName = ViewModel.SelectedPlaylist.Name;

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.GetService<MainWindow>());
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var file = await picker.PickSaveFileAsync();
        if (file != null)
        {
            var format = Path.GetExtension(file.Path).ToLowerInvariant() switch
            {
                ".m3u" => PlaylistFormat.M3U,
                ".m3u8" => PlaylistFormat.M3U8,
                ".pls" => PlaylistFormat.PLS,
                ".xspf" => PlaylistFormat.XSPF,
                _ => PlaylistFormat.M3U
            };

            await ViewModel.ExportPlaylistCommand.ExecuteAsync((file.Path, format));
        }
    }
}