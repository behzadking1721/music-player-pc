using Microsoft.UI.Xaml.Controls;
using MusicPlayer.Helpers;
using MusicPlayer.ViewModels;

namespace MusicPlayer.Views;

    public sealed partial class TagDetailsPanel : UserControl
    {
        public MainViewModel ViewModel { get; }
        public TrackListViewModel TrackListViewModel { get; }

        public TagDetailsPanel()
        {
            this.InitializeComponent();
            ViewModel = App.GetService<MainViewModel>();
            TrackListViewModel = App.GetService<TrackListViewModel>();
            this.DataContext = ViewModel;

            // Subscribe to property changes to update file size
            ViewModel.PropertyChanged += MainViewModel_PropertyChanged;
            UpdateFileSize();
        }

    private void MainViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel.SelectedTrack))
        {
            UpdateFileSize();
            Bindings.Update();
        }
    }

    private void UpdateFileSize()
    {
        if (ViewModel.SelectedTrack != null)
        {
            FileSizeText.Text = FileSizeHelper.FormatFileSize(ViewModel.SelectedTrack.FileSize);
        }
        else
        {
            FileSizeText.Text = string.Empty;
        }
    }

    private void PlayButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (ViewModel.SelectedTrack != null)
        {
            ViewModel.PlayTrackCommand.Execute(ViewModel.SelectedTrack);
        }
    }

    private void AddToQueueButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (ViewModel.SelectedTrack != null)
        {
            TrackListViewModel.AddToQueueCommand.Execute(ViewModel.SelectedTrack);
        }
    }
}

