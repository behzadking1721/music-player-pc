using Microsoft.UI.Xaml.Controls;
using MusicPlayer.ViewModels;

namespace MusicPlayer.Views;

public sealed partial class SettingsView : UserControl
{
    public SettingsViewModel ViewModel { get; }

    public SettingsView(SettingsViewModel viewModel)
    {
        this.InitializeComponent();
        ViewModel = viewModel;
        DataContext = viewModel;
    }
}