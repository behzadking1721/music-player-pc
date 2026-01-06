using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MusicPlayer.Data;
using MusicPlayer.Helpers;
using MusicPlayer.Models;
using MusicPlayer.Services;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MusicPlayerPC.Tests.Integration
{
    public class IntegrationTests : IDisposable
    {
        private readonly string _testDataFolder;
        private readonly string _testMusicFolder;
        private readonly string _testCacheFolder;
        private readonly SqliteConnection _connection;
        private readonly MusicLibraryContext _context;
        private readonly ServiceProvider _serviceProvider;
        private readonly HttpClient _httpClient;

        public IntegrationTests()
        {
            _testDataFolder = Path.Combine(Path.GetTempPath(), "MusicPlayerIntegrationTests", Guid.NewGuid().ToString());
            _testMusicFolder = Path.Combine(_testDataFolder, "Music");
            _testCacheFolder = Path.Combine(_testDataFolder, "Cache");
            
            Directory.CreateDirectory(_testDataFolder);
            Directory.CreateDirectory(_testMusicFolder);
            Directory.CreateDirectory(_testCacheFolder);

            // Setup in-memory database
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<MusicLibraryContext>()
                .UseSqlite(_connection)
                .Options;

            _context = new MusicLibraryContext(options);
            _context.Database.EnsureCreated();

            // Setup services
            _serviceProvider = CreateServiceProvider();
            _httpClient = new HttpClient();

            // Create test audio files
            CreateTestAudioFiles();
        }

        private ServiceProvider CreateServiceProvider()
        {
            var services = new ServiceCollection();
            
            services.AddLogging(builder => builder.AddConsole());
            services.AddSingleton(_context);
            services.AddTransient<IMusicLibraryService, MusicLibraryService>();
            services.AddTransient<IScanService, ScanService>();
            services.AddTransient<IMetadataFetcherService, MetadataFetcherService>();
            services.AddTransient<ICoverArtService, CoverArtService>();
            services.AddTransient<ILyricsService, LyricsService>();
            services.AddTransient<IPlaylistService, PlaylistService>();
            services.AddTransient<ISettingsService, SettingsService>();
            services.AddTransient<IAudioPlayerService, AudioPlayerService>();
            services.AddTransient<ITagEditorService, TagEditorService>();

            return services.BuildServiceProvider();
        }

        private void CreateTestAudioFiles()
        {
            // Create test MP3 files
            CreateTestMp3File(Path.Combine(_testMusicFolder, "test1.mp3"), "Test Song 1", "Test Artist 1", "Test Album 1");
            CreateTestMp3File(Path.Combine(_testMusicFolder, "test2.mp3"), "Test Song 2", "Test Artist 2", "Test Album 2");
            CreateTestMp3File(Path.Combine(_testMusicFolder, "test3.mp3"), "Test Song 3", "Test Artist 3", "Test Album 3");
            
            // Create a corrupted file
            File.WriteAllText(Path.Combine(_testMusicFolder, "corrupted.mp3"), "This is not an audio file");
            
            // Create a file without metadata
            CreateTestWaveFile(Path.Combine(_testMusicFolder, "no_metadata.wav"));
        }

        private void CreateTestMp3File(string filePath, string title, string artist, string album)
        {
            // Create a minimal MP3 file with basic structure
            var mp3Header = new byte[]
            {
                0xFF, 0xFB, 0x90, 0x00, // MP3 header
                0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00
            };

            // Add ID3v2 tag
            var id3Tag = CreateId3v2Tag(title, artist, album);
            var fullContent = new byte[id3Tag.Length + mp3Header.Length + 1024]; // Add some padding
            
            Array.Copy(id3Tag, 0, fullContent, 0, id3Tag.Length);
            Array.Copy(mp3Header, 0, fullContent, id3Tag.Length, mp3Header.Length);
            
            File.WriteAllBytes(filePath, fullContent);
        }

        private byte[] CreateId3v2Tag(string title, string artist, string album)
        {
            var tag = new List<byte>();
            
            // ID3v2 header
            tag.AddRange(Encoding.ASCII.GetBytes("ID3"));
            tag.Add(0x03); // Version
            tag.Add(0x00); // Revision
            tag.Add(0x00); // Flags
            
            // Size placeholder (will be updated)
            var sizePos = tag.Count;
            tag.AddRange(new byte[4]);
            
            // Add frames
            AddId3Frame(tag, "TIT2", title);   // Title
            AddId3Frame(tag, "TPE1", artist);  // Artist
            AddId3Frame(tag, "TALB", album);   // Album
            
            // Update size
            var size = tag.Count - 10;
            var sizeBytes = BitConverter.GetBytes(size);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(sizeBytes);
            
            for (int i = 0; i < 4; i++)
                tag[sizePos + i] = sizeBytes[i];
            
            return tag.ToArray();
        }

        private void AddId3Frame(List<byte> tag, string frameId, string content)
        {
            tag.AddRange(Encoding.ASCII.GetBytes(frameId));
            
            var contentBytes = Encoding.UTF8.GetBytes(content);
            var size = contentBytes.Length + 1; // +1 for encoding byte
            var sizeBytes = BitConverter.GetBytes(size);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(sizeBytes);
            
            tag.AddRange(sizeBytes);
            tag.AddRange(new byte[2]); // Flags
            tag.Add(0x03); // UTF-8 encoding
            tag.AddRange(contentBytes);
        }

        private void CreateTestWaveFile(string filePath)
        {
            var sampleRate = 44100;
            var duration = TimeSpan.FromSeconds(2);
            var samples = (int)(sampleRate * duration.TotalSeconds);

            using var writer = new WaveFileWriter(filePath, new WaveFormat(sampleRate, 16, 1));
            for (int i = 0; i < samples; i++)
            {
                var sample = (short)(Math.Sin(2 * Math.PI * 440 * i / sampleRate) * short.MaxValue * 0.1);
                writer.WriteSample(sample);
            }
        }

        [Fact]
        public async Task ScanService_Integration_ShouldScanFolderAndExtractMetadata()
        {
            // Arrange
            var scanService = _serviceProvider.GetRequiredService<IScanService>();
            var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();

            // Act
            var scannedTracks = await scanService.ScanFolderAsync(_testMusicFolder);
            
            // Save to database
            foreach (var track in scannedTracks)
            {
                await musicLibraryService.AddTrackAsync(track);
            }

            // Assert
            scannedTracks.Should().HaveCount(4); // 3 MP3 + 1 WAV
            scannedTracks.Should().Contain(t => t.Title == "Test Song 1");
            scannedTracks.Should().Contain(t => t.Artist?.Name == "Test Artist 2");
            scannedTracks.Should().Contain(t => t.Album?.Title == "Test Album 3");

            // Verify database storage
            var dbTracks = await musicLibraryService.GetAllTracksAsync();
            dbTracks.Should().HaveCount(4);
        }

        [Fact]
        public async Task MetadataFetcherService_Integration_ShouldProcessFingerprint()
        {
            // Arrange
            var metadataFetcherService = _serviceProvider.GetRequiredService<IMetadataFetcherService>();
            var testAudioFile = Path.Combine(_testMusicFolder, "test1.mp3");

            // Act
            var fingerprint = await metadataFetcherService.GenerateFingerprintAsync(testAudioFile);

            // Assert
            fingerprint.Should().NotBeNullOrEmpty();
            fingerprint.Length.Should().BeGreaterThan(10);
        }

        [Fact]
        public async Task CoverArtService_Integration_ShouldDownloadAndCacheCoverArt()
        {
            // Arrange
            var coverArtService = _serviceProvider.GetRequiredService<ICoverArtService>();
            var testImageUrl = CreateTestImageServer();
            var releaseId = "test-release-123";

            // Act
            var cachedPath = await coverArtService.DownloadAndCacheCoverArtAsync(testImageUrl, releaseId);

            // Assert
            cachedPath.Should().NotBeNull();
            File.Exists(cachedPath).Should().BeTrue();

            // Verify thumbnail generation
            var thumbnailPaths = await coverArtService.GetAllThumbnailPathsAsync(releaseId);
            thumbnailPaths.Should().NotBeEmpty();
            thumbnailPaths.Values.Should().AllSatisfy(path => File.Exists(path).Should().BeTrue());
        }

        [Fact]
        public async Task LyricsService_Integration_ShouldParseLrcAndSync()
        {
            // Arrange
            var lyricsService = _serviceProvider.GetRequiredService<ILyricsService>();
            var lrcContent = @"[00:10.00]First line of lyrics
[00:20.50]Second line of lyrics
[00:35.25]Third line of lyrics
[01:05.00]Final line of lyrics";

            // Act
            var lrcLines = await lyricsService.ParseLrcLyricsAsync(lrcContent);

            // Test sync functionality
            var currentLine1 = await lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(15));
            var currentLine2 = await lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(30));
            var currentLine3 = await lyricsService.GetCurrentLrcLineAsync(lrcLines, TimeSpan.FromSeconds(70));

            // Assert
            lrcLines.Should().HaveCount(4);
            lrcLines.Should().BeInAscendingOrder(l => l.Timestamp);

            currentLine1?.Text.Should().Be("First line of lyrics");
            currentLine2?.Text.Should().Be("Second line of lyrics");
            currentLine3?.Text.Should().Be("Final line of lyrics");
        }

        [Fact]
        public async Task PlaylistService_Integration_ShouldImportExportRoundTrip()
        {
            // Arrange
            var playlistService = _serviceProvider.GetRequiredService<IPlaylistService>();
            var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();

            // Create test tracks in database
            var track1 = new Track { Title = "Song 1", FilePath = Path.Combine(_testMusicFolder, "test1.mp3") };
            var track2 = new Track { Title = "Song 2", FilePath = Path.Combine(_testMusicFolder, "test2.mp3") };
            await musicLibraryService.AddTrackAsync(track1);
            await musicLibraryService.AddTrackAsync(track2);

            var tracks = new[] { track1, track2 };
            var m3uPath = Path.Combine(_testDataFolder, "test.m3u");
            var plsPath = Path.Combine(_testDataFolder, "test.pls");

            // Act - Export
            var m3uExported = await playlistService.GeneratePlaylistFileAsync(tracks, m3uPath, PlaylistFormat.M3U);
            var plsExported = await playlistService.GeneratePlaylistFileAsync(tracks, plsPath, PlaylistFormat.PLS);

            // Act - Import
            var m3uImported = await playlistService.ImportPlaylistAsync(m3uPath);
            var plsImported = await playlistService.ImportPlaylistAsync(plsPath);

            // Assert
            m3uExported.Should().BeTrue();
            plsExported.Should().BeTrue();
            File.Exists(m3uPath).Should().BeTrue();
            File.Exists(plsPath).Should().BeTrue();

            m3uImported.Should().NotBeNull();
            plsImported.Should().NotBeNull();
        }

        [Fact]
        public async Task SettingsService_Integration_ShouldPersistSettings()
        {
            // Arrange
            var settingsService = _serviceProvider.GetRequiredService<ISettingsService>();

            // Act - Set settings
            settingsService.CurrentTheme = Microsoft.UI.Xaml.ElementTheme.Dark;
            settingsService.CurrentLanguage = "fa-IR";
            settingsService.FontScale = 1.5;
            settingsService.IsRtlEnabled = true;
            await settingsService.SaveSettingsAsync();

            // Create new service instance to test persistence
            var newSettingsService = _serviceProvider.GetRequiredService<ISettingsService>();
            await newSettingsService.LoadSettingsAsync();

            // Assert
            newSettingsService.CurrentTheme.Should().Be(Microsoft.UI.Xaml.ElementTheme.Dark);
            newSettingsService.CurrentLanguage.Should().Be("fa-IR");
            newSettingsService.FontScale.Should().Be(1.5);
            newSettingsService.IsRtlEnabled.Should().BeTrue();
        }

        [Fact]
        public async Task AudioPlayerService_Integration_ShouldPlayAudioFile()
        {
            // Arrange
            var audioPlayerService = _serviceProvider.GetRequiredService<IAudioPlayerService>();
            var testWaveFile = Path.Combine(_testMusicFolder, "no_metadata.wav");
            var track = new Track
            {
                Id = 1,
                Title = "Test Wave",
                FilePath = testWaveFile,
                Duration = TimeSpan.FromSeconds(2)
            };

            var stateChanges = new List<PlaybackState>();
            audioPlayerService.StateChanged += (s, e) => stateChanges.Add(e.NewState);

            // Act
            await audioPlayerService.PlayAsync(track);
            await Task.Delay(100); // Allow playback to start

            var currentState = audioPlayerService.CurrentState;
            var currentTrack = audioPlayerService.CurrentTrack;

            await audioPlayerService.PauseAsync();
            await Task.Delay(50);

            var pausedState = audioPlayerService.CurrentState;

            await audioPlayerService.StopAsync();
            await Task.Delay(50);

            var stoppedState = audioPlayerService.CurrentState;

            // Assert
            currentState.Should().Be(PlaybackState.Playing);
            currentTrack.Should().BeEquivalentTo(track);
            pausedState.Should().Be(PlaybackState.Paused);
            stoppedState.Should().Be(PlaybackState.Stopped);
            stateChanges.Should().Contain(PlaybackState.Playing);
        }

        [Fact]
        public async Task FullPipeline_Integration_ShouldProcessCompleteWorkflow()
        {
            // Arrange
            var scanService = _serviceProvider.GetRequiredService<IScanService>();
            var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();
            var metadataFetcherService = _serviceProvider.GetRequiredService<IMetadataFetcherService>();
            var playlistService = _serviceProvider.GetRequiredService<IPlaylistService>();

            // Act - Full pipeline
            // 1. Scan folder
            var scannedTracks = await scanService.ScanFolderAsync(_testMusicFolder);
            
            // 2. Save to database
            foreach (var track in scannedTracks.Take(2)) // Process only 2 tracks for speed
            {
                await musicLibraryService.AddTrackAsync(track);
            }

            // 3. Generate fingerprints
            var tracksWithFingerprints = new List<Track>();
            foreach (var track in scannedTracks.Take(2))
            {
                var fingerprint = await metadataFetcherService.GenerateFingerprintAsync(track.FilePath);
                if (!string.IsNullOrEmpty(fingerprint))
                {
                    tracksWithFingerprints.Add(track);
                }
            }

            // 4. Create playlist
            var playlistPath = Path.Combine(_testDataFolder, "full_pipeline.m3u");
            var playlistCreated = await playlistService.GeneratePlaylistFileAsync(tracksWithFingerprints, playlistPath, PlaylistFormat.M3U);

            // 5. Import playlist back
            var importedPlaylist = await playlistService.ImportPlaylistAsync(playlistPath);

            // Assert
            scannedTracks.Should().HaveCount(4);
            tracksWithFingerprints.Should().HaveCountGreaterThan(0);
            playlistCreated.Should().BeTrue();
            importedPlaylist.Should().NotBeNull();
            File.Exists(playlistPath).Should().BeTrue();
        }

        [Fact]
        public async Task ErrorHandling_Integration_ShouldHandleCorruptedFiles()
        {
            // Arrange
            var scanService = _serviceProvider.GetRequiredService<IScanService>();
            var metadataFetcherService = _serviceProvider.GetRequiredService<IMetadataFetcherService>();
            var corruptedFile = Path.Combine(_testMusicFolder, "corrupted.mp3");

            // Act & Assert - Should not throw exceptions
            var scannedTracks = await scanService.ScanFolderAsync(_testMusicFolder);
            scannedTracks.Should().NotBeNull();

            var fingerprint = await metadataFetcherService.GenerateFingerprintAsync(corruptedFile);
            fingerprint.Should().BeNull(); // Should return null for corrupted files
        }

        [Fact]
        public async Task TagEditorService_Integration_ShouldEditTagsOnRealFile()
        {
            // Arrange
            var tagEditorService = _serviceProvider.GetRequiredService<ITagEditorService>();
            var testFile = Path.Combine(_testMusicFolder, "test1.mp3");
            
            var track = new Track
            {
                Id = 1,
                Title = "Updated Title",
                Artist = new Artist { Name = "Updated Artist" },
                Album = new Album { Title = "Updated Album" },
                FilePath = testFile,
                Year = 2023,
                Genre = "Rock",
                TrackNumber = "5"
            };

            // Act
            var result = await tagEditorService.UpdateTrackTagsAsync(track);

            // Verify by reading tags back
            var readTags = await tagEditorService.ReadTagsFromFileAsync(testFile);

            // Assert
            result.Should().BeTrue();
            readTags["Title"].Should().Be("Updated Title");
            readTags["Artist"].Should().Be("Updated Artist");
            readTags["Album"].Should().Be("Updated Album");
            readTags["Year"].Should().Be("2023");
            readTags["Genre"].Should().Be("Rock");
            readTags["TrackNumber"].Should().Be("5");
        }

        [Fact]
        public async Task ConcurrentOperations_Integration_ShouldHandleMultipleOperations()
        {
            // Arrange
            var scanService = _serviceProvider.GetRequiredService<IScanService>();
            var musicLibraryService = _serviceProvider.GetRequiredService<IMusicLibraryService>();

            // Act - Concurrent operations
            var tasks = new List<Task>();
            
            for (int i = 0; i < 3; i++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    var tracks = await scanService.ScanFolderAsync(_testMusicFolder);
                    foreach (var track in tracks.Take(1))
                    {
                        await musicLibraryService.AddTrackAsync(track);
                    }
                }));
            }

            await Task.WhenAll(tasks);

            // Assert - Should not throw and should have processed tracks
            var allTracks = await musicLibraryService.GetAllTracksAsync();
            allTracks.Should().NotBeEmpty();
        }

        private string CreateTestImageServer()
        {
            // For integration test, we'll create a local file URL
            var testImagePath = Path.Combine(_testDataFolder, "test_cover.jpg");
            var testImageBytes = new byte[]
            {
                0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01,
                0x01, 0x01, 0x00, 0x48, 0x00, 0x48, 0x00, 0x00, 0xFF, 0xD9
            };
            File.WriteAllBytes(testImagePath, testImageBytes);
            return $"file:///{testImagePath.Replace('\\', '/')}";
        }

        public void Dispose()
        {
            _serviceProvider?.Dispose();
            _context?.Dispose();
            _connection?.Dispose();
            _httpClient?.Dispose();

            try
            {
                if (Directory.Exists(_testDataFolder))
                {
                    Directory.Delete(_testDataFolder, true);
                }
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }
}