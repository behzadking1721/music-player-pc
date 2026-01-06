using Microsoft.UI.Xaml;
using MusicPlayer.ViewModels;

namespace MusicPlayer
{
    public sealed partial class MainWindow : Window
    {
        private readonly MainViewModel _mainViewModel;
        private readonly TrackListViewModel _trackListViewModel;
        private readonly PlayerControlViewModel _playerControlViewModel;

        public MainViewModel ViewModel => _mainViewModel;

        public MainWindow(
            MainViewModel mainViewModel,
            TrackListViewModel trackListViewModel,
            PlayerControlViewModel playerControlViewModel)
        {
            this.InitializeComponent();
            
            _mainViewModel = mainViewModel;
            _trackListViewModel = trackListViewModel;
            _playerControlViewModel = playerControlViewModel;

            // Set DataContext
            DataContext = _mainViewModel;
            
            // Set DataContext for views
            TrackListView.DataContext = _trackListViewModel;
            TagDetailsPanel.DataContext = _mainViewModel;
            PlayerControlBar.DataContext = _playerControlViewModel;
            LyricsPanel.DataContext = _playerControlViewModel;
            
            // Wire lyrics panel events
            LyricsPanel.RefreshRequested += (s, e) => _playerControlViewModel.RefreshLyricsCommand.Execute(null);
            
            // تنظیمات اولیه پنجره
            Title = "Music Player";
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(null); // برای سفارشی‌سازی title bar در فازهای بعدی

            // Load tracks on startup
            _trackListViewModel.LoadTracksCommand.Execute(null);
        }

        private void SearchBox_QuerySubmitted(Microsoft.UI.Xaml.Controls.AutoSuggestBox sender, Microsoft.UI.Xaml.Controls.AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            _trackListViewModel.FilterTracks(args.QueryText);
        }

        private void SettingsAccelerator_Invoked(Microsoft.UI.Xaml.Input.KeyboardAccelerator sender, Microsoft.UI.Xaml.Input.KeyboardAcceleratorInvokedEventArgs args)
        {
            _mainViewModel.OpenSettingsCommand.Execute(null);
            args.Handled = true;
        }

        protected override void OnKeyDown(Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            var settingsService = App.GetService<MusicPlayer.Services.ISettingsService>();
            if (!settingsService.IsKeyboardNavigationEnabled)
                return;

            var isCtrlPressed = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
            
            if (isCtrlPressed)
            {
                switch (e.Key)
                {
                    case Windows.System.VirtualKey.F:
                        SearchBox.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
                        e.Handled = true;
                        break;
                    case Windows.System.VirtualKey.P:
                        _playerControlViewModel.PlayPauseCommand.Execute(null);
                        e.Handled = true;
                        break;
                    case Windows.System.VirtualKey.Left:
                        _playerControlViewModel.PreviousCommand.Execute(null);
                        e.Handled = true;
                        break;
                    case Windows.System.VirtualKey.Right:
                        _playerControlViewModel.NextCommand.Execute(null);
                        e.Handled = true;
                        break;
                }
            }
            
            base.OnKeyDown(e);
        }
    }
}

