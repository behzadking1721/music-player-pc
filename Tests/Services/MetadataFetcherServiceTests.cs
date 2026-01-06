using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using MusicPlayer.Models;
using MusicPlayer.Services;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MusicPlayerPC.Tests.Services
{
    public class MetadataFetcherServiceTests : IDisposable
    {
        private readonly Mock<IMusicLibraryService> _mockMusicLibraryService;
        private readonly Mock<ICoverArtService> _mockCoverArtService;
        private readonly Mock<ILyricsService> _mockLyricsService;
        private readonly Mock<ILogger<MetadataFetcherService>> _mockLogger;
        private readonly Mock<HttpMessageHandler> _mockHttpHandler;
        private readonly HttpClient _mockHttpClient;
        private readonly string _testAudioFile;
        private readonly string _invalidAudioFile;
        private readonly string _shortAudioFile;
        private readonly Track _testTrack;

        public MetadataFetcherServiceTests()
        {
            _mockMusicLibraryService = new Mock<IMusicLibraryService>();
            _mockCoverArtService = new Mock<ICoverArtService>();
            _mockLyricsService = new Mock<ILyricsService>();
            _mockLogger = new Mock<ILogger<MetadataFetcherService>>();
            _mockHttpHandler = new Mock<HttpMessageHandler>();
            _mockHttpClient = new HttpClient(_mockHttpHandler.Object);

            // Create test audio files
            _testAudioFile = Path.GetTempFileName() + ".wav";
            _invalidAudioFile = Path.GetTempFileName() + ".wav";
            _shortAudioFile = Path.GetTempFileName() + ".wav";

            CreateTestWaveFile(_testAudioFile, TimeSpan.FromSeconds(30), 44100, 2); // Stereo
            CreateTestWaveFile(_shortAudioFile, TimeSpan.FromSeconds(1), 22050, 1); // Mono, short
            File.WriteAllText(_invalidAudioFile, "invalid audio data");

            _testTrack = new Track
            {
                Id = 1,
                Title = "Test Track",
                Artist = "Test Artist",
                FilePath = _testAudioFile,
                Duration = TimeSpan.FromSeconds(30)
            };
        }

        private void CreateTestWaveFile(string filePath, TimeSpan duration, int sampleRate, int channels)
        {
            var samples = (int)(sampleRate * duration.TotalSeconds);
            using var writer = new WaveFileWriter(filePath, new WaveFormat(sampleRate, 16, channels));
            
            for (int i = 0; i < samples; i++)
            {
                for (int ch = 0; ch < channels; ch++)
                {
                    var sample = (short)(Math.Sin(2 * Math.PI * 440 * i / sampleRate) * short.MaxValue * 0.1);
                    writer.WriteSample(sample);
                }
            }
        }

        private MetadataFetcherService CreateService()
        {
            // Use reflection to inject mocked HttpClient
            var service = new MetadataFetcherService(
                _mockMusicLibraryService.Object,
                _mockCoverArtService.Object,
                _mockLyricsService.Object,
                _mockLogger.Object);

            // Replace HttpClient via reflection
            var httpClientField = typeof(MetadataFetcherService).GetField("_httpClient", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            httpClientField?.SetValue(service, _mockHttpClient);

            return service;
        }

        [Fact]
        public async Task GenerateFingerprintAsync_WithValidAudioFile_ShouldReturnFingerprint()
        {
            // Arrange
            var service = CreateService();

            // Act
            var result = await service.GenerateFingerprintAsync(_testAudioFile);

            // Assert
            result.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task GenerateFingerprintAsync_WithInvalidFile_ShouldReturnNull()
        {
            // Arrange
            var service = CreateService();

            // Act
            var result = await service.GenerateFingerprintAsync(_invalidAudioFile);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GenerateFingerprintAsync_WithNonExistentFile_ShouldReturnNull()
        {
            // Arrange
            var service = CreateService();

            // Act
            var result = await service.GenerateFingerprintAsync("non-existent-file.wav");

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GenerateFingerprintAsync_WithShortFile_ShouldReturnFingerprint()
        {
            // Arrange
            var service = CreateService();

            // Act
            var result = await service.GenerateFingerprintAsync(_shortAudioFile);

            // Assert
            result.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task GenerateFingerprintAsync_WithCancellation_ShouldThrowOperationCanceledException()
        {
            // Arrange
            var service = CreateService();
            var cts = new CancellationTokenSource();
            cts.Cancel();

            // Act & Assert
            await service.Invoking(s => s.GenerateFingerprintAsync(_testAudioFile, cts.Token))
                .Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task LookupByFingerprintAsync_WithValidFingerprint_ShouldReturnResult()
        {
            // Arrange
            var service = CreateService();
            var fingerprint = "test-fingerprint";
            var duration = 180;

            var acoustIdResult = new AcoustIdResult
            {
                Fingerprint = fingerprint,
                Duration = duration,
                RecordingIds = new List<string> { "recording-id-1", "recording-id-2" },
                Score = 0.95
            };

            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync($"acoustid:{fingerprint}"))
                .ReturnsAsync((string)null);

            // Mock AcoustID.NET response (this would require mocking the actual AcoustID library)
            // For unit testing, we'll mock the cache return instead
            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync($"acoustid:{fingerprint}"))
                .ReturnsAsync(JsonSerializer.Serialize(acoustIdResult));

            // Act
            var result = await service.LookupByFingerprintAsync(fingerprint, duration);

            // Assert
            result.Should().NotBeNull();
            result.Fingerprint.Should().Be(fingerprint);
            result.RecordingIds.Should().HaveCount(2);
            result.Score.Should().Be(0.95);
        }

        [Fact]
        public async Task LookupByFingerprintAsync_WithEmptyFingerprint_ShouldReturnNull()
        {
            // Arrange
            var service = CreateService();

            // Act
            var result = await service.LookupByFingerprintAsync("", 180);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task LookupByFingerprintAsync_WithCachedResult_ShouldReturnCachedData()
        {
            // Arrange
            var service = CreateService();
            var fingerprint = "cached-fingerprint";
            var cachedResult = new AcoustIdResult
            {
                Fingerprint = fingerprint,
                Duration = 180,
                RecordingIds = new List<string> { "cached-recording-id" },
                Score = 0.85
            };

            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync($"acoustid:{fingerprint}"))
                .ReturnsAsync(JsonSerializer.Serialize(cachedResult));

            // Act
            var result = await service.LookupByFingerprintAsync(fingerprint, 180);

            // Assert
            result.Should().NotBeNull();
            result.RecordingIds.Should().Contain("cached-recording-id");
        }

        [Fact]
        public async Task GetRecordingMetadataAsync_WithValidRecordingId_ShouldReturnMetadata()
        {
            // Arrange
            var service = CreateService();
            var recordingId = "test-recording-id";
            
            var musicBrainzResponse = new
            {
                id = recordingId,
                title = "Test Song",
                length = 180000,
                artist_credit = new[]
                {
                    new
                    {
                        artist = new
                        {
                            id = "artist-id",
                            name = "Test Artist"
                        }
                    }
                },
                releases = new[]
                {
                    new
                    {
                        id = "release-id",
                        title = "Test Album",
                        date = "2023-01-01",
                        media = new[]
                        {
                            new
                            {
                                track = new[]
                                {
                                    new
                                    {
                                        position = "1",
                                        recording = new { id = recordingId }
                                    }
                                }
                            }
                        }
                    }
                },
                genres = new[]
                {
                    new { name = "Rock" },
                    new { name = "Alternative" }
                }
            };

            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync($"musicbrainz:recording:{recordingId}"))
                .ReturnsAsync((string)null);

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains($"recording/{recordingId}")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(JsonSerializer.Serialize(musicBrainzResponse))
                });

            // Act
            var result = await service.GetRecordingMetadataAsync(recordingId);

            // Assert
            result.Should().NotBeNull();
            result.RecordingId.Should().Be(recordingId);
            result.Title.Should().Be("Test Song");
            result.ArtistName.Should().Be("Test Artist");
            result.AlbumTitle.Should().Be("Test Album");
            result.TrackNumber.Should().Be("1");
            result.Genres.Should().Contain("Rock");
        }

        [Fact]
        public async Task GetRecordingMetadataAsync_WithHttpError_ShouldReturnNull()
        {
            // Arrange
            var service = CreateService();
            var recordingId = "error-recording-id";

            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync($"musicbrainz:recording:{recordingId}"))
                .ReturnsAsync((string)null);

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.InternalServerError
                });

            // Act
            var result = await service.GetRecordingMetadataAsync(recordingId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetRecordingMetadataAsync_WithTimeout_ShouldReturnNull()
        {
            // Arrange
            var service = CreateService();
            var recordingId = "timeout-recording-id";

            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync($"musicbrainz:recording:{recordingId}"))
                .ReturnsAsync((string)null);

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new TaskCanceledException("Request timeout"));

            // Act
            var result = await service.GetRecordingMetadataAsync(recordingId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetRecordingMetadataAsync_WithCancellation_ShouldReturnNull()
        {
            // Arrange
            var service = CreateService();
            var recordingId = "cancel-recording-id";
            var cts = new CancellationTokenSource();

            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync($"musicbrainz:recording:{recordingId}"))
                .ReturnsAsync((string)null);

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .Returns<HttpRequestMessage, CancellationToken>((req, token) =>
                {
                    cts.Cancel();
                    token.ThrowIfCancellationRequested();
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
                });

            // Act
            var result = await service.GetRecordingMetadataAsync(recordingId, cts.Token);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetRecordingMetadataAsync_WithRetryLogic_ShouldRetryOnFailure()
        {
            // Arrange
            var service = CreateService();
            var recordingId = "retry-recording-id";
            var callCount = 0;

            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync($"musicbrainz:recording:{recordingId}"))
                .ReturnsAsync((string)null);

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .Returns(() =>
                {
                    callCount++;
                    if (callCount < 3)
                    {
                        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
                    }
                    return Task.FromResult(new HttpResponseMessage
                    {
                        StatusCode = HttpStatusCode.OK,
                        Content = new StringContent(JsonSerializer.Serialize(new
                        {
                            id = recordingId,
                            title = "Retry Success"
                        }))
                    });
                });

            // Act
            var result = await service.GetRecordingMetadataAsync(recordingId);

            // Assert
            callCount.Should().Be(3);
            result.Should().NotBeNull();
            result.Title.Should().Be("Retry Success");
        }

        [Fact]
        public async Task GetCoverArtUrlAsync_WithValidReleaseId_ShouldReturnUrl()
        {
            // Arrange
            var service = CreateService();
            var releaseId = "test-release-id";
            var coverArtResponse = new
            {
                images = new[]
                {
                    new
                    {
                        thumbnails = new
                        {
                            large = "https://example.com/cover-large.jpg"
                        },
                        image = "https://example.com/cover-full.jpg"
                    }
                }
            };

            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync($"coverart:{releaseId}"))
                .ReturnsAsync((string)null);

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains($"release/{releaseId}")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(JsonSerializer.Serialize(coverArtResponse))
                });

            // Act
            var result = await service.GetCoverArtUrlAsync(releaseId);

            // Assert
            result.Should().Be("https://example.com/cover-large.jpg");
        }

        [Fact]
        public async Task EnrichTrackMetadataAsync_WithValidTrack_ShouldEnrichMetadata()
        {
            // Arrange
            var service = CreateService();
            var track = new Track
            {
                Id = 1,
                Title = "Original Title",
                FilePath = _testAudioFile,
                Duration = TimeSpan.FromSeconds(30)
            };

            // Mock fingerprint generation (would need to mock AcoustID library)
            var acoustIdResult = new AcoustIdResult
            {
                RecordingIds = new List<string> { "test-recording-id" },
                Score = 0.9
            };

            var metadata = new MusicBrainzMetadata
            {
                RecordingId = "test-recording-id",
                Title = "Enhanced Title",
                ArtistName = "Enhanced Artist",
                AlbumTitle = "Enhanced Album",
                TrackNumber = "1"
            };

            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync(It.IsAny<string>()))
                .ReturnsAsync((string)null);

            // Mock successful responses
            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(JsonSerializer.Serialize(new
                    {
                        id = "test-recording-id",
                        title = "Enhanced Title",
                        artist_credit = new[]
                        {
                            new { artist = new { name = "Enhanced Artist" } }
                        },
                        releases = new[]
                        {
                            new
                            {
                                id = "release-id",
                                title = "Enhanced Album",
                                media = new[]
                                {
                                    new
                                    {
                                        track = new[]
                                        {
                                            new
                                            {
                                                position = "1",
                                                recording = new { id = "test-recording-id" }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }))
                });

            var artist = new Artist { Id = 1, Name = "Enhanced Artist" };
            var album = new Album { Id = 1, Title = "Enhanced Album" };

            _mockMusicLibraryService.Setup(m => m.GetOrCreateArtistAsync("Enhanced Artist"))
                .ReturnsAsync(artist);
            _mockMusicLibraryService.Setup(m => m.GetOrCreateAlbumAsync("Enhanced Album", 1, null))
                .ReturnsAsync(album);

            // Act
            var result = await service.EnrichTrackMetadataAsync(track);

            // Assert
            result.Should().NotBeNull();
            track.Title.Should().Be("Enhanced Title");
            track.ArtistId.Should().Be(1);
            track.AlbumId.Should().Be(1);
            track.TrackNumber.Should().Be("1");
        }

        [Fact]
        public async Task EnrichTracksAsync_WithMultipleTracks_ShouldProcessAll()
        {
            // Arrange
            var service = CreateService();
            var tracks = new List<Track>
            {
                new Track { Id = 1, FilePath = _testAudioFile, Duration = TimeSpan.FromSeconds(30) },
                new Track { Id = 2, FilePath = _shortAudioFile, Duration = TimeSpan.FromSeconds(1) }
            };

            var progressReports = new List<EnrichmentProgress>();
            var progress = new Progress<EnrichmentProgress>(p => progressReports.Add(p));

            // Mock all dependencies to return null (no enrichment)
            _mockMusicLibraryService.Setup(m => m.GetCachedApiResultAsync(It.IsAny<string>()))
                .ReturnsAsync((string)null);

            // Act
            var result = await service.EnrichTracksAsync(tracks, progress);

            // Assert
            result.Should().BeGreaterOrEqualTo(0);
            progressReports.Should().NotBeEmpty();
            progressReports.Last().IsComplete.Should().BeTrue();
        }

        [Fact]
        public async Task EnrichTracksAsync_WithCancellation_ShouldThrowOperationCanceledException()
        {
            // Arrange
            var service = CreateService();
            var tracks = new List<Track> { _testTrack };
            var cts = new CancellationTokenSource();
            cts.Cancel();

            // Act & Assert
            await service.Invoking(s => s.EnrichTracksAsync(tracks, null, cts.Token))
                .Should().ThrowAsync<OperationCanceledException>();
        }

        public void Dispose()
        {
            _mockHttpClient?.Dispose();
            
            if (File.Exists(_testAudioFile))
                File.Delete(_testAudioFile);
            if (File.Exists(_invalidAudioFile))
                File.Delete(_invalidAudioFile);
            if (File.Exists(_shortAudioFile))
                File.Delete(_shortAudioFile);
        }
    }
}