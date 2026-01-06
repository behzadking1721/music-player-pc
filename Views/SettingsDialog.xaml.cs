using Microsoft.UI.Xaml.Controls;
using MusicPlayer.ViewModels;
using MusicPlayer.Views;

namespace MusicPlayer.Views;

public sealed partial class SettingsDialog : ContentDialog
{
    public SettingsDialog(SettingsViewModel viewModel)
    {
        this.InitializeComponent();
        SettingsViewControl.ViewModel = viewModel;
        SettingsViewControl.DataContext = viewModel;
    }
}