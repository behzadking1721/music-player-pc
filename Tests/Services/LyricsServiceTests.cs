using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using MusicPlayer.Models;
using MusicPlayer.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MusicPlayerPC.Tests.Services
{
    public class LyricsServiceTests : IDisposable
    {
        private readonly Mock<IMusicLibraryService> _mockMusicLibraryService;
        private readonly Mock<ILogger<LyricsService>> _mockLogger;
        private readonly Mock<HttpMessageHandler> _mockHttpHandler;
        private readonly HttpClient _mockHttpClient;
        private readonly LyricsService _lyricsService;

        public LyricsServiceTests()
        {
            _mockMusicLibraryService = new Mock<IMusicLibraryService>();
            _mockLogger = new Mock<ILogger<LyricsService>>();
            _mockHttpHandler = new Mock<HttpMessageHandler>();
            _mockHttpClient = new HttpClient(_mockHttpHandler.Object);

            _lyricsService = new LyricsService(_mockMusicLibraryService.Object, _mockLogger.Object);
            InjectMockHttpClient();
        }

        private void InjectMockHttpClient()
        {
            var httpClientField = typeof(LyricsService).GetField("_httpClient",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            httpClientField?.SetValue(_lyricsService, _mockHttpClient);
        }

        [Fact]
        public async Task FetchLyricsAsync_LRCLibSuccess_ShouldReturnLyrics()
        {
            // Arrange
            var artist = "Test Artist";
            var title = "Test Song";
            var duration = 180;

            var lrcLibResponse = @"{
                ""plainLyrics"": ""Line 1\nLine 2\nLine 3"",
                ""syncedLyrics"": ""[00:10.00]Line 1\n[00:20.00]Line 2\n[00:30.00]Line 3""
            }";

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("lrclib.net")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(lrcLibResponse)
                });

            // Act
            var result = await _lyricsService.FetchLyricsAsync(artist, title, duration);

            // Assert
            result.Should().NotBeNull();
            result.IsAvailable.Should().BeTrue();
            result.Source.Should().Be("LRCLib");
            result.PlainLyrics.Should().Be("Line 1\nLine 2\nLine 3");
            result.SyncedLyrics.Should().Be("[00:10.00]Line 1\n[00:20.00]Line 2\n[00:30.00]Line 3");
        }

        [Fact]
        public async Task FetchLyricsAsync_LRCLibFailMusixmatchFallback_ShouldReturnMusixmatchResult()
        {
            // Arrange
            var artist = "Test Artist";
            var title = "Test Song";
            var duration = 180;

            // LRCLib fails
            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("lrclib.net")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.NotFound
                });

            // Musixmatch returns something
            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("musixmatch.com")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent("response with lyrics_body")
                });

            // Act
            var result = await _lyricsService.FetchLyricsAsync(artist, title, duration);

            // Assert
            result.Should().NotBeNull();
            result.Source.Should().Be("Musixmatch");
        }

        [Fact]
        public async Task FetchLyricsAsync_BothServicesFail_ShouldReturnNotAvailable()
        {
            // Arrange
            var artist = "Test Artist";
            var title = "Test Song";
            var duration = 180;

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.NotFound
                });

            // Act
            var result = await _lyricsService.FetchLyricsAsync(artist, title, duration);

            // Assert
            result.Should().NotBeNull();
            result.IsAvailable.Should().BeFalse();
            result.Source.Should().Be("None");
        }

        [Fact]
        public async Task FetchLyricsAsync_WithTimeout_ShouldReturnNull()
        {
            // Arrange
            var artist = "Test Artist";
            var title = "Test Song";
            var duration = 180;

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new TaskCanceledException("Request timeout"));

            // Act
            var result = await _lyricsService.FetchLyricsAsync(artist, title, duration);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task FetchLyricsAsync_WithCancellation_ShouldThrowOperationCanceledException()
        {
            // Arrange
            var artist = "Test Artist";
            var title = "Test Song";
            var duration = 180;
            var cts = new CancellationTokenSource();
            cts.Cancel();

            // Act & Assert
            await _lyricsService.Invoking(s => s.FetchLyricsAsync(artist, title, duration, cts.Token))
                .Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task ParseLrcLyricsAsync_WithValidLRC_ShouldParseCorrectly()
        {
            // Arrange
            var lrcContent = @"[00:10.00]First line
[00:20.50]Second line
[01:05.25]Third line";

            // Act
            var result = await _lyricsService.ParseLrcLyricsAsync(lrcContent);

            // Assert
            result.Should().HaveCount(3);
            result[0].Timestamp.Should().Be(TimeSpan.FromSeconds(10));
            result[0].Text.Should().Be("First line");
            result[1].Timestamp.Should().Be(TimeSpan.FromMilliseconds(20500));
            result[1].Text.Should().Be("Second line");
            result[2].Timestamp.Should().Be(TimeSpan.FromMilliseconds(65250));
            result[2].Text.Should().Be("Third line");
        }

        [Fact]
        public async Task ParseLrcLyricsAsync_WithUnorderedTimestamps_ShouldSortByTimestamp()
        {
            // Arrange
            var lrcContent = @"[00:30.00]Third line
[00:10.00]First line
[00:20.00]Second line";

            // Act
            var result = await _lyricsService.ParseLrcLyricsAsync(lrcContent);

            // Assert
            result.Should().HaveCount(3);
            result[0].Text.Should().Be("First line");
            result[1].Text.Should().Be("Second line");
            result[2].Text.Should().Be("Third line");
            result.Should().BeInAscendingOrder(l => l.Timestamp);
        }

        [Fact]
        public async Task ParseLrcLyricsAsync_WithDuplicateTimestamps_ShouldIncludeAll()
        {
            // Arrange
            var lrcContent = @"[00:10.00]First line
[00:10.00]Duplicate timestamp
[00:20.00]Second line";

            // Act
            var result = await _lyricsService.ParseLrcLyricsAsync(lrcContent);

            // Assert
            result.Should().HaveCount(3);
            result.Where(l => l.Timestamp == TimeSpan.FromSeconds(10)).Should().HaveCount(2);
        }

        [Fact]
        public async Task ParseLrcLyricsAsync_WithEmptyLines_ShouldIgnoreEmptyLines()
        {
            // Arrange
            var lrcContent = @"[00:10.00]First line

[00:20.00]Second line
   
[00:30.00]Third line";

            // Act
            var result = await _lyricsService.ParseLrcLyricsAsync(lrcContent);

            // Assert
            result.Should().HaveCount(3);
            result.All(l => !string.IsNullOrWhiteSpace(l.Text)).Should().BeTrue();
        }

        [Fact]
        public async Task ParseLrcLyricsAsync_WithInvalidTimestamps_ShouldIgnoreInvalidLines()
        {
            // Arrange
            var lrcContent = @"[00:10.00]Valid line
Invalid line without timestamp
[invalid:timestamp]Invalid timestamp format
[00:20.00]Another valid line";

            // Act
            var result = await _lyricsService.ParseLrcLyricsAsync(lrcContent);

            // Assert
            result.Should().HaveCount(2);
            result[0].Text.Should().Be("Valid line");
            result[1].Text.Should().Be("Another valid line");
        }

        [Fact]
        public async Task ParseLrcLyricsAsync_WithEmptyContent_ShouldReturnEmptyList()
        {
            // Act
            var result = await _lyricsService.ParseLrcLyricsAsync("");

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task ParseLrcLyricsAsync_WithNullContent_ShouldReturnEmptyList()
        {
            // Act
            var result = await _lyricsService.ParseLrcLyricsAsync(null);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task GetCurrentLrcLineAsync_WithValidPosition_ShouldReturnCorrectLine()
        {
            // Arrange
            var lrcLines = new List<LrcLine>
            {
                new LrcLine { Timestamp = TimeSpan.FromSeconds(10), Text = "First line" },
                new LrcLine { Timestamp = TimeSpan.FromSeconds(20), Text = "Second line" },
                new LrcLine { Timestamp = TimeSpan.FromSeconds(30), Text = "Third line" }
            };

            // Act & Assert
            var result1 = await _lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(5));
            result1.Should().BeNull(); // Before first timestamp

            var result2 = await _lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(15));
            result2.Should().NotBeNull();
            result2.Text.Should().Be("First line");

            var result3 = await _lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(25));
            result3.Should().NotBeNull();
            result3.Text.Should().Be("Second line");

            var result4 = await _lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(35));
            result4.Should().NotBeNull();
            result4.Text.Should().Be("Third line"); // After last timestamp
        }

        [Fact]
        public async Task GetCurrentLrcLineAsync_WithExactTimestamp_ShouldReturnExactLine()
        {
            // Arrange
            var lrcLines = new List<LrcLine>
            {
                new LrcLine { Timestamp = TimeSpan.FromSeconds(10), Text = "First line" },
                new LrcLine { Timestamp = TimeSpan.FromSeconds(20), Text = "Second line" }
            };

            // Act
            var result = await _lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(20));

            // Assert
            result.Should().NotBeNull();
            result.Text.Should().Be("Second line");
        }

        [Fact]
        public async Task GetCurrentLrcLineAsync_WithEmptyList_ShouldReturnNull()
        {
            // Arrange
            var lrcLines = new List<LrcLine>();

            // Act
            var result = await _lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(10));

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetCurrentLrcLineAsync_WithNullList_ShouldReturnNull()
        {
            // Act
            var result = await _lyricsService.GetCurrentLrcLineAsync(null, TimeSpan.FromSeconds(10));

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetCachedLyricsAsync_WithValidTrack_ShouldReturnCachedLyrics()
        {
            // Arrange
            var trackId = 1;
            var track = new Track
            {
                Id = trackId,
                PlainLyrics = "Cached plain lyrics",
                SyncedLyrics = "[00:10.00]Cached synced lyrics",
                LyricsSource = "Cache"
            };

            _mockMusicLibraryService.Setup(m => m.GetTrackByIdAsync(trackId))
                .ReturnsAsync(track);

            // Act
            var result = await _lyricsService.GetCachedLyricsAsync(trackId);

            // Assert
            result.Should().NotBeNull();
            result.IsAvailable.Should().BeTrue();
            result.PlainLyrics.Should().Be("Cached plain lyrics");
            result.SyncedLyrics.Should().Be("[00:10.00]Cached synced lyrics");
            result.Source.Should().Be("Cache");
        }

        [Fact]
        public async Task GetCachedLyricsAsync_WithNoLyrics_ShouldReturnNull()
        {
            // Arrange
            var trackId = 1;
            var track = new Track
            {
                Id = trackId,
                PlainLyrics = null,
                SyncedLyrics = null
            };

            _mockMusicLibraryService.Setup(m => m.GetTrackByIdAsync(trackId))
                .ReturnsAsync(track);

            // Act
            var result = await _lyricsService.GetCachedLyricsAsync(trackId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetCachedLyricsAsync_WithNonExistentTrack_ShouldReturnNull()
        {
            // Arrange
            var trackId = 999;

            _mockMusicLibraryService.Setup(m => m.GetTrackByIdAsync(trackId))
                .ReturnsAsync((Track)null);

            // Act
            var result = await _lyricsService.GetCachedLyricsAsync(trackId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task SaveLyricsToTrackAsync_WithValidLyrics_ShouldUpdateTrack()
        {
            // Arrange
            var trackId = 1;
            var track = new Track { Id = trackId };
            var lyrics = new LyricsResult
            {
                PlainLyrics = "New plain lyrics",
                SyncedLyrics = "[00:10.00]New synced lyrics",
                Source = "LRCLib",
                IsAvailable = true
            };

            _mockMusicLibraryService.Setup(m => m.GetTrackByIdAsync(trackId))
                .ReturnsAsync(track);

            // Act
            await _lyricsService.SaveLyricsToTrackAsync(trackId, lyrics);

            // Assert
            track.PlainLyrics.Should().Be("New plain lyrics");
            track.SyncedLyrics.Should().Be("[00:10.00]New synced lyrics");
            track.LyricsSource.Should().Be("LRCLib");
            track.LyricsLastUpdated.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

            _mockMusicLibraryService.Verify(m => m.UpdateTrackAsync(track), Times.Once);
        }

        [Fact]
        public async Task SaveLyricsToTrackAsync_WithNonExistentTrack_ShouldNotThrow()
        {
            // Arrange
            var trackId = 999;
            var lyrics = new LyricsResult { PlainLyrics = "Test lyrics" };

            _mockMusicLibraryService.Setup(m => m.GetTrackByIdAsync(trackId))
                .ReturnsAsync((Track)null);

            // Act & Assert
            await _lyricsService.Invoking(s => s.SaveLyricsToTrackAsync(trackId, lyrics))
                .Should().NotThrowAsync();
        }

        [Fact]
        public async Task FetchLyricsAsync_WithCorruptedLRCResponse_ShouldHandleGracefully()
        {
            // Arrange
            var artist = "Test Artist";
            var title = "Test Song";
            var duration = 180;

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("lrclib.net")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent("invalid json response")
                });

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("musixmatch.com")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.NotFound
                });

            // Act
            var result = await _lyricsService.FetchLyricsAsync(artist, title, duration);

            // Assert
            result.Should().NotBeNull();
            result.IsAvailable.Should().BeFalse();
        }

        [Fact]
        public async Task ParseLrcLyricsAsync_WithMultipleTimestampsPerLine_ShouldParseFirstTimestamp()
        {
            // Arrange
            var lrcContent = @"[00:10.00][00:15.00]Line with multiple timestamps
[00:20.00]Normal line";

            // Act
            var result = await _lyricsService.ParseLrcLyricsAsync(lrcContent);

            // Assert
            result.Should().HaveCount(2);
            result[0].Timestamp.Should().Be(TimeSpan.FromSeconds(10));
            result[0].Text.Should().Be("[00:15.00]Line with multiple timestamps");
        }

        [Fact]
        public async Task GetCurrentLrcLineAsync_BinarySearchPerformance_ShouldHandleLargeLists()
        {
            // Arrange
            var lrcLines = new List<LrcLine>();
            for (int i = 0; i < 10000; i++)
            {
                lrcLines.Add(new LrcLine
                {
                    Timestamp = TimeSpan.FromSeconds(i),
                    Text = $"Line {i}"
                });
            }

            // Act
            var startTime = DateTime.UtcNow;
            var result = await _lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(5000));
            var endTime = DateTime.UtcNow;

            // Assert
            result.Should().NotBeNull();
            result.Text.Should().Be("Line 5000");
            (endTime - startTime).Should().BeLessThan(TimeSpan.FromMilliseconds(100)); // Should be very fast with binary search
        }

        [Fact]
        public async Task FetchLyricsAsync_WithRetryLogic_ShouldRetryOnFailure()
        {
            // Arrange
            var artist = "Test Artist";
            var title = "Test Song";
            var duration = 180;
            var callCount = 0;

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("lrclib.net")),
                    ItExpr.IsAny<CancellationToken>())
                .Returns(() =>
                {
                    callCount++;
                    if (callCount < 3)
                    {
                        throw new HttpRequestException("Network error");
                    }
                    return Task.FromResult(new HttpResponseMessage
                    {
                        StatusCode = HttpStatusCode.OK,
                        Content = new StringContent(@"{""plainLyrics"": ""Success after retry""}")
                    });
                });

            // Act
            var result = await _lyricsService.FetchLyricsAsync(artist, title, duration);

            // Assert
            callCount.Should().Be(3);
            result.Should().NotBeNull();
            result.PlainLyrics.Should().Be("Success after retry");
        }

        public void Dispose()
        {
            _mockHttpClient?.Dispose();
        }
    }
}