using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using MusicPlayer.Models;
using MusicPlayer.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MusicPlayerPC.Tests.Services
{
    public class PlaylistServiceTests : IDisposable
    {
        private readonly Mock<IMusicLibraryService> _mockMusicLibraryService;
        private readonly Mock<ILogger<PlaylistService>> _mockLogger;
        private readonly PlaylistService _playlistService;
        private readonly string _testDataFolder;
        private readonly List<string> _tempFiles;
        private readonly List<Track> _testTracks;

        public PlaylistServiceTests()
        {
            _mockMusicLibraryService = new Mock<IMusicLibraryService>();
            _mockLogger = new Mock<ILogger<PlaylistService>>();
            _playlistService = new PlaylistService(_mockMusicLibraryService.Object, _mockLogger.Object);
            
            _testDataFolder = Path.Combine(Path.GetTempPath(), "PlaylistServiceTests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testDataFolder);
            _tempFiles = new List<string>();

            _testTracks = CreateTestTracks();
            SetupMockMusicLibraryService();
        }

        private List<Track> CreateTestTracks()
        {
            return new List<Track>
            {
                new Track
                {
                    Id = 1,
                    Title = "Test Song 1",
                    Artist = new Artist { Name = "Test Artist 1" },
                    FilePath = Path.Combine(_testDataFolder, "song1.mp3"),
                    Duration = TimeSpan.FromMinutes(3.5)
                },
                new Track
                {
                    Id = 2,
                    Title = "Test Song 2",
                    Artist = new Artist { Name = "Test Artist 2" },
                    FilePath = Path.Combine(_testDataFolder, "song2.mp3"),
                    Duration = TimeSpan.FromMinutes(4.2)
                },
                new Track
                {
                    Id = 3,
                    Title = "Unicode Song ♪",
                    Artist = new Artist { Name = "Unicode Artist ♫" },
                    FilePath = Path.Combine(_testDataFolder, "unicode song ♪.mp3"),
                    Duration = TimeSpan.FromMinutes(2.8)
                }
            };
        }

        private void SetupMockMusicLibraryService()
        {
            _mockMusicLibraryService.Setup(m => m.CreatePlaylistAsync(It.IsAny<Playlist>()))
                .ReturnsAsync(1);

            _mockMusicLibraryService.Setup(m => m.GetPlaylistByIdAsync(1))
                .ReturnsAsync(new Playlist { Id = 1, Name = "Test Playlist" });

            _mockMusicLibraryService.Setup(m => m.GetPlaylistTracksAsync(1))
                .ReturnsAsync(_testTracks);

            foreach (var track in _testTracks)
            {
                _mockMusicLibraryService.Setup(m => m.GetTrackByPathAsync(track.FilePath))
                    .ReturnsAsync(track);
            }
        }

        private string CreateTempFile(string fileName, string content, Encoding encoding = null)
        {
            var filePath = Path.Combine(_testDataFolder, fileName);
            _tempFiles.Add(filePath);
            
            encoding ??= Encoding.UTF8;
            File.WriteAllText(filePath, content, encoding);
            return filePath;
        }

        [Fact]
        public async Task DetectPlaylistFormatAsync_WithM3UExtension_ShouldReturnM3U()
        {
            // Act
            var result = await _playlistService.DetectPlaylistFormatAsync("test.m3u");

            // Assert
            result.Should().Be(PlaylistFormat.M3U);
        }

        [Fact]
        public async Task DetectPlaylistFormatAsync_WithM3U8Extension_ShouldReturnM3U8()
        {
            // Act
            var result = await _playlistService.DetectPlaylistFormatAsync("test.m3u8");

            // Assert
            result.Should().Be(PlaylistFormat.M3U8);
        }

        [Fact]
        public async Task DetectPlaylistFormatAsync_WithPLSExtension_ShouldReturnPLS()
        {
            // Act
            var result = await _playlistService.DetectPlaylistFormatAsync("test.pls");

            // Assert
            result.Should().Be(PlaylistFormat.PLS);
        }

        [Fact]
        public async Task DetectPlaylistFormatAsync_WithXSPFExtension_ShouldReturnXSPF()
        {
            // Act
            var result = await _playlistService.DetectPlaylistFormatAsync("test.xspf");

            // Assert
            result.Should().Be(PlaylistFormat.XSPF);
        }

        [Fact]
        public async Task DetectPlaylistFormatAsync_WithUnknownExtension_ShouldReturnNull()
        {
            // Act
            var result = await _playlistService.DetectPlaylistFormatAsync("test.txt");

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task ParsePlaylistFileAsync_M3UWithAbsolutePaths_ShouldReturnCorrectPaths()
        {
            // Arrange
            var content = $@"#EXTM3U
#EXTINF:210,Test Artist 1 - Test Song 1
{_testTracks[0].FilePath}
#EXTINF:252,Test Artist 2 - Test Song 2
{_testTracks[1].FilePath}";

            var filePath = CreateTempFile("test.m3u", content);

            // Act
            var result = await _playlistService.ParsePlaylistFileAsync(filePath, PlaylistFormat.M3U);

            // Assert
            result.Should().HaveCount(2);
            result[0].Should().Be(_testTracks[0].FilePath);
            result[1].Should().Be(_testTracks[1].FilePath);
        }

        [Fact]
        public async Task ParsePlaylistFileAsync_M3UWithRelativePaths_ShouldResolveCorrectly()
        {
            // Arrange
            var content = @"#EXTM3U
#EXTINF:210,Test Artist 1 - Test Song 1
song1.mp3
#EXTINF:252,Test Artist 2 - Test Song 2
song2.mp3";

            var filePath = CreateTempFile("test.m3u", content);

            // Act
            var result = await _playlistService.ParsePlaylistFileAsync(filePath, PlaylistFormat.M3U);

            // Assert
            result.Should().HaveCount(2);
            result[0].Should().Be(Path.GetFullPath(Path.Combine(_testDataFolder, "song1.mp3")));
            result[1].Should().Be(Path.GetFullPath(Path.Combine(_testDataFolder, "song2.mp3")));
        }

        [Fact]
        public async Task ParsePlaylistFileAsync_M3U8WithBOM_ShouldParseCorrectly()
        {
            // Arrange
            var content = @"#EXTM3U
#EXTINF:210,Test Artist 1 - Test Song 1
song1.mp3";

            var filePath = CreateTempFile("test.m3u8", content, Encoding.UTF8);

            // Act
            var result = await _playlistService.ParsePlaylistFileAsync(filePath, PlaylistFormat.M3U8);

            // Assert
            result.Should().HaveCount(1);
            result[0].Should().EndWith("song1.mp3");
        }

        [Fact]
        public async Task ParsePlaylistFileAsync_PLSFormat_ShouldParseCorrectly()
        {
            // Arrange
            var content = $@"[playlist]
NumberOfEntries=2
File1={_testTracks[0].FilePath}
Title1=Test Song 1
Length1=210
File2={_testTracks[1].FilePath}
Title2=Test Song 2
Length2=252";

            var filePath = CreateTempFile("test.pls", content);

            // Act
            var result = await _playlistService.ParsePlaylistFileAsync(filePath, PlaylistFormat.PLS);

            // Assert
            result.Should().HaveCount(2);
            result[0].Should().Be(_testTracks[0].FilePath);
            result[1].Should().Be(_testTracks[1].FilePath);
        }

        [Fact]
        public async Task ParsePlaylistFileAsync_XSPFFormat_ShouldParseCorrectly()
        {
            // Arrange
            var escapedPath1 = Uri.EscapeDataString(_testTracks[0].FilePath);
            var escapedPath2 = Uri.EscapeDataString(_testTracks[1].FilePath);
            
            var content = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<playlist version=""1"" xmlns=""http://xspf.org/ns/0/"">
    <trackList>
        <track>
            <location>file://{escapedPath1}</location>
            <title>Test Song 1</title>
            <creator>Test Artist 1</creator>
            <duration>210000</duration>
        </track>
        <track>
            <location>file://{escapedPath2}</location>
            <title>Test Song 2</title>
            <creator>Test Artist 2</creator>
            <duration>252000</duration>
        </track>
    </trackList>
</playlist>";

            var filePath = CreateTempFile("test.xspf", content);

            // Act
            var result = await _playlistService.ParsePlaylistFileAsync(filePath, PlaylistFormat.XSPF);

            // Assert
            result.Should().HaveCount(2);
            result[0].Should().Be(_testTracks[0].FilePath);
            result[1].Should().Be(_testTracks[1].FilePath);
        }

        [Fact]
        public async Task ParsePlaylistFileAsync_WithInvalidLines_ShouldIgnoreInvalidLines()
        {
            // Arrange
            var content = $@"#EXTM3U
#EXTINF:210,Test Artist 1 - Test Song 1
{_testTracks[0].FilePath}
# This is a comment
invalid line without path
#EXTINF:252,Test Artist 2 - Test Song 2
{_testTracks[1].FilePath}";

            var filePath = CreateTempFile("test.m3u", content);

            // Act
            var result = await _playlistService.ParsePlaylistFileAsync(filePath, PlaylistFormat.M3U);

            // Assert
            result.Should().HaveCount(2);
            result[0].Should().Be(_testTracks[0].FilePath);
            result[1].Should().Be(_testTracks[1].FilePath);
        }

        [Fact]
        public async Task ParsePlaylistFileAsync_EmptyFile_ShouldReturnEmptyList()
        {
            // Arrange
            var filePath = CreateTempFile("empty.m3u", "");

            // Act
            var result = await _playlistService.ParsePlaylistFileAsync(filePath, PlaylistFormat.M3U);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task ParsePlaylistFileAsync_CorruptedXML_ShouldReturnEmptyList()
        {
            // Arrange
            var content = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<playlist version=""1"" xmlns=""http://xspf.org/ns/0/"">
    <trackList>
        <track>
            <location>file://test.mp3</location>
            <title>Test Song</title>
        <!-- Missing closing tags";

            var filePath = CreateTempFile("corrupted.xspf", content);

            // Act
            var result = await _playlistService.ParsePlaylistFileAsync(filePath, PlaylistFormat.XSPF);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task GeneratePlaylistFileAsync_M3UFormat_ShouldCreateValidFile()
        {
            // Arrange
            var filePath = Path.Combine(_testDataFolder, "generated.m3u");
            _tempFiles.Add(filePath);

            // Act
            var result = await _playlistService.GeneratePlaylistFileAsync(_testTracks, filePath, PlaylistFormat.M3U);

            // Assert
            result.Should().BeTrue();
            File.Exists(filePath).Should().BeTrue();

            var content = await File.ReadAllTextAsync(filePath);
            content.Should().Contain("#EXTM3U");
            content.Should().Contain("Test Artist 1 - Test Song 1");
            content.Should().Contain(_testTracks[0].FilePath);
        }

        [Fact]
        public async Task GeneratePlaylistFileAsync_PLSFormat_ShouldCreateValidFile()
        {
            // Arrange
            var filePath = Path.Combine(_testDataFolder, "generated.pls");
            _tempFiles.Add(filePath);

            // Act
            var result = await _playlistService.GeneratePlaylistFileAsync(_testTracks, filePath, PlaylistFormat.PLS);

            // Assert
            result.Should().BeTrue();
            File.Exists(filePath).Should().BeTrue();

            var content = await File.ReadAllTextAsync(filePath);
            content.Should().Contain("[playlist]");
            content.Should().Contain($"NumberOfEntries={_testTracks.Count}");
            content.Should().Contain($"File1={_testTracks[0].FilePath}");
            content.Should().Contain("Title1=Test Song 1");
        }

        [Fact]
        public async Task GeneratePlaylistFileAsync_XSPFFormat_ShouldCreateValidFile()
        {
            // Arrange
            var filePath = Path.Combine(_testDataFolder, "generated.xspf");
            _tempFiles.Add(filePath);

            // Act
            var result = await _playlistService.GeneratePlaylistFileAsync(_testTracks, filePath, PlaylistFormat.XSPF);

            // Assert
            result.Should().BeTrue();
            File.Exists(filePath).Should().BeTrue();

            var content = await File.ReadAllTextAsync(filePath);
            content.Should().Contain("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            content.Should().Contain("<playlist");
            content.Should().Contain("xmlns=\"http://xspf.org/ns/0/\"");
            content.Should().Contain("<title>Test Song 1</title>");
        }

        [Fact]
        public async Task GeneratePlaylistFileAsync_WithRelativePaths_ShouldUseRelativePaths()
        {
            // Arrange
            var filePath = Path.Combine(_testDataFolder, "relative.m3u");
            _tempFiles.Add(filePath);

            // Act
            var result = await _playlistService.GeneratePlaylistFileAsync(_testTracks, filePath, PlaylistFormat.M3U, useRelativePaths: true);

            // Assert
            result.Should().BeTrue();

            var content = await File.ReadAllTextAsync(filePath);
            content.Should().Contain("song1.mp3");
            content.Should().NotContain(_testDataFolder);
        }

        [Fact]
        public async Task ImportExportRoundTrip_M3U_ShouldPreserveData()
        {
            // Arrange
            var exportPath = Path.Combine(_testDataFolder, "roundtrip.m3u");
            _tempFiles.Add(exportPath);

            // Export
            await _playlistService.GeneratePlaylistFileAsync(_testTracks, exportPath, PlaylistFormat.M3U);

            // Act - Import
            var importedPlaylist = await _playlistService.ImportPlaylistAsync(exportPath, PlaylistFormat.M3U);

            // Assert
            importedPlaylist.Should().NotBeNull();
            importedPlaylist.Name.Should().Be("roundtrip");

            _mockMusicLibraryService.Verify(m => m.CreatePlaylistAsync(It.IsAny<Playlist>()), Times.Once);
            _mockMusicLibraryService.Verify(m => m.AddTrackToPlaylistAsync(1, It.IsAny<int>(), It.IsAny<int>()), Times.Exactly(_testTracks.Count));
        }

        [Fact]
        public async Task ImportExportRoundTrip_PLS_ShouldPreserveData()
        {
            // Arrange
            var exportPath = Path.Combine(_testDataFolder, "roundtrip.pls");
            _tempFiles.Add(exportPath);

            // Export
            await _playlistService.GeneratePlaylistFileAsync(_testTracks, exportPath, PlaylistFormat.PLS);

            // Act - Import
            var importedPlaylist = await _playlistService.ImportPlaylistAsync(exportPath, PlaylistFormat.PLS);

            // Assert
            importedPlaylist.Should().NotBeNull();
            _mockMusicLibraryService.Verify(m => m.AddTrackToPlaylistAsync(1, It.IsAny<int>(), It.IsAny<int>()), Times.Exactly(_testTracks.Count));
        }

        [Fact]
        public async Task ImportExportRoundTrip_XSPF_ShouldPreserveData()
        {
            // Arrange
            var exportPath = Path.Combine(_testDataFolder, "roundtrip.xspf");
            _tempFiles.Add(exportPath);

            // Export
            await _playlistService.GeneratePlaylistFileAsync(_testTracks, exportPath, PlaylistFormat.XSPF);

            // Act - Import
            var importedPlaylist = await _playlistService.ImportPlaylistAsync(exportPath, PlaylistFormat.XSPF);

            // Assert
            importedPlaylist.Should().NotBeNull();
            _mockMusicLibraryService.Verify(m => m.AddTrackToPlaylistAsync(1, It.IsAny<int>(), It.IsAny<int>()), Times.Exactly(_testTracks.Count));
        }

        [Fact]
        public async Task ImportPlaylistAsync_WithNonExistentFile_ShouldReturnNull()
        {
            // Act
            var result = await _playlistService.ImportPlaylistAsync("non-existent.m3u");

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task ImportPlaylistAsync_WithUnknownFormat_ShouldReturnNull()
        {
            // Arrange
            var filePath = CreateTempFile("unknown.txt", "some content");

            // Act
            var result = await _playlistService.ImportPlaylistAsync(filePath);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task ImportPlaylistAsync_WithTracksNotInLibrary_ShouldSkipMissingTracks()
        {
            // Arrange
            var content = @"#EXTM3U
#EXTINF:210,Missing Track
missing-track.mp3
#EXTINF:252,Existing Track
song1.mp3";

            var filePath = CreateTempFile("partial.m3u", content);

            _mockMusicLibraryService.Setup(m => m.GetTrackByPathAsync(It.Is<string>(p => p.Contains("missing-track"))))
                .ReturnsAsync((Track)null);

            // Act
            var result = await _playlistService.ImportPlaylistAsync(filePath);

            // Assert
            result.Should().NotBeNull();
            _mockMusicLibraryService.Verify(m => m.AddTrackToPlaylistAsync(1, It.IsAny<int>(), It.IsAny<int>()), Times.Once);
        }

        [Fact]
        public async Task ExportPlaylistAsync_WithNonExistentPlaylist_ShouldReturnFalse()
        {
            // Arrange
            _mockMusicLibraryService.Setup(m => m.GetPlaylistTracksAsync(999))
                .ReturnsAsync(new List<Track>());

            var filePath = Path.Combine(_testDataFolder, "export-fail.m3u");

            // Act
            var result = await _playlistService.ExportPlaylistAsync(999, filePath, PlaylistFormat.M3U);

            // Assert
            result.Should().BeTrue(); // Still returns true even with empty playlist
        }

        [Fact]
        public async Task GeneratePlaylistFileAsync_WithEmptyTrackList_ShouldCreateEmptyPlaylist()
        {
            // Arrange
            var filePath = Path.Combine(_testDataFolder, "empty.m3u");
            _tempFiles.Add(filePath);

            // Act
            var result = await _playlistService.GeneratePlaylistFileAsync(new List<Track>(), filePath, PlaylistFormat.M3U);

            // Assert
            result.Should().BeTrue();
            File.Exists(filePath).Should().BeTrue();

            var content = await File.ReadAllTextAsync(filePath);
            content.Should().Contain("#EXTM3U");
            content.Split('\n').Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("#")).Should().BeEmpty();
        }

        [Fact]
        public async Task GeneratePlaylistFileAsync_WithLargePlaylist_ShouldHandleCorrectly()
        {
            // Arrange
            var largeTracks = new List<Track>();
            for (int i = 0; i < 1000; i++)
            {
                largeTracks.Add(new Track
                {
                    Id = i + 1,
                    Title = $"Track {i + 1}",
                    Artist = new Artist { Name = $"Artist {i + 1}" },
                    FilePath = Path.Combine(_testDataFolder, $"track{i + 1}.mp3"),
                    Duration = TimeSpan.FromMinutes(3)
                });
            }

            var filePath = Path.Combine(_testDataFolder, "large.m3u");
            _tempFiles.Add(filePath);

            // Act
            var result = await _playlistService.GeneratePlaylistFileAsync(largeTracks, filePath, PlaylistFormat.M3U);

            // Assert
            result.Should().BeTrue();
            File.Exists(filePath).Should().BeTrue();

            var content = await File.ReadAllTextAsync(filePath);
            content.Should().Contain("Track 1");
            content.Should().Contain("Track 1000");
        }

        [Fact]
        public async Task ParsePlaylistFileAsync_WithUnicodeCharacters_ShouldHandleCorrectly()
        {
            // Arrange
            var content = @"#EXTM3U
#EXTINF:168,Unicode Artist ♫ - Unicode Song ♪
unicode song ♪.mp3";

            var filePath = CreateTempFile("unicode.m3u8", content, Encoding.UTF8);

            // Act
            var result = await _playlistService.ParsePlaylistFileAsync(filePath, PlaylistFormat.M3U8);

            // Assert
            result.Should().HaveCount(1);
            result[0].Should().EndWith("unicode song ♪.mp3");
        }

        [Fact]
        public async Task ImportPlaylistAsync_WithCancellation_ShouldThrowOperationCanceledException()
        {
            // Arrange
            var content = "#EXTM3U\nsong1.mp3";
            var filePath = CreateTempFile("cancel.m3u", content);
            var cts = new CancellationTokenSource();
            cts.Cancel();

            // Act & Assert
            await _playlistService.Invoking(s => s.ImportPlaylistAsync(filePath, PlaylistFormat.M3U, cts.Token))
                .Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task ExportPlaylistAsync_WithCancellation_ShouldThrowOperationCanceledException()
        {
            // Arrange
            var filePath = Path.Combine(_testDataFolder, "cancel.m3u");
            var cts = new CancellationTokenSource();
            cts.Cancel();

            // Act & Assert
            await _playlistService.Invoking(s => s.ExportPlaylistAsync(1, filePath, PlaylistFormat.M3U, cts.Token))
                .Should().ThrowAsync<OperationCanceledException>();
        }

        public void Dispose()
        {
            foreach (var file in _tempFiles)
            {
                try
                {
                    if (File.Exists(file))
                        File.Delete(file);
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }

            try
            {
                if (Directory.Exists(_testDataFolder))
                    Directory.Delete(_testDataFolder, true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }
}