using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using MusicPlayer.Models;
using MusicPlayer.Services;
using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Text.Json;
using Xunit;

namespace MusicPlayer.Tests.Integration;

public class MusicPlayerIntegrationTests : IDisposable
{
    private readonly string _testFolder;
    private readonly string _testDatabasePath;
    private readonly string _testAudioFile;
    private readonly string _testCoverArtFile;
    private readonly ServiceProvider _serviceProvider;
    private readonly Mock<HttpMessageHandler> _mockHttpHandler;

    public MusicPlayerIntegrationTests()
    {
        // Setup test environment
        _testFolder = Path.Combine(Path.GetTempPath(), "MusicPlayerIntegration", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testFolder);
        
        _testDatabasePath = Path.Combine(_testFolder, "test_music.db");
        _testAudioFile = Path.Combine(_testFolder, "test_song.mp3");
        _testCoverArtFile = Path.Combine(_testFolder, "cover.jpg");

        // Create test files
        CreateTestAudioFile(_testAudioFile);
        CreateTestCoverArtFile(_testCoverArtFile);

        // Setup HTTP mocking
        _mockHttpHandler = new Mock<HttpMessageHandler>();
        SetupMockHttpResponses();

        // Setup DI container with real services
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Initialize database
        InitializeDatabase().Wait();
    }

    public void Dispose()
    {
        _serviceProvider?.Dispose();
        if (Directory.Exists(_testFolder))
        {
            Directory.Delete(_testFolder, true);
        }
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Add logging
        services.AddLogging(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Warning));

        // Add real services with test database
        services.AddSingleton<IMusicLibraryService>(provider =>
            new MusicLibraryService(_testDatabasePath, provider.GetService<ILogger<MusicLibraryService>>()));

        services.AddSingleton<IScanService, ScanService>();
        services.AddSingleton<ITagEditorService, TagEditorService>();
        services.AddSingleton<ICoverArtService, CoverArtService>();
        services.AddSingleton<ILyricsService>(provider =>
            new TestableLyricsService(
                provider.GetRequiredService<IMusicLibraryService>(),
                provider.GetService<ILogger<LyricsService>>(),
                new HttpClient(_mockHttpHandler.Object)));

        services.AddSingleton<IMetadataFetcherService>(provider =>
            new TestableMetadataFetcherService(
                provider.GetRequiredService<IMusicLibraryService>(),
                provider.GetRequiredService<ICoverArtService>(),
                provider.GetRequiredService<ILyricsService>(),
                provider.GetService<ILogger<MetadataFetcherService>>(),
                new HttpClient(_mockHttpHandler.Object)));
    }

    private async Task InitializeDatabase()
    {
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();
        await musicLibraryService.InitializeDatabaseAsync();
    }

    private void CreateTestAudioFile(string filePath)
    {
        // Create minimal MP3 file with ID3v2 header
        var mp3Data = new byte[]
        {
            // ID3v2 header
            0x49, 0x44, 0x33, 0x03, 0x00, 0x00, 0x00, 0x00, 0x00, 0x23,
            // Title frame
            0x54, 0x49, 0x54, 0x32, 0x00, 0x00, 0x00, 0x0B, 0x00, 0x00, 0x00,
            0x54, 0x65, 0x73, 0x74, 0x20, 0x54, 0x69, 0x74, 0x6C, 0x65,
            // MP3 frame header
            0xFF, 0xFB, 0x90, 0x00
        };
        
        var fullData = mp3Data.Concat(new byte[8192]).ToArray(); // Add some audio data
        File.WriteAllBytes(filePath, fullData);
    }

    private void CreateTestCoverArtFile(string filePath)
    {
        using var bitmap = new Bitmap(300, 300);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Blue);
        graphics.FillRectangle(Brushes.Red, 50, 50, 200, 200);
        bitmap.Save(filePath, ImageFormat.Jpeg);
    }

    private void SetupMockHttpResponses()
    {
        // Mock LRCLib API response
        var lrcLibResponse = JsonSerializer.Serialize(new
        {
            plainLyrics = "Test lyrics line 1\nTest lyrics line 2",
            syncedLyrics = "[00:10.00]Test lyrics line 1\n[00:20.00]Test lyrics line 2"
        });

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("lrclib.net")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(lrcLibResponse)
            });

        // Mock Cover Art Archive response
        var coverArtResponse = JsonSerializer.Serialize(new
        {
            images = new[]
            {
                new
                {
                    image = "https://example.com/cover.jpg",
                    thumbnails = new { large = "https://example.com/cover_large.jpg" }
                }
            }
        });

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("coverartarchive.org")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(coverArtResponse)
            });

        // Mock actual cover art image download
        var coverArtImageData = File.ReadAllBytes(_testCoverArtFile);
        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("example.com/cover")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new ByteArrayContent(coverArtImageData)
            });

        // Mock MusicBrainz API response
        var musicBrainzResponse = JsonSerializer.Serialize(new
        {
            id = "test-recording-id",
            title = "Enhanced Test Title",
            length = 180000,
            releases = new[]
            {
                new
                {
                    id = "test-release-id",
                    title = "Enhanced Test Album",
                    date = "2023-01-01"
                }
            },
            artist_credit = new[]
            {
                new
                {
                    artist = new
                    {
                        id = "test-artist-id",
                        name = "Enhanced Test Artist"
                    }
                }
            },
            genres = new[]
            {
                new { name = "Rock" }
            }
        });

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString().Contains("musicbrainz.org")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(musicBrainzResponse)
            });
    }

    #region File Operations Tests

    [Fact]
    public async Task ScanService_WithRealFiles_ShouldScanAndAddTracks()
    {
        // Arrange
        var scanService = _serviceProvider.GetRequiredService<IScanService>();
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();

        // Act
        var progress = new Progress<ScanProgress>();
        var scannedTracks = await scanService.ScanFolderAsync(_testFolder, progress);

        // Assert
        scannedTracks.Should().HaveCount(1);
        scannedTracks[0].FilePath.Should().Be(_testAudioFile);
        scannedTracks[0].Title.Should().NotBeNullOrEmpty();

        // Verify database persistence
        var allTracks = await musicLibraryService.GetAllTracksAsync();
        allTracks.Should().HaveCount(1);
    }

    [Fact]
    public async Task TagEditorService_WithRealFiles_ShouldUpdateTags()
    {
        // Arrange
        var tagEditorService = _serviceProvider.GetRequiredService<ITagEditorService>();
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();

        var artist = await musicLibraryService.GetOrCreateArtistAsync("Test Artist");
        var album = await musicLibraryService.GetOrCreateAlbumAsync("Test Album", artist.Id, 2023);
        
        var track = new Track
        {
            FilePath = _testAudioFile,
            Title = "Updated Title",
            Artist = artist,
            Album = album,
            Year = 2023,
            Genre = "Rock",
            TrackNumber = 1
        };

        // Act
        var result = await tagEditorService.UpdateTrackTagsAsync(track);

        // Assert
        result.Should().BeTrue();

        // Verify tags were written to file
        var readTags = await tagEditorService.ReadTagsFromFileAsync(_testAudioFile);
        readTags["Title"].Should().Be("Updated Title");
        readTags["Artist"].Should().Be("Test Artist");
        readTags["Album"].Should().Be("Test Album");
    }

    #endregion

    #region Database Operations Tests

    [Fact]
    public async Task MusicLibraryService_WithRealDatabase_ShouldPersistData()
    {
        // Arrange
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();

        // Act - Create artist
        var artist = await musicLibraryService.GetOrCreateArtistAsync("Integration Test Artist");
        
        // Act - Create album
        var album = await musicLibraryService.GetOrCreateAlbumAsync("Integration Test Album", artist.Id, 2023);
        
        // Act - Create track
        var track = new Track
        {
            Title = "Integration Test Track",
            FilePath = _testAudioFile,
            ArtistId = artist.Id,
            AlbumId = album.Id,
            Duration = TimeSpan.FromMinutes(3)
        };
        var trackId = await musicLibraryService.AddTrackAsync(track);

        // Assert - Verify persistence
        var retrievedArtist = await musicLibraryService.GetArtistByIdAsync(artist.Id);
        retrievedArtist.Should().NotBeNull();
        retrievedArtist.Name.Should().Be("Integration Test Artist");

        var retrievedAlbum = await musicLibraryService.GetAlbumByIdAsync(album.Id);
        retrievedAlbum.Should().NotBeNull();
        retrievedAlbum.Title.Should().Be("Integration Test Album");

        var retrievedTrack = await musicLibraryService.GetTrackByIdAsync(trackId);
        retrievedTrack.Should().NotBeNull();
        retrievedTrack.Title.Should().Be("Integration Test Track");
    }

    [Fact]
    public async Task MusicLibraryService_WithPlaylistOperations_ShouldWorkCorrectly()
    {
        // Arrange
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();
        
        var track1 = new Track { Title = "Track 1", FilePath = _testAudioFile, Duration = TimeSpan.FromMinutes(3) };
        var track2 = new Track { Title = "Track 2", FilePath = _testAudioFile, Duration = TimeSpan.FromMinutes(4) };
        
        var track1Id = await musicLibraryService.AddTrackAsync(track1);
        var track2Id = await musicLibraryService.AddTrackAsync(track2);

        // Act - Create playlist
        var playlist = new Playlist { Name = "Integration Test Playlist" };
        var playlistId = await musicLibraryService.CreatePlaylistAsync(playlist);
        
        await musicLibraryService.AddTrackToPlaylistAsync(playlistId, track1Id, 0);
        await musicLibraryService.AddTrackToPlaylistAsync(playlistId, track2Id, 1);

        // Assert
        var playlistTracks = await musicLibraryService.GetPlaylistTracksAsync(playlistId);
        playlistTracks.Should().HaveCount(2);
        playlistTracks[0].Title.Should().Be("Track 1");
        playlistTracks[1].Title.Should().Be("Track 2");
    }

    #endregion

    #region Complete Pipeline Tests

    [Fact]
    public async Task CompletePipeline_ScanToEnrichment_ShouldWorkEndToEnd()
    {
        // Arrange
        var scanService = _serviceProvider.GetRequiredService<IScanService>();
        var metadataFetcherService = _serviceProvider.GetRequiredService<IMetadataFetcherService>();
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();

        // Act - Step 1: Scan files
        var scannedTracks = await scanService.ScanFolderAsync(_testFolder, new Progress<ScanProgress>());
        scannedTracks.Should().HaveCount(1);

        var track = scannedTracks[0];
        var trackId = await musicLibraryService.AddTrackAsync(track);
        track.Id = trackId;

        // Act - Step 2: Enrich metadata (this will call APIs, fetch cover art, and lyrics)
        var enrichmentProgress = new Progress<EnrichmentProgress>();
        var enrichedCount = await metadataFetcherService.EnrichTracksAsync(new[] { track }, enrichmentProgress);

        // Assert - Verify enrichment
        enrichedCount.Should().Be(1);

        // Verify track was updated in database
        var updatedTrack = await musicLibraryService.GetTrackByIdAsync(trackId);
        updatedTrack.Should().NotBeNull();
        updatedTrack.Title.Should().Be("Enhanced Test Title"); // From mocked MusicBrainz
        updatedTrack.PlainLyrics.Should().Contain("Test lyrics line 1"); // From mocked LRCLib
        updatedTrack.SyncedLyrics.Should().Contain("[00:10.00]"); // From mocked LRCLib
        updatedTrack.CoverArtPath.Should().NotBeNullOrEmpty(); // Cover art should be downloaded
        
        // Verify cover art file exists
        File.Exists(updatedTrack.CoverArtPath).Should().BeTrue();
    }

    [Fact]
    public async Task CompletePipeline_WithMultipleTracks_ShouldProcessAll()
    {
        // Arrange
        var additionalAudioFile = Path.Combine(_testFolder, "test_song2.mp3");
        CreateTestAudioFile(additionalAudioFile);

        var scanService = _serviceProvider.GetRequiredService<IScanService>();
        var metadataFetcherService = _serviceProvider.GetRequiredService<IMetadataFetcherService>();
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();

        // Act - Scan multiple files
        var scannedTracks = await scanService.ScanFolderAsync(_testFolder, new Progress<ScanProgress>());
        scannedTracks.Should().HaveCount(2);

        // Add tracks to database
        foreach (var track in scannedTracks)
        {
            track.Id = await musicLibraryService.AddTrackAsync(track);
        }

        // Enrich all tracks
        var progressReports = new List<EnrichmentProgress>();
        var progress = new Progress<EnrichmentProgress>(p => progressReports.Add(p));
        var enrichedCount = await metadataFetcherService.EnrichTracksAsync(scannedTracks, progress);

        // Assert
        enrichedCount.Should().Be(2);
        progressReports.Should().NotBeEmpty();
        progressReports.Last().IsComplete.Should().BeTrue();
        progressReports.Last().TotalTracks.Should().Be(2);
    }

    #endregion

    #region Async and Cancellation Tests

    [Fact]
    public async Task ScanService_WithCancellation_ShouldStopGracefully()
    {
        // Arrange
        var scanService = _serviceProvider.GetRequiredService<IScanService>();
        using var cts = new CancellationTokenSource();
        
        // Cancel after short delay
        _ = Task.Delay(100).ContinueWith(_ => cts.Cancel());

        // Act & Assert
        var act = async () => await scanService.ScanFolderAsync(_testFolder, new Progress<ScanProgress>(), cts.Token);
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task MetadataEnrichment_WithCancellation_ShouldStopGracefully()
    {
        // Arrange
        var metadataFetcherService = _serviceProvider.GetRequiredService<IMetadataFetcherService>();
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();
        
        var track = new Track { Title = "Test", FilePath = _testAudioFile, Duration = TimeSpan.FromMinutes(3) };
        track.Id = await musicLibraryService.AddTrackAsync(track);

        using var cts = new CancellationTokenSource();
        cts.Cancel(); // Cancel immediately

        // Act & Assert
        var act = async () => await metadataFetcherService.EnrichTracksAsync(new[] { track }, null, cts.Token);
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task ConcurrentDatabaseOperations_ShouldNotInterfere()
    {
        // Arrange
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();
        var tasks = new List<Task>();

        // Act - Perform concurrent operations
        for (int i = 0; i < 10; i++)
        {
            var index = i;
            tasks.Add(Task.Run(async () =>
            {
                var artist = await musicLibraryService.GetOrCreateArtistAsync($"Concurrent Artist {index}");
                var album = await musicLibraryService.GetOrCreateAlbumAsync($"Concurrent Album {index}", artist.Id, 2023);
                var track = new Track
                {
                    Title = $"Concurrent Track {index}",
                    FilePath = _testAudioFile,
                    ArtistId = artist.Id,
                    AlbumId = album.Id
                };
                await musicLibraryService.AddTrackAsync(track);
            }));
        }

        // Assert
        var act = async () => await Task.WhenAll(tasks);
        await act.Should().NotThrowAsync();

        // Verify all data was created
        var allTracks = await musicLibraryService.GetAllTracksAsync();
        allTracks.Should().HaveCountGreaterOrEqualTo(10);
    }

    #endregion

    #region Error Handling Tests

    [Fact]
    public async Task Pipeline_WithNetworkErrors_ShouldHandleGracefully()
    {
        // Arrange - Setup HTTP handler to return errors
        var errorHttpHandler = new Mock<HttpMessageHandler>();
        errorHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        var services = new ServiceCollection();
        ConfigureServices(services);
        
        // Replace with error-throwing service
        services.AddSingleton<IMetadataFetcherService>(provider =>
            new TestableMetadataFetcherService(
                provider.GetRequiredService<IMusicLibraryService>(),
                provider.GetRequiredService<ICoverArtService>(),
                provider.GetRequiredService<ILyricsService>(),
                provider.GetService<ILogger<MetadataFetcherService>>(),
                new HttpClient(errorHttpHandler.Object)));

        using var errorServiceProvider = services.BuildServiceProvider();
        await InitializeDatabaseForProvider(errorServiceProvider);

        var metadataFetcherService = errorServiceProvider.GetRequiredService<IMetadataFetcherService>();
        var musicLibraryService = errorServiceProvider.GetRequiredService<IMusicLibraryService>();

        var track = new Track { Title = "Test", FilePath = _testAudioFile, Duration = TimeSpan.FromMinutes(3) };
        track.Id = await musicLibraryService.AddTrackAsync(track);

        // Act
        var enrichedCount = await metadataFetcherService.EnrichTracksAsync(new[] { track }, new Progress<EnrichmentProgress>());

        // Assert - Should handle errors gracefully
        enrichedCount.Should().Be(0); // No tracks enriched due to network errors
    }

    [Fact]
    public async Task Pipeline_WithCorruptedFiles_ShouldSkipGracefully()
    {
        // Arrange
        var corruptedFile = Path.Combine(_testFolder, "corrupted.mp3");
        File.WriteAllText(corruptedFile, "This is not an audio file");

        var scanService = _serviceProvider.GetRequiredService<IScanService>();

        // Act
        var scannedTracks = await scanService.ScanFolderAsync(_testFolder, new Progress<ScanProgress>());

        // Assert - Should scan valid files and skip corrupted ones
        scannedTracks.Should().HaveCount(1); // Only the valid test file
        scannedTracks.Should().NotContain(t => t.FilePath == corruptedFile);
    }

    #endregion

    #region Performance Tests

    [Fact]
    public async Task LargeDatasetOperations_ShouldPerformReasonably()
    {
        // Arrange
        var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Act - Create large dataset
        var tasks = new List<Task>();
        for (int i = 0; i < 100; i++)
        {
            var index = i;
            tasks.Add(Task.Run(async () =>
            {
                var artist = await musicLibraryService.GetOrCreateArtistAsync($"Perf Artist {index % 10}");
                var album = await musicLibraryService.GetOrCreateAlbumAsync($"Perf Album {index % 20}", artist.Id, 2023);
                var track = new Track
                {
                    Title = $"Perf Track {index}",
                    FilePath = _testAudioFile,
                    ArtistId = artist.Id,
                    AlbumId = album.Id
                };
                await musicLibraryService.AddTrackAsync(track);
            }));
        }

        await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert - Should complete within reasonable time
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(30000); // 30 seconds max

        var allTracks = await musicLibraryService.GetAllTracksAsync();
        allTracks.Should().HaveCountGreaterOrEqualTo(100);
    }

    #endregion

    private async Task InitializeDatabaseForProvider(ServiceProvider provider)
    {
        var musicLibraryService = provider.GetRequiredService<IMusicLibraryService>();
        await musicLibraryService.InitializeDatabaseAsync();
    }

    // Testable services that allow HTTP client injection
    private class TestableMetadataFetcherService : MetadataFetcherService
    {
        private readonly HttpClient _httpClient;

        public TestableMetadataFetcherService(
            IMusicLibraryService musicLibraryService,
            ICoverArtService coverArtService,
            ILyricsService lyricsService,
            ILogger<MetadataFetcherService> logger,
            HttpClient httpClient)
            : base(musicLibraryService, coverArtService, lyricsService, logger)
        {
            _httpClient = httpClient;
        }

        protected override HttpClient CreateHttpClient() => _httpClient;
    }

    private class TestableLyricsService : LyricsService
    {
        private readonly HttpClient _httpClient;

        public TestableLyricsService(
            IMusicLibraryService musicLibraryService,
            ILogger<LyricsService> logger,
            HttpClient httpClient)
            : base(musicLibraryService, logger)
        {
            _httpClient = httpClient;
        }

        protected override HttpClient CreateHttpClient() => _httpClient;
    }
}