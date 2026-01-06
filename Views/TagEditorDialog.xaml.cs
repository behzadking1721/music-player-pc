using Microsoft.UI.Xaml.Controls;
using MusicPlayer.ViewModels;
using Windows.Storage.Pickers;
using Windows.Storage;

namespace MusicPlayer.Views;

public sealed partial class TagEditorDialog : ContentDialog
{
    public TagEditorViewModel ViewModel { get; }

    public TagEditorDialog(TagEditorViewModel viewModel)
    {
        this.InitializeComponent();
        ViewModel = viewModel;
        DataContext = ViewModel;
    }

    private string GetDialogTitle(bool isMultiEdit, int trackCount)
    {
        return isMultiEdit ? $"Edit Multiple Tags ({trackCount} tracks)" : "Edit Tags";
    }

    private bool IsStatusVisible(string statusMessage)
    {
        return !string.IsNullOrEmpty(statusMessage);
    }

    private async void SelectCoverArt()
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".jpg");
        picker.FileTypeFilter.Add(".jpeg");
        picker.FileTypeFilter.Add(".png");
        picker.FileTypeFilter.Add(".bmp");

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.GetService<MainWindow>());
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var file = await picker.PickSingleFileAsync();
        if (file != null)
        {
            ViewModel.CoverArtPath = file.Path;
            
            // Load and display the image
            var bitmap = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage();
            await bitmap.SetSourceAsync(await file.OpenReadAsync());
            CoverArtImage.Source = bitmap;
        }
    }
}