using Microsoft.UI.Xaml.Controls;
using MusicPlayer.ViewModels;

namespace MusicPlayer.Views;

public sealed partial class TrackListView : UserControl
{
    public TrackListViewModel ViewModel { get; }

    public TrackListView()
    {
        this.InitializeComponent();
        ViewModel = App.GetService<TrackListViewModel>();
        this.DataContext = ViewModel;
    }

    private void TracksListView_DoubleTapped(object sender, Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e)
    {
        if (TracksListView.SelectedItem is Models.Track track)
        {
            ViewModel.PlayTrackCommand.Execute(track);
        }
    }

    private void TracksListView_SelectionChanged(object sender, Microsoft.UI.Xaml.Controls.SelectionChangedEventArgs e)
    {
        // Sync selected tracks
        ViewModel.SelectedTracks.Clear();
        foreach (var item in TracksListView.SelectedItems)
        {
            if (item is Models.Track track)
            {
                ViewModel.SelectedTracks.Add(track);
            }
        }
        
        if (TracksListView.SelectedItem is Models.Track selectedTrack)
        {
            ViewModel.ShowDetailsCommand.Execute(selectedTrack);
        }
    }

    private void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        ViewModel.FilterTracks(args.QueryText);
    }

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            ViewModel.FilterTracks(sender.Text);
        }
    }

    private void SortButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        // Show sort menu (simplified - can be enhanced with Flyout)
        ViewModel.SortAsync("Title");
    }
}

