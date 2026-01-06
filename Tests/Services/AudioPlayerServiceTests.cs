using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using MusicPlayer.Models;
using MusicPlayer.Services;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MusicPlayerPC.Tests.Services
{
    public class AudioPlayerServiceTests : IDisposable
    {
        private readonly Mock<ILogger<AudioPlayerService>> _mockLogger;
        private readonly Mock<IMusicLibraryService> _mockMusicLibraryService;
        private readonly AudioPlayerService _audioPlayerService;
        private readonly string _testAudioFile;
        private readonly string _invalidAudioFile;
        private readonly Track _testTrack;
        private readonly Track _invalidTrack;

        public AudioPlayerServiceTests()
        {
            _mockLogger = new Mock<ILogger<AudioPlayerService>>();
            _mockMusicLibraryService = new Mock<IMusicLibraryService>();
            _audioPlayerService = new AudioPlayerService(_mockLogger.Object, _mockMusicLibraryService.Object);

            // Create test audio files
            _testAudioFile = Path.GetTempFileName() + ".wav";
            _invalidAudioFile = Path.GetTempFileName() + ".wav";
            
            CreateTestWaveFile(_testAudioFile);
            File.WriteAllText(_invalidAudioFile, "invalid audio data");

            _testTrack = new Track
            {
                Id = 1,
                Title = "Test Track",
                Artist = "Test Artist",
                FilePath = _testAudioFile,
                Duration = TimeSpan.FromSeconds(5)
            };

            _invalidTrack = new Track
            {
                Id = 2,
                Title = "Invalid Track",
                Artist = "Test Artist",
                FilePath = _invalidAudioFile,
                Duration = TimeSpan.FromSeconds(5)
            };
        }

        private void CreateTestWaveFile(string filePath)
        {
            var sampleRate = 44100;
            var duration = TimeSpan.FromSeconds(5);
            var samples = (int)(sampleRate * duration.TotalSeconds);
            
            using var writer = new WaveFileWriter(filePath, new WaveFormat(sampleRate, 16, 1));
            for (int i = 0; i < samples; i++)
            {
                var sample = (short)(Math.Sin(2 * Math.PI * 440 * i / sampleRate) * short.MaxValue * 0.1);
                writer.WriteSample(sample);
            }
        }

        [Fact]
        public void Constructor_ShouldInitializeWithDefaultValues()
        {
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Stopped);
            _audioPlayerService.CurrentTrack.Should().BeNull();
            _audioPlayerService.Position.Should().Be(TimeSpan.Zero);
            _audioPlayerService.Duration.Should().Be(TimeSpan.Zero);
            _audioPlayerService.Volume.Should().Be(0.5f);
            _audioPlayerService.IsShuffle.Should().BeFalse();
            _audioPlayerService.RepeatMode.Should().Be(RepeatMode.None);
            _audioPlayerService.Queue.Should().BeEmpty();
            _audioPlayerService.CurrentPlaylist.Should().BeNull();
        }

        [Fact]
        public async Task PlayAsync_WithValidTrack_ShouldStartPlayback()
        {
            // Arrange
            var stateChangedEvents = new List<PlayerStateChangedEventArgs>();
            var trackChangedEvents = new List<Track>();
            
            _audioPlayerService.StateChanged += (s, e) => stateChangedEvents.Add(e);
            _audioPlayerService.TrackChanged += (s, e) => trackChangedEvents.Add(e);

            // Act
            await _audioPlayerService.PlayAsync(_testTrack);
            await Task.Delay(100); // Allow time for async operations

            // Assert
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Playing);
            _audioPlayerService.CurrentTrack.Should().BeEquivalentTo(_testTrack);
            stateChangedEvents.Should().NotBeEmpty();
            trackChangedEvents.Should().Contain(_testTrack);
        }

        [Fact]
        public async Task PlayAsync_WithNullTrack_ShouldNotStartPlayback()
        {
            // Act
            await _audioPlayerService.PlayAsync(null);

            // Assert
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Stopped);
            _audioPlayerService.CurrentTrack.Should().BeNull();
        }

        [Fact]
        public async Task PlayAsync_WithInvalidFile_ShouldNotStartPlayback()
        {
            // Act
            await _audioPlayerService.PlayAsync(_invalidTrack);

            // Assert
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Stopped);
        }

        [Fact]
        public async Task PlayAsync_WithNonExistentFile_ShouldNotStartPlayback()
        {
            // Arrange
            var nonExistentTrack = new Track
            {
                Id = 3,
                Title = "Non-existent",
                FilePath = "non-existent-file.mp3"
            };

            // Act
            await _audioPlayerService.PlayAsync(nonExistentTrack);

            // Assert
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Stopped);
        }

        [Fact]
        public async Task PauseAsync_WhenPlaying_ShouldPausePlayback()
        {
            // Arrange
            await _audioPlayerService.PlayAsync(_testTrack);
            await Task.Delay(100);

            // Act
            await _audioPlayerService.PauseAsync();

            // Assert
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Paused);
        }

        [Fact]
        public async Task PlayAsync_WhenPaused_ShouldResumePlayback()
        {
            // Arrange
            await _audioPlayerService.PlayAsync(_testTrack);
            await Task.Delay(100);
            await _audioPlayerService.PauseAsync();

            // Act
            await _audioPlayerService.PlayAsync();

            // Assert
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Playing);
        }

        [Fact]
        public async Task StopAsync_WhenPlaying_ShouldStopPlayback()
        {
            // Arrange
            await _audioPlayerService.PlayAsync(_testTrack);
            await Task.Delay(100);

            // Act
            await _audioPlayerService.StopAsync();

            // Assert
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Stopped);
        }

        [Fact]
        public async Task SeekAsync_WithValidPosition_ShouldUpdatePosition()
        {
            // Arrange
            await _audioPlayerService.PlayAsync(_testTrack);
            await Task.Delay(100);
            var seekPosition = TimeSpan.FromSeconds(2);

            // Act
            await _audioPlayerService.SeekAsync(seekPosition);
            await Task.Delay(50);

            // Assert
            _audioPlayerService.Position.Should().BeCloseTo(seekPosition, TimeSpan.FromMilliseconds(100));
        }

        [Fact]
        public async Task SetQueueAsync_WithTracks_ShouldUpdateQueue()
        {
            // Arrange
            var tracks = new List<Track> { _testTrack };
            var queueChangedFired = false;
            _audioPlayerService.QueueChanged += (s, e) => queueChangedFired = true;

            // Act
            await _audioPlayerService.SetQueueAsync(tracks);

            // Assert
            _audioPlayerService.Queue.Should().HaveCount(1);
            _audioPlayerService.Queue.First().Should().BeEquivalentTo(_testTrack);
            queueChangedFired.Should().BeTrue();
        }

        [Fact]
        public async Task AddToQueueAsync_WithTrack_ShouldAddToQueue()
        {
            // Arrange
            var queueChangedFired = false;
            _audioPlayerService.QueueChanged += (s, e) => queueChangedFired = true;

            // Act
            await _audioPlayerService.AddToQueueAsync(_testTrack);

            // Assert
            _audioPlayerService.Queue.Should().HaveCount(1);
            _audioPlayerService.Queue.First().Should().BeEquivalentTo(_testTrack);
            queueChangedFired.Should().BeTrue();
        }

        [Fact]
        public async Task AddToQueueAsync_WithMultipleTracks_ShouldAddAllToQueue()
        {
            // Arrange
            var track2 = new Track { Id = 2, Title = "Track 2", FilePath = _testAudioFile };
            var tracks = new List<Track> { _testTrack, track2 };

            // Act
            await _audioPlayerService.AddToQueueAsync(tracks);

            // Assert
            _audioPlayerService.Queue.Should().HaveCount(2);
        }

        [Fact]
        public async Task InsertInQueueAsync_WithValidIndex_ShouldInsertAtCorrectPosition()
        {
            // Arrange
            var track2 = new Track { Id = 2, Title = "Track 2", FilePath = _testAudioFile };
            await _audioPlayerService.AddToQueueAsync(_testTrack);

            // Act
            await _audioPlayerService.InsertInQueueAsync(0, track2);

            // Assert
            _audioPlayerService.Queue.Should().HaveCount(2);
            _audioPlayerService.Queue.First().Should().BeEquivalentTo(track2);
        }

        [Fact]
        public async Task RemoveFromQueueAsync_WithValidIndex_ShouldRemoveTrack()
        {
            // Arrange
            await _audioPlayerService.AddToQueueAsync(_testTrack);

            // Act
            await _audioPlayerService.RemoveFromQueueAsync(0);

            // Assert
            _audioPlayerService.Queue.Should().BeEmpty();
        }

        [Fact]
        public async Task RemoveFromQueueAsync_WithInvalidIndex_ShouldNotThrow()
        {
            // Arrange
            await _audioPlayerService.AddToQueueAsync(_testTrack);

            // Act & Assert
            await _audioPlayerService.Invoking(s => s.RemoveFromQueueAsync(-1))
                .Should().NotThrowAsync();
            await _audioPlayerService.Invoking(s => s.RemoveFromQueueAsync(10))
                .Should().NotThrowAsync();
        }

        [Fact]
        public async Task ClearQueueAsync_ShouldEmptyQueue()
        {
            // Arrange
            await _audioPlayerService.AddToQueueAsync(_testTrack);

            // Act
            await _audioPlayerService.ClearQueueAsync();

            // Assert
            _audioPlayerService.Queue.Should().BeEmpty();
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Stopped);
        }

        [Fact]
        public async Task NextAsync_WithEmptyQueue_ShouldNotThrow()
        {
            // Act & Assert
            await _audioPlayerService.Invoking(s => s.NextAsync())
                .Should().NotThrowAsync();
        }

        [Fact]
        public async Task NextAsync_WithMultipleTracks_ShouldAdvanceToNext()
        {
            // Arrange
            var track2 = new Track { Id = 2, Title = "Track 2", FilePath = _testAudioFile };
            var tracks = new List<Track> { _testTrack, track2 };
            await _audioPlayerService.SetQueueAsync(tracks, 0);
            await Task.Delay(100);

            // Act
            await _audioPlayerService.NextAsync();
            await Task.Delay(100);

            // Assert
            _audioPlayerService.CurrentTrack?.Id.Should().Be(2);
        }

        [Fact]
        public async Task PreviousAsync_WithEmptyQueue_ShouldNotThrow()
        {
            // Act & Assert
            await _audioPlayerService.Invoking(s => s.PreviousAsync())
                .Should().NotThrowAsync();
        }

        [Fact]
        public async Task PreviousAsync_WithMultipleTracks_ShouldGoToPrevious()
        {
            // Arrange
            var track2 = new Track { Id = 2, Title = "Track 2", FilePath = _testAudioFile };
            var tracks = new List<Track> { _testTrack, track2 };
            await _audioPlayerService.SetQueueAsync(tracks, 1);
            await Task.Delay(100);

            // Act
            await _audioPlayerService.PreviousAsync();
            await Task.Delay(100);

            // Assert
            _audioPlayerService.CurrentTrack?.Id.Should().Be(1);
        }

        [Fact]
        public void Volume_SetValidValue_ShouldUpdateVolume()
        {
            // Act
            _audioPlayerService.Volume = 0.8f;

            // Assert
            _audioPlayerService.Volume.Should().Be(0.8f);
        }

        [Fact]
        public void Volume_SetInvalidValue_ShouldClampToValidRange()
        {
            // Act & Assert
            _audioPlayerService.Volume = -0.5f;
            _audioPlayerService.Volume.Should().Be(0.0f);

            _audioPlayerService.Volume = 1.5f;
            _audioPlayerService.Volume.Should().Be(1.0f);
        }

        [Fact]
        public void IsShuffle_SetValue_ShouldUpdateProperty()
        {
            // Arrange
            var queueChangedFired = false;
            _audioPlayerService.QueueChanged += (s, e) => queueChangedFired = true;

            // Act
            _audioPlayerService.IsShuffle = true;

            // Assert
            _audioPlayerService.IsShuffle.Should().BeTrue();
            queueChangedFired.Should().BeTrue();
        }

        [Fact]
        public void RepeatMode_SetValue_ShouldUpdateProperty()
        {
            // Arrange
            var queueChangedFired = false;
            _audioPlayerService.QueueChanged += (s, e) => queueChangedFired = true;

            // Act
            _audioPlayerService.RepeatMode = RepeatMode.All;

            // Assert
            _audioPlayerService.RepeatMode.Should().Be(RepeatMode.All);
            queueChangedFired.Should().BeTrue();
        }

        [Fact]
        public async Task ShuffleQueueAsync_WithMultipleTracks_ShouldReorderTracks()
        {
            // Arrange
            var tracks = Enumerable.Range(1, 10)
                .Select(i => new Track { Id = i, Title = $"Track {i}", FilePath = _testAudioFile })
                .ToList();
            await _audioPlayerService.SetQueueAsync(tracks);
            var originalOrder = _audioPlayerService.Queue.Select(t => t.Id).ToList();

            // Act
            await _audioPlayerService.ShuffleQueueAsync();

            // Assert
            var shuffledOrder = _audioPlayerService.Queue.Select(t => t.Id).ToList();
            shuffledOrder.Should().NotEqual(originalOrder);
            shuffledOrder.Should().HaveCount(originalOrder.Count);
            shuffledOrder.Should().Contain(originalOrder);
        }

        [Fact]
        public async Task ShuffleQueueAsync_WithSingleTrack_ShouldNotChange()
        {
            // Arrange
            await _audioPlayerService.AddToQueueAsync(_testTrack);

            // Act
            await _audioPlayerService.ShuffleQueueAsync();

            // Assert
            _audioPlayerService.Queue.Should().HaveCount(1);
            _audioPlayerService.Queue.First().Should().BeEquivalentTo(_testTrack);
        }

        [Fact]
        public async Task LoadPlaylistAsync_WithNullPlaylist_ShouldNotThrow()
        {
            // Act & Assert
            await _audioPlayerService.Invoking(s => s.LoadPlaylistAsync(null))
                .Should().NotThrowAsync();
        }

        [Fact]
        public async Task LoadPlaylistAsync_WithValidPlaylist_ShouldLoadTracks()
        {
            // Arrange
            var playlist = new Playlist { Id = 1, Name = "Test Playlist" };
            var tracks = new List<Track> { _testTrack };
            _mockMusicLibraryService.Setup(m => m.GetPlaylistTracksAsync(1))
                .ReturnsAsync(tracks);

            // Act
            await _audioPlayerService.LoadPlaylistAsync(playlist);

            // Assert
            _audioPlayerService.CurrentPlaylist.Should().BeEquivalentTo(playlist);
            _audioPlayerService.Queue.Should().HaveCount(1);
        }

        [Fact]
        public async Task SaveQueueToPlaylistAsync_WithNullPlaylist_ShouldNotThrow()
        {
            // Act & Assert
            await _audioPlayerService.Invoking(s => s.SaveQueueToPlaylistAsync(null))
                .Should().NotThrowAsync();
        }

        [Fact]
        public async Task ConcurrentOperations_ShouldNotThrow()
        {
            // Arrange
            var tasks = new List<Task>();

            // Act
            for (int i = 0; i < 10; i++)
            {
                tasks.Add(_audioPlayerService.AddToQueueAsync(_testTrack));
                tasks.Add(_audioPlayerService.PlayAsync());
                tasks.Add(_audioPlayerService.PauseAsync());
                tasks.Add(_audioPlayerService.StopAsync());
            }

            // Assert
            await Task.WhenAll(tasks).Should().NotThrowAsync();
        }

        [Fact]
        public async Task ProgressChanged_WhenPlaying_ShouldFireEvents()
        {
            // Arrange
            var progressEvents = new List<PlaybackProgressEventArgs>();
            _audioPlayerService.ProgressChanged += (s, e) => progressEvents.Add(e);

            // Act
            await _audioPlayerService.PlayAsync(_testTrack);
            await Task.Delay(500); // Allow time for progress events

            // Assert
            progressEvents.Should().NotBeEmpty();
        }

        [Fact]
        public async Task RepeatMode_One_ShouldRepeatCurrentTrack()
        {
            // Arrange
            _audioPlayerService.RepeatMode = RepeatMode.One;
            await _audioPlayerService.SetQueueAsync(new[] { _testTrack });
            await Task.Delay(100);

            // Simulate track ending by seeking to end
            await _audioPlayerService.SeekAsync(_audioPlayerService.Duration.Subtract(TimeSpan.FromMilliseconds(100)));
            await Task.Delay(200);

            // Assert - track should still be playing (repeated)
            _audioPlayerService.CurrentTrack.Should().BeEquivalentTo(_testTrack);
        }

        [Fact]
        public async Task NextAsync_WithShuffle_ShouldSelectRandomTrack()
        {
            // Arrange
            var tracks = Enumerable.Range(1, 5)
                .Select(i => new Track { Id = i, Title = $"Track {i}", FilePath = _testAudioFile })
                .ToList();
            await _audioPlayerService.SetQueueAsync(tracks, 0);
            _audioPlayerService.IsShuffle = true;

            var selectedTracks = new HashSet<int>();

            // Act - call NextAsync multiple times
            for (int i = 0; i < 10; i++)
            {
                await _audioPlayerService.NextAsync();
                await Task.Delay(50);
                if (_audioPlayerService.CurrentTrack != null)
                {
                    selectedTracks.Add(_audioPlayerService.CurrentTrack.Id);
                }
            }

            // Assert - should have selected different tracks
            selectedTracks.Should().HaveCountGreaterThan(1);
        }

        [Fact]
        public void Dispose_ShouldCleanupResources()
        {
            // Act
            _audioPlayerService.Dispose();

            // Assert
            _audioPlayerService.CurrentState.Should().Be(PlaybackState.Stopped);
        }

        [Fact]
        public void Dispose_CalledMultipleTimes_ShouldNotThrow()
        {
            // Act & Assert
            _audioPlayerService.Dispose();
            _audioPlayerService.Invoking(s => s.Dispose()).Should().NotThrow();
        }

        public void Dispose()
        {
            _audioPlayerService?.Dispose();
            
            if (File.Exists(_testAudioFile))
                File.Delete(_testAudioFile);
            if (File.Exists(_invalidAudioFile))
                File.Delete(_invalidAudioFile);
        }
    }
}