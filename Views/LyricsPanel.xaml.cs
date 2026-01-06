using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MusicPlayer.Models;

namespace MusicPlayer.Views;

public sealed partial class LyricsPanel : UserControl
{
    public static readonly DependencyProperty PlainLyricsProperty =
        DependencyProperty.Register(nameof(PlainLyrics), typeof(string), typeof(LyricsPanel), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty LrcLinesProperty =
        DependencyProperty.Register(nameof(LrcLines), typeof(ObservableCollection<LrcLine>), typeof(LyricsPanel), new PropertyMetadata(null));

    public static readonly DependencyProperty CurrentLineProperty =
        DependencyProperty.Register(nameof(CurrentLine), typeof(LrcLine), typeof(LyricsPanel), new PropertyMetadata(null, OnCurrentLineChanged));

    public static readonly DependencyProperty IsSyncedModeProperty =
        DependencyProperty.Register(nameof(IsSyncedMode), typeof(bool), typeof(LyricsPanel), new PropertyMetadata(false));

    public static readonly DependencyProperty HasLyricsProperty =
        DependencyProperty.Register(nameof(HasLyrics), typeof(bool), typeof(LyricsPanel), new PropertyMetadata(false));

    public string PlainLyrics
    {
        get => (string)GetValue(PlainLyricsProperty);
        set => SetValue(PlainLyricsProperty, value);
    }

    public ObservableCollection<LrcLine> LrcLines
    {
        get => (ObservableCollection<LrcLine>)GetValue(LrcLinesProperty);
        set => SetValue(LrcLinesProperty, value);
    }

    public LrcLine? CurrentLine
    {
        get => (LrcLine?)GetValue(CurrentLineProperty);
        set => SetValue(CurrentLineProperty, value);
    }

    public bool IsSyncedMode
    {
        get => (bool)GetValue(IsSyncedModeProperty);
        set => SetValue(IsSyncedModeProperty, value);
    }

    public bool HasLyrics
    {
        get => (bool)GetValue(HasLyricsProperty);
        set => SetValue(HasLyricsProperty, value);
    }

    public event EventHandler? RefreshRequested;

    public LyricsPanel()
    {
        this.InitializeComponent();
        LrcLines = new ObservableCollection<LrcLine>();
    }

    private int _previousCurrentIndex = -1;

    public void UpdateCurrentLine(TimeSpan position)
    {
        if (LrcLines == null || LrcLines.Count == 0)
            return;

        var currentLine = LrcLines.LastOrDefault(line => line.Timestamp <= position);
        CurrentLine = currentLine;
        
        // Update highlighting
        UpdateLyricsHighlighting();
    }

    private void ScrollToCurrentLine()
    {
        if (CurrentLine == null || LrcLines == null || SyncedLyricsRepeater == null)
            return;

        var index = LrcLines.IndexOf(CurrentLine);
        if (index >= 0)
        {
            try
            {
                var element = SyncedLyricsRepeater.GetOrCreateElement(index);
                if (element != null)
                {
                    element.StartBringIntoView();
                }
            }
            catch { }
        }
    }

    private void UpdateLyricsHighlighting()
    {
        if (SyncedLyricsRepeater?.ItemsSourceView == null || LrcLines == null)
            return;

        var currentIndex = CurrentLine != null ? LrcLines.IndexOf(CurrentLine) : -1;
        
        // Optimize: only update if current line changed
        if (currentIndex == _previousCurrentIndex)
            return;
            
        // Reset previous current line
        if (_previousCurrentIndex >= 0 && _previousCurrentIndex < LrcLines.Count)
        {
            try
            {
                var prevElement = SyncedLyricsRepeater.GetOrCreateElement(_previousCurrentIndex) as TextBlock;
                if (prevElement != null)
                {
                    prevElement.FontWeight = Microsoft.UI.Text.FontWeights.Normal;
                    prevElement.Foreground = Application.Current.Resources["TextFillColorSecondaryBrush"] as Microsoft.UI.Xaml.Media.Brush;
                }
            }
            catch { }
        }
        
        // Highlight current line
        if (currentIndex >= 0)
        {
            try
            {
                var element = SyncedLyricsRepeater.GetOrCreateElement(currentIndex) as TextBlock;
                if (element != null)
                {
                    element.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
                    element.Foreground = Application.Current.Resources["SystemAccentColorBrush"] as Microsoft.UI.Xaml.Media.Brush;
                }
            }
            catch { }
        }
        
        _previousCurrentIndex = currentIndex;
    }

    private void ToggleModeButton_Click(object sender, RoutedEventArgs e)
    {
        if (LrcLines?.Count > 0)
        {
            IsSyncedMode = !IsSyncedMode;
            ToggleModeButton.Content = IsSyncedMode ? "Synced" : "Plain";
            _previousCurrentIndex = -1; // Reset highlight state
        }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshRequested?.Invoke(this, EventArgs.Empty);
    }

    private static void OnCurrentLineChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LyricsPanel panel)
        {
            panel.ScrollToCurrentLine();
            panel.UpdateLyricsHighlighting();
        }
    }
}