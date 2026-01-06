using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using MusicPlayer.Models;
using MusicPlayer.Services;
using MusicPlayer.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MusicPlayerPC.Tests.ViewModels
{
    public class MainViewModelTests : IDisposable
    {
        private readonly Mock<IAudioPlayerService> _mockAudioPlayerService;
        private readonly Mock<IMusicLibraryService> _mockMusicLibraryService;
        private readonly Mock<IScanService> _mockScanService;
        private readonly Mock<IMetadataFetcherService> _mockMetadataFetcherService;
        private readonly Mock<ISettingsService> _mockSettingsService;
        private readonly Mock<ILogger<MainViewModel>> _mockLogger;
        private readonly MainViewModel _viewModel;
        private readonly List<Track> _testTracks;

        public MainViewModelTests()
        {
            _mockAudioPlayerService = new Mock<IAudioPlayerService>();
            _mockMusicLibraryService = new Mock<IMusicLibraryService>();
            _mockScanService = new Mock<IScanService>();
            _mockMetadataFetcherService = new Mock<IMetadataFetcherService>();
            _mockSettingsService = new Mock<ISettingsService>();
            _mockLogger = new Mock<ILogger<MainViewModel>>();

            _testTracks = CreateTestTracks();
            SetupMockServices();
            
            // Create ViewModel with mocked services
            _viewModel = CreateMainViewModel();
        }

        private List<Track> CreateTestTracks()
        {
            return new List<Track>
            {
                new Track
                {
                    Id = 1,
                    Title = "Test Song 1",
                    Artist = new Artist { Id = 1, Name = "Test Artist 1" },
                    Album = new Album { Id = 1, Title = "Test Album 1" },
                    FilePath = "C:\\Music\\song1.mp3",
                    Duration = TimeSpan.FromMinutes(3.5)
                },
                new Track
                {
                    Id = 2,
                    Title = "Test Song 2",
                    Artist = new Artist { Id = 2, Name = "Test Artist 2" },
                    Album = new Album { Id = 2, Title = "Test Album 2" },
                    FilePath = "C:\\Music\\song2.mp3",
                    Duration = TimeSpan.FromMinutes(4.2)
                },
                new Track
                {
                    Id = 3,
                    Title = "Test Song 3",
                    Artist = new Artist { Id = 3, Name = "Test Artist 3" },
                    Album = new Album { Id = 3, Title = "Test Album 3" },
                    FilePath = "C:\\Music\\song3.mp3",
                    Duration = TimeSpan.FromMinutes(2.8)
                }
            };
        }

        private void SetupMockServices()
        {
            _mockMusicLibraryService.Setup(m => m.GetAllTracksAsync())
                .ReturnsAsync(_testTracks);

            _mockMusicLibraryService.Setup(m => m.SearchTracksAsync(It.IsAny<string>()))
                .ReturnsAsync((string query) => _testTracks.Where(t => 
                    t.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    t.Artist.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList());

            _mockAudioPlayerService.Setup(a => a.PlayAsync(It.IsAny<Track>()))
                .Returns(Task.CompletedTask);

            _mockAudioPlayerService.Setup(a => a.PlayAsync())
                .Returns(Task.CompletedTask);

            _mockAudioPlayerService.Setup(a => a.PauseAsync())
                .Returns(Task.CompletedTask);

            _mockAudioPlayerService.Setup(a => a.StopAsync())
                .Returns(Task.CompletedTask);

            _mockAudioPlayerService.Setup(a => a.NextAsync())
                .Returns(Task.CompletedTask);

            _mockAudioPlayerService.Setup(a => a.PreviousAsync())
                .Returns(Task.CompletedTask);

            _mockMetadataFetcherService.Setup(m => m.EnrichTrackMetadataAsync(It.IsAny<Track>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MusicBrainzMetadata { Title = "Enriched Title" });

            _mockMetadataFetcherService.Setup(m => m.EnrichTracksAsync(It.IsAny<IEnumerable<Track>>(), It.IsAny<IProgress<EnrichmentProgress>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(3);
        }

        private MainViewModel CreateMainViewModel()
        {
            // Mock App.GetService calls
            var mockServiceProvider = new Mock<IServiceProvider>();
            mockServiceProvider.Setup(sp => sp.GetService(typeof(IAudioPlayerService)))
                .Returns(_mockAudioPlayerService.Object);
            mockServiceProvider.Setup(sp => sp.GetService(typeof(IMusicLibraryService)))
                .Returns(_mockMusicLibraryService.Object);
            mockServiceProvider.Setup(sp => sp.GetService(typeof(IScanService)))
                .Returns(_mockScanService.Object);
            mockServiceProvider.Setup(sp => sp.GetService(typeof(IMetadataFetcherService)))
                .Returns(_mockMetadataFetcherService.Object);
            mockServiceProvider.Setup(sp => sp.GetService(typeof(ISettingsService)))
                .Returns(_mockSettingsService.Object);

            // Create ViewModel using reflection to inject mocked services
            var viewModel = new MainViewModel();
            
            // Use reflection to set private fields
            var audioPlayerField = typeof(MainViewModel).GetField("_audioPlayerService", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            audioPlayerField?.SetValue(viewModel, _mockAudioPlayerService.Object);

            var musicLibraryField = typeof(MainViewModel).GetField("_musicLibraryService",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            musicLibraryField?.SetValue(viewModel, _mockMusicLibraryService.Object);

            var scanServiceField = typeof(MainViewModel).GetField("_scanService",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            scanServiceField?.SetValue(viewModel, _mockScanService.Object);

            var metadataFetcherField = typeof(MainViewModel).GetField("_metadataFetcherService",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            metadataFetcherField?.SetValue(viewModel, _mockMetadataFetcherService.Object);

            var settingsServiceField = typeof(MainViewModel).GetField("_settingsService",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            settingsServiceField?.SetValue(viewModel, _mockSettingsService.Object);

            return viewModel;
        }

        [Fact]
        public void Constructor_ShouldInitializeWithDefaultValues()
        {
            // Assert
            _viewModel.Title.Should().Be("Music Player");
            _viewModel.Tracks.Should().NotBeNull();
            _viewModel.SelectedTrack.Should().BeNull();
            _viewModel.SearchQuery.Should().BeEmpty();
            _viewModel.IsLoading.Should().BeFalse();
            _viewModel.StatusMessage.Should().BeEmpty();
            _viewModel.IsEnriching.Should().BeFalse();
            _viewModel.EnrichmentStatus.Should().BeEmpty();
            _viewModel.EnrichmentProgress.Should().Be(0);
        }

        [Fact]
        public async Task LoadLibraryAsync_ShouldLoadTracksFromService()
        {
            // Act
            await _viewModel.LoadLibraryCommand.ExecuteAsync(null);

            // Assert
            _viewModel.Tracks.Should().HaveCount(3);
            _viewModel.Tracks.Should().Contain(t => t.Title == "Test Song 1");
            _viewModel.Tracks.Should().Contain(t => t.Title == "Test Song 2");
            _viewModel.Tracks.Should().Contain(t => t.Title == "Test Song 3");
            _viewModel.StatusMessage.Should().Be("Loaded 3 tracks");
            _viewModel.IsLoading.Should().BeFalse();

            _mockMusicLibraryService.Verify(m => m.GetAllTracksAsync(), Times.AtLeastOnce);
        }

        [Fact]
        public async Task LoadLibraryAsync_WithServiceException_ShouldHandleError()
        {
            // Arrange
            _mockMusicLibraryService.Setup(m => m.GetAllTracksAsync())
                .ThrowsAsync(new InvalidOperationException("Service error"));

            // Act
            await _viewModel.LoadLibraryCommand.ExecuteAsync(null);

            // Assert
            _viewModel.StatusMessage.Should().Contain("Error loading library");
            _viewModel.IsLoading.Should().BeFalse();
        }

        [Fact]
        public async Task SearchAsync_WithValidQuery_ShouldFilterTracks()
        {
            // Arrange
            _viewModel.SearchQuery = "Test Song 1";

            // Act
            await _viewModel.SearchCommand.ExecuteAsync("Test Song 1");

            // Assert
            _viewModel.Tracks.Should().HaveCount(1);
            _viewModel.Tracks.First().Title.Should().Be("Test Song 1");
            _viewModel.StatusMessage.Should().Be("Found 1 tracks");

            _mockMusicLibraryService.Verify(m => m.SearchTracksAsync("Test Song 1"), Times.Once);
        }

        [Fact]
        public async Task SearchAsync_WithEmptyQuery_ShouldLoadAllTracks()
        {
            // Act
            await _viewModel.SearchCommand.ExecuteAsync("");

            // Assert
            _mockMusicLibraryService.Verify(m => m.GetAllTracksAsync(), Times.AtLeastOnce);
        }

        [Fact]
        public async Task SearchAsync_WithNullQuery_ShouldLoadAllTracks()
        {
            // Act
            await _viewModel.SearchCommand.ExecuteAsync(null);

            // Assert
            _mockMusicLibraryService.Verify(m => m.GetAllTracksAsync(), Times.AtLeastOnce);
        }

        [Fact]
        public async Task PlayTrackAsync_WithValidTrack_ShouldCallAudioPlayerService()
        {
            // Arrange
            var track = _testTracks.First();

            // Act
            await _viewModel.PlayTrackCommand.ExecuteAsync(track);

            // Assert
            _mockAudioPlayerService.Verify(a => a.PlayAsync(track), Times.Once);
            _viewModel.StatusMessage.Should().Be($"Playing: {track.Title}");
        }

        [Fact]
        public async Task PlayTrackAsync_WithNullTrack_ShouldNotCallService()
        {
            // Act
            await _viewModel.PlayTrackCommand.ExecuteAsync(null);

            // Assert
            _mockAudioPlayerService.Verify(a => a.PlayAsync(It.IsAny<Track>()), Times.Never);
        }

        [Fact]
        public async Task PlayTrackAsync_WithServiceException_ShouldHandleError()
        {
            // Arrange
            var track = _testTracks.First();
            _mockAudioPlayerService.Setup(a => a.PlayAsync(track))
                .ThrowsAsync(new InvalidOperationException("Playback error"));

            // Act
            await _viewModel.PlayTrackCommand.ExecuteAsync(track);

            // Assert
            _viewModel.StatusMessage.Should().Contain("Error playing track");
        }

        [Fact]
        public async Task RefreshAsync_ShouldReloadLibrary()
        {
            // Act
            await _viewModel.RefreshCommand.ExecuteAsync(null);

            // Assert
            _mockMusicLibraryService.Verify(m => m.GetAllTracksAsync(), Times.AtLeastOnce);
        }

        [Fact]
        public async Task EnrichSelectedTrackAsync_WithValidTrack_ShouldEnrichMetadata()
        {
            // Arrange
            _viewModel.SelectedTrack = _testTracks.First();

            // Act
            await _viewModel.EnrichSelectedTrackCommand.ExecuteAsync(null);

            // Assert
            _mockMetadataFetcherService.Verify(m => m.EnrichTrackMetadataAsync(_testTracks.First(), It.IsAny<CancellationToken>()), Times.Once);
            _mockMusicLibraryService.Verify(m => m.UpdateTrackAsync(_testTracks.First()), Times.Once);
            _viewModel.EnrichmentStatus.Should().Be("Metadata enriched successfully");
            _viewModel.EnrichmentProgress.Should().Be(100);
            _viewModel.IsEnriching.Should().BeFalse();
        }

        [Fact]
        public async Task EnrichSelectedTrackAsync_WithNullTrack_ShouldNotEnrich()
        {
            // Arrange
            _viewModel.SelectedTrack = null;

            // Act
            await _viewModel.EnrichSelectedTrackCommand.ExecuteAsync(null);

            // Assert
            _mockMetadataFetcherService.Verify(m => m.EnrichTrackMetadataAsync(It.IsAny<Track>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task EnrichSelectedTrackAsync_WithServiceFailure_ShouldHandleError()
        {
            // Arrange
            _viewModel.SelectedTrack = _testTracks.First();
            _mockMetadataFetcherService.Setup(m => m.EnrichTrackMetadataAsync(It.IsAny<Track>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((MusicBrainzMetadata)null);

            // Act
            await _viewModel.EnrichSelectedTrackCommand.ExecuteAsync(null);

            // Assert
            _viewModel.EnrichmentStatus.Should().Be("Failed to enrich metadata");
            _viewModel.IsEnriching.Should().BeFalse();
        }

        [Fact]
        public async Task EnrichAllTracksAsync_ShouldEnrichAllTracks()
        {
            // Act
            await _viewModel.EnrichAllTracksCommand.ExecuteAsync(null);

            // Assert
            _mockMetadataFetcherService.Verify(m => m.EnrichTracksAsync(
                It.IsAny<IEnumerable<Track>>(), 
                It.IsAny<IProgress<EnrichmentProgress>>(), 
                It.IsAny<CancellationToken>()), Times.Once);
            
            _viewModel.EnrichmentStatus.Should().Be("Enrichment complete: 3 tracks enriched");
            _viewModel.EnrichmentProgress.Should().Be(100);
            _viewModel.IsEnriching.Should().BeFalse();
        }

        [Fact]
        public async Task EnrichAllTracksAsync_WithServiceException_ShouldHandleError()
        {
            // Arrange
            _mockMetadataFetcherService.Setup(m => m.EnrichTracksAsync(
                It.IsAny<IEnumerable<Track>>(), 
                It.IsAny<IProgress<EnrichmentProgress>>(), 
                It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Enrichment error"));

            // Act
            await _viewModel.EnrichAllTracksCommand.ExecuteAsync(null);

            // Assert
            _viewModel.EnrichmentStatus.Should().Contain("Error:");
            _viewModel.IsEnriching.Should().BeFalse();
        }

        [Fact]
        public void SelectedTrack_PropertyChanged_ShouldRaiseEvent()
        {
            // Arrange
            var propertyChangedRaised = false;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.SelectedTrack))
                    propertyChangedRaised = true;
            };

            // Act
            _viewModel.SelectedTrack = _testTracks.First();

            // Assert
            propertyChangedRaised.Should().BeTrue();
            _viewModel.SelectedTrack.Should().Be(_testTracks.First());
        }

        [Fact]
        public void SearchQuery_PropertyChanged_ShouldRaiseEvent()
        {
            // Arrange
            var propertyChangedRaised = false;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.SearchQuery))
                    propertyChangedRaised = true;
            };

            // Act
            _viewModel.SearchQuery = "test query";

            // Assert
            propertyChangedRaised.Should().BeTrue();
            _viewModel.SearchQuery.Should().Be("test query");
        }

        [Fact]
        public void IsLoading_PropertyChanged_ShouldRaiseEvent()
        {
            // Arrange
            var propertyChangedRaised = false;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.IsLoading))
                    propertyChangedRaised = true;
            };

            // Act
            _viewModel.IsLoading = true;

            // Assert
            propertyChangedRaised.Should().BeTrue();
            _viewModel.IsLoading.Should().BeTrue();
        }

        [Fact]
        public void Commands_ShouldNotBeNull()
        {
            // Assert
            _viewModel.LoadLibraryCommand.Should().NotBeNull();
            _viewModel.ScanFolderCommand.Should().NotBeNull();
            _viewModel.SearchCommand.Should().NotBeNull();
            _viewModel.PlayTrackCommand.Should().NotBeNull();
            _viewModel.RefreshCommand.Should().NotBeNull();
            _viewModel.EnrichSelectedTrackCommand.Should().NotBeNull();
            _viewModel.EnrichAllTracksCommand.Should().NotBeNull();
            _viewModel.OpenTagEditorCommand.Should().NotBeNull();
            _viewModel.OpenSettingsCommand.Should().NotBeNull();
        }

        [Fact]
        public async Task ConcurrentCommandExecution_ShouldHandleCorrectly()
        {
            // Arrange
            var tasks = new[]
            {
                _viewModel.LoadLibraryCommand.ExecuteAsync(null),
                _viewModel.RefreshCommand.ExecuteAsync(null),
                _viewModel.SearchCommand.ExecuteAsync("test")
            };

            // Act & Assert
            await Task.WhenAll(tasks).Should().NotThrowAsync();
        }

        [Fact]
        public async Task LoadLibrary_ThenSearch_ShouldMaintainConsistency()
        {
            // Act
            await _viewModel.LoadLibraryCommand.ExecuteAsync(null);
            var initialCount = _viewModel.Tracks.Count;

            await _viewModel.SearchCommand.ExecuteAsync("Test Song 1");
            var searchCount = _viewModel.Tracks.Count;

            await _viewModel.SearchCommand.ExecuteAsync("");
            var finalCount = _viewModel.Tracks.Count;

            // Assert
            initialCount.Should().Be(3);
            searchCount.Should().Be(1);
            finalCount.Should().Be(3);
        }

        [Fact]
        public async Task EnrichmentProgress_ShouldUpdateDuringEnrichment()
        {
            // Arrange
            var progressReports = new List<int>();
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.EnrichmentProgress))
                    progressReports.Add(_viewModel.EnrichmentProgress);
            };

            // Setup progress callback
            _mockMetadataFetcherService.Setup(m => m.EnrichTracksAsync(
                It.IsAny<IEnumerable<Track>>(), 
                It.IsAny<IProgress<EnrichmentProgress>>(), 
                It.IsAny<CancellationToken>()))
                .Callback<IEnumerable<Track>, IProgress<EnrichmentProgress>, CancellationToken>(
                    (tracks, progress, ct) =>
                    {
                        progress?.Report(new EnrichmentProgress 
                        { 
                            TotalTracks = 3, 
                            ProcessedTracks = 1, 
                            SuccessfulTracks = 1,
                            IsComplete = false 
                        });
                        progress?.Report(new EnrichmentProgress 
                        { 
                            TotalTracks = 3, 
                            ProcessedTracks = 3, 
                            SuccessfulTracks = 3,
                            IsComplete = true 
                        });
                    })
                .ReturnsAsync(3);

            // Act
            await _viewModel.EnrichAllTracksCommand.ExecuteAsync(null);

            // Assert
            progressReports.Should().Contain(33); // 1/3 * 100
            progressReports.Should().Contain(100); // 3/3 * 100
        }

        [Fact]
        public async Task ScanFolderAsync_ShouldShowPlaceholderMessage()
        {
            // Act
            await _viewModel.ScanFolderCommand.ExecuteAsync(null);

            // Assert
            _viewModel.StatusMessage.Should().Be("Folder scanning will be implemented in next phase");
            _viewModel.IsLoading.Should().BeFalse();
        }

        [Fact]
        public void AllProperties_ShouldImplementINotifyPropertyChanged()
        {
            // Arrange
            var propertyNames = new[]
            {
                nameof(_viewModel.Title),
                nameof(_viewModel.Tracks),
                nameof(_viewModel.SelectedTrack),
                nameof(_viewModel.SearchQuery),
                nameof(_viewModel.IsLoading),
                nameof(_viewModel.StatusMessage),
                nameof(_viewModel.IsEnriching),
                nameof(_viewModel.EnrichmentStatus),
                nameof(_viewModel.EnrichmentProgress)
            };

            foreach (var propertyName in propertyNames)
            {
                var eventRaised = false;
                _viewModel.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == propertyName)
                        eventRaised = true;
                };

                // Act - Change property value
                switch (propertyName)
                {
                    case nameof(_viewModel.Title):
                        _viewModel.Title = "New Title";
                        break;
                    case nameof(_viewModel.SelectedTrack):
                        _viewModel.SelectedTrack = _testTracks.First();
                        break;
                    case nameof(_viewModel.SearchQuery):
                        _viewModel.SearchQuery = "new query";
                        break;
                    case nameof(_viewModel.IsLoading):
                        _viewModel.IsLoading = true;
                        break;
                    case nameof(_viewModel.StatusMessage):
                        _viewModel.StatusMessage = "new status";
                        break;
                    case nameof(_viewModel.IsEnriching):
                        _viewModel.IsEnriching = true;
                        break;
                    case nameof(_viewModel.EnrichmentStatus):
                        _viewModel.EnrichmentStatus = "new enrichment status";
                        break;
                    case nameof(_viewModel.EnrichmentProgress):
                        _viewModel.EnrichmentProgress = 50;
                        break;
                }

                // Assert
                eventRaised.Should().BeTrue($"PropertyChanged should be raised for {propertyName}");
            }
        }

        public void Dispose()
        {
            // Cleanup if needed
        }
    }
}