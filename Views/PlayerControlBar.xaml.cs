using Microsoft.UI.Xaml.Controls;
using MusicPlayer.Models;
using MusicPlayer.ViewModels;

namespace MusicPlayer.Views;

public sealed partial class PlayerControlBar : UserControl
{
    public PlayerControlViewModel ViewModel { get; }

    public PlayerControlBar()
    {
        this.InitializeComponent();
        ViewModel = App.GetService<PlayerControlViewModel>();
        this.DataContext = ViewModel;
        
        // Subscribe to state changes to update icons
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        UpdatePlayPauseIcon();
        UpdateRepeatIcon();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel.CurrentState))
        {
            UpdatePlayPauseIcon();
        }
        else if (e.PropertyName == nameof(ViewModel.RepeatMode))
        {
            UpdateRepeatIcon();
        }
    }

    private void UpdatePlayPauseIcon()
    {
        if (PlayPauseIcon != null)
        {
            PlayPauseIcon.Glyph = ViewModel.CurrentState == PlaybackState.Playing ? "\uE769" : "\uE768";
        }
    }

    private void UpdateRepeatIcon()
    {
        if (RepeatIcon != null)
        {
            RepeatIcon.Glyph = ViewModel.RepeatMode switch
            {
                RepeatMode.None => "\uE8EE",
                RepeatMode.One => "\uE8ED",
                RepeatMode.All => "\uE8EE",
                _ => "\uE8EE"
            };
        }
    }
}

