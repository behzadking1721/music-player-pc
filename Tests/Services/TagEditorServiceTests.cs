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
using TagLib;
using Xunit;

namespace MusicPlayerPC.Tests.Services
{
    public class TagEditorServiceTests : IDisposable
    {
        private readonly Mock<IMusicLibraryService> _mockMusicLibraryService;
        private readonly Mock<ILogger<TagEditorService>> _mockLogger;
        private readonly TagEditorService _tagEditorService;
        private readonly string _testAudioFile;
        private readonly string _testAudioFileNoTags;
        private readonly string _testCoverArtFile;
        private readonly string _testInvalidFile;
        private readonly string _testReadOnlyFile;
        private readonly List<string> _tempFiles;

        public TagEditorServiceTests()
        {
            _mockMusicLibraryService = new Mock<IMusicLibraryService>();
            _mockLogger = new Mock<ILogger<TagEditorService>>();
            _tagEditorService = new TagEditorService(_mockMusicLibraryService.Object, _mockLogger.Object);
            _tempFiles = new List<string>();

            // Create test files
            _testAudioFile = CreateTestAudioFile("test_with_tags.mp3");
            _testAudioFileNoTags = CreateTestAudioFile("test_no_tags.mp3");
            _testCoverArtFile = CreateTestCoverArt();
            _testInvalidFile = CreateInvalidFile();
            _testReadOnlyFile = CreateReadOnlyFile();

            // Add initial tags to one file
            AddInitialTags(_testAudioFile);
        }

        private string CreateTestAudioFile(string fileName)
        {
            var filePath = Path.Combine(Path.GetTempPath(), fileName);
            _tempFiles.Add(filePath);

            // Create a simple MP3 file using NAudio
            var sampleRate = 44100;
            var duration = TimeSpan.FromSeconds(5);
            var samples = (int)(sampleRate * duration.TotalSeconds);

            using var writer = new LameMP3FileWriter(filePath, new WaveFormat(sampleRate, 16, 1), LAMEPreset.STANDARD);
            for (int i = 0; i < samples; i++)
            {
                var sample = (short)(Math.Sin(2 * Math.PI * 440 * i / sampleRate) * short.MaxValue * 0.1);
                writer.WriteSample(sample);
            }

            return filePath;
        }

        private string CreateTestCoverArt()
        {
            var filePath = Path.Combine(Path.GetTempPath(), "test_cover.jpg");
            _tempFiles.Add(filePath);

            // Create minimal JPEG
            var jpegBytes = new byte[]
            {
                0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01,
                0x01, 0x01, 0x00, 0x48, 0x00, 0x48, 0x00, 0x00, 0xFF, 0xDB, 0x00, 0x43,
                0x00, 0x08, 0x06, 0x06, 0x07, 0x06, 0x05, 0x08, 0x07, 0x07, 0x07, 0x09,
                0x09, 0x08, 0x0A, 0x0C, 0x14, 0x0D, 0x0C, 0x0B, 0x0B, 0x0C, 0x19, 0x12,
                0x13, 0x0F, 0x14, 0x1D, 0x1A, 0x1F, 0x1E, 0x1D, 0x1A, 0x1C, 0x1C, 0x20,
                0x24, 0x2E, 0x27, 0x20, 0x22, 0x2C, 0x23, 0x1C, 0x1C, 0x28, 0x37, 0x29,
                0x2C, 0x30, 0x31, 0x34, 0x34, 0x34, 0x1F, 0x27, 0x39, 0x3D, 0x38, 0x32,
                0x3C, 0x2E, 0x33, 0x34, 0x32, 0xFF, 0xD9
            };

            System.IO.File.WriteAllBytes(filePath, jpegBytes);
            return filePath;
        }

        private string CreateInvalidFile()
        {
            var filePath = Path.Combine(Path.GetTempPath(), "invalid.txt");
            _tempFiles.Add(filePath);
            System.IO.File.WriteAllText(filePath, "This is not an audio file");
            return filePath;
        }

        private string CreateReadOnlyFile()
        {
            var filePath = CreateTestAudioFile("readonly.mp3");
            System.IO.File.SetAttributes(filePath, FileAttributes.ReadOnly);
            return filePath;
        }

        private void AddInitialTags(string filePath)
        {
            try
            {
                using var file = TagLib.File.Create(filePath);
                var tag = file.Tag;
                tag.Title = "Original Title";
                tag.Performers = new[] { "Original Artist" };
                tag.Album = "Original Album";
                tag.Year = 2020;
                tag.Genres = new[] { "Rock" };
                tag.Track = 1;
                file.Save();
            }
            catch
            {
                // Ignore if TagLib can't handle the file format
            }
        }

        [Fact]
        public async Task ReadTagsFromFileAsync_WithValidFile_ShouldReturnTags()
        {
            // Act
            var result = await _tagEditorService.ReadTagsFromFileAsync(_testAudioFile);

            // Assert
            result.Should().NotBeEmpty();
            result.Should().ContainKey("Title");
            result.Should().ContainKey("Artist");
            result.Should().ContainKey("Album");
            result.Should().ContainKey("Year");
            result.Should().ContainKey("Genre");
            result.Should().ContainKey("TrackNumber");

            result["Title"].Should().Be("Original Title");
            result["Artist"].Should().Be("Original Artist");
            result["Album"].Should().Be("Original Album");
            result["Year"].Should().Be("2020");
            result["Genre"].Should().Be("Rock");
            result["TrackNumber"].Should().Be("1");
        }

        [Fact]
        public async Task ReadTagsFromFileAsync_WithFileNoTags_ShouldReturnEmptyValues()
        {
            // Act
            var result = await _tagEditorService.ReadTagsFromFileAsync(_testAudioFileNoTags);

            // Assert
            result.Should().NotBeEmpty();
            result["Title"].Should().BeEmpty();
            result["Artist"].Should().BeEmpty();
            result["Album"].Should().BeEmpty();
            result["Year"].Should().Be("0");
            result["Genre"].Should().BeEmpty();
            result["TrackNumber"].Should().Be("0");
        }

        [Fact]
        public async Task ReadTagsFromFileAsync_WithNonExistentFile_ShouldReturnEmptyDictionary()
        {
            // Act
            var result = await _tagEditorService.ReadTagsFromFileAsync("non-existent-file.mp3");

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task ReadTagsFromFileAsync_WithInvalidFile_ShouldReturnEmptyDictionary()
        {
            // Act
            var result = await _tagEditorService.ReadTagsFromFileAsync(_testInvalidFile);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task UpdateTrackTagsAsync_WithValidTrack_ShouldUpdateTags()
        {
            // Arrange
            var artist = new Artist { Id = 1, Name = "New Artist" };
            var album = new Album { Id = 1, Title = "New Album" };
            var track = new Track
            {
                Id = 1,
                FilePath = _testAudioFile,
                Title = "New Title",
                Artist = artist,
                Album = album,
                Year = 2023,
                Genre = "Pop",
                TrackNumber = 5
            };

            // Act
            var result = await _tagEditorService.UpdateTrackTagsAsync(track);

            // Assert
            result.Should().BeTrue();

            // Verify tags were written
            var updatedTags = await _tagEditorService.ReadTagsFromFileAsync(_testAudioFile);
            updatedTags["Title"].Should().Be("New Title");
            updatedTags["Artist"].Should().Be("New Artist");
            updatedTags["Album"].Should().Be("New Album");
            updatedTags["Year"].Should().Be("2023");
            updatedTags["Genre"].Should().Be("Pop");
            updatedTags["TrackNumber"].Should().Be("5");

            _mockMusicLibraryService.Verify(m => m.UpdateTrackAsync(track), Times.Once);
        }

        [Fact]
        public async Task UpdateTrackTagsAsync_WithCoverArt_ShouldAddCoverArt()
        {
            // Arrange
            var track = new Track
            {
                Id = 1,
                FilePath = _testAudioFile,
                Title = "Track with Cover",
                CoverArtPath = _testCoverArtFile
            };

            // Act
            var result = await _tagEditorService.UpdateTrackTagsAsync(track);

            // Assert
            result.Should().BeTrue();

            // Verify cover art was added
            using var file = TagLib.File.Create(_testAudioFile);
            file.Tag.Pictures.Should().HaveCount(1);
            file.Tag.Pictures[0].Type.Should().Be(PictureType.FrontCover);
            file.Tag.Pictures[0].MimeType.Should().Be("image/jpeg");
        }

        [Fact]
        public async Task UpdateTrackTagsAsync_RemoveCoverArt_ShouldRemoveCoverArt()
        {
            // Arrange - First add cover art
            var trackWithCover = new Track
            {
                Id = 1,
                FilePath = _testAudioFile,
                Title = "Track with Cover",
                CoverArtPath = _testCoverArtFile
            };
            await _tagEditorService.UpdateTrackTagsAsync(trackWithCover);

            // Now remove cover art
            var trackWithoutCover = new Track
            {
                Id = 1,
                FilePath = _testAudioFile,
                Title = "Track without Cover",
                CoverArtPath = null
            };

            // Act
            var result = await _tagEditorService.UpdateTrackTagsAsync(trackWithoutCover);

            // Assert
            result.Should().BeTrue();

            // Verify cover art was removed
            using var file = TagLib.File.Create(_testAudioFile);
            file.Tag.Pictures.Should().BeEmpty();
        }

        [Fact]
        public async Task UpdateTrackTagsAsync_WithNonExistentFile_ShouldReturnFalse()
        {
            // Arrange
            var track = new Track
            {
                Id = 1,
                FilePath = "non-existent-file.mp3",
                Title = "Test"
            };

            // Act
            var result = await _tagEditorService.UpdateTrackTagsAsync(track);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task UpdateTrackTagsAsync_WithReadOnlyFile_ShouldReturnFalse()
        {
            // Arrange
            var track = new Track
            {
                Id = 1,
                FilePath = _testReadOnlyFile,
                Title = "Test"
            };

            // Act
            var result = await _tagEditorService.UpdateTrackTagsAsync(track);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task UpdateMultipleTracksTagsAsync_WithValidTracks_ShouldUpdateAll()
        {
            // Arrange
            var file1 = CreateTestAudioFile("batch1.mp3");
            var file2 = CreateTestAudioFile("batch2.mp3");
            
            var tracks = new List<Track>
            {
                new Track { Id = 1, FilePath = file1, Title = "Batch Title 1" },
                new Track { Id = 2, FilePath = file2, Title = "Batch Title 2" }
            };

            var progressReports = new List<int>();
            var progress = new Progress<int>(p => progressReports.Add(p));

            // Act
            var result = await _tagEditorService.UpdateMultipleTracksTagsAsync(tracks, progress);

            // Assert
            result.Should().Be(2);
            progressReports.Should().Contain(50);
            progressReports.Should().Contain(100);

            // Verify both files were updated
            var tags1 = await _tagEditorService.ReadTagsFromFileAsync(file1);
            var tags2 = await _tagEditorService.ReadTagsFromFileAsync(file2);
            
            tags1["Title"].Should().Be("Batch Title 1");
            tags2["Title"].Should().Be("Batch Title 2");
        }

        [Fact]
        public async Task UpdateMultipleTracksTagsAsync_WithSomeInvalidFiles_ShouldUpdateValidOnes()
        {
            // Arrange
            var validFile = CreateTestAudioFile("valid.mp3");
            var tracks = new List<Track>
            {
                new Track { Id = 1, FilePath = validFile, Title = "Valid Track" },
                new Track { Id = 2, FilePath = "invalid-file.mp3", Title = "Invalid Track" }
            };

            // Act
            var result = await _tagEditorService.UpdateMultipleTracksTagsAsync(tracks);

            // Assert
            result.Should().Be(1); // Only one valid file updated

            var validTags = await _tagEditorService.ReadTagsFromFileAsync(validFile);
            validTags["Title"].Should().Be("Valid Track");
        }

        [Fact]
        public async Task UpdateMultipleTracksTagsAsync_WithCancellation_ShouldThrowOperationCanceledException()
        {
            // Arrange
            var tracks = new List<Track>
            {
                new Track { Id = 1, FilePath = _testAudioFile, Title = "Test" }
            };
            var cts = new CancellationTokenSource();
            cts.Cancel();

            // Act & Assert
            await _tagEditorService.Invoking(s => s.UpdateMultipleTracksTagsAsync(tracks, null, cts.Token))
                .Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task AutoFillTagsFromMetadataAsync_WithValidMetadata_ShouldUpdateTrack()
        {
            // Arrange
            var track = new Track
            {
                Id = 1,
                FilePath = _testAudioFile,
                Title = "Original Title"
            };

            var metadata = new MusicBrainzMetadata
            {
                Title = "Metadata Title",
                ArtistName = "Metadata Artist",
                AlbumTitle = "Metadata Album",
                TrackNumber = "3"
            };

            var artist = new Artist { Id = 1, Name = "Metadata Artist" };
            var album = new Album { Id = 1, Title = "Metadata Album" };

            _mockMusicLibraryService.Setup(m => m.GetOrCreateArtistAsync("Metadata Artist"))
                .ReturnsAsync(artist);
            _mockMusicLibraryService.Setup(m => m.GetOrCreateAlbumAsync("Metadata Album", 1, null))
                .ReturnsAsync(album);

            // Act
            var result = await _tagEditorService.AutoFillTagsFromMetadataAsync(track, metadata);

            // Assert
            result.Should().BeTrue();
            track.Title.Should().Be("Metadata Title");
            track.ArtistId.Should().Be(1);
            track.AlbumId.Should().Be(1);
            track.TrackNumber.Should().Be("3");

            // Verify tags were written to file
            var fileTags = await _tagEditorService.ReadTagsFromFileAsync(_testAudioFile);
            fileTags["Title"].Should().Be("Metadata Title");
            fileTags["Artist"].Should().Be("Metadata Artist");
            fileTags["Album"].Should().Be("Metadata Album");
            fileTags["TrackNumber"].Should().Be("3");
        }

        [Fact]
        public async Task ValidateTagsAsync_WithValidTrack_ShouldReturnTrue()
        {
            // Arrange
            var track = new Track { Title = "Valid Title" };

            // Act
            var result = await _tagEditorService.ValidateTagsAsync(track);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task ValidateTagsAsync_WithEmptyTitle_ShouldReturnFalse()
        {
            // Arrange
            var track = new Track { Title = "" };

            // Act
            var result = await _tagEditorService.ValidateTagsAsync(track);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task ValidateTagsAsync_WithNullTitle_ShouldReturnFalse()
        {
            // Arrange
            var track = new Track { Title = null };

            // Act
            var result = await _tagEditorService.ValidateTagsAsync(track);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task UpdateTrackTagsAsync_WithPngCoverArt_ShouldSetCorrectMimeType()
        {
            // Arrange
            var pngCoverPath = Path.Combine(Path.GetTempPath(), "test_cover.png");
            _tempFiles.Add(pngCoverPath);
            
            // Create minimal PNG
            var pngBytes = new byte[]
            {
                0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, // PNG signature
                0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52, // IHDR chunk
                0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, // 1x1 pixel
                0x08, 0x02, 0x00, 0x00, 0x00, 0x90, 0x77, 0x53,
                0xDE, 0x00, 0x00, 0x00, 0x0C, 0x49, 0x44, 0x41,
                0x54, 0x08, 0x99, 0x01, 0x01, 0x00, 0x00, 0xFF,
                0xFF, 0x00, 0x00, 0x00, 0x02, 0x00, 0x01, 0xE2,
                0x21, 0xBC, 0x33, 0x00, 0x00, 0x00, 0x00, 0x49,
                0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82
            };
            System.IO.File.WriteAllBytes(pngCoverPath, pngBytes);

            var track = new Track
            {
                Id = 1,
                FilePath = _testAudioFile,
                Title = "Track with PNG Cover",
                CoverArtPath = pngCoverPath
            };

            // Act
            var result = await _tagEditorService.UpdateTrackTagsAsync(track);

            // Assert
            result.Should().BeTrue();

            using var file = TagLib.File.Create(_testAudioFile);
            file.Tag.Pictures.Should().HaveCount(1);
            file.Tag.Pictures[0].MimeType.Should().Be("image/png");
        }

        [Fact]
        public async Task UpdateTrackTagsAsync_OverwriteExistingTags_ShouldReplaceAllTags()
        {
            // Arrange - File already has tags from setup
            var track = new Track
            {
                Id = 1,
                FilePath = _testAudioFile,
                Title = "Completely New Title",
                Artist = new Artist { Name = "Completely New Artist" },
                Album = new Album { Title = "Completely New Album" },
                Year = 2024,
                Genre = "Electronic",
                TrackNumber = 99
            };

            // Act
            var result = await _tagEditorService.UpdateTrackTagsAsync(track);

            // Assert
            result.Should().BeTrue();

            var updatedTags = await _tagEditorService.ReadTagsFromFileAsync(_testAudioFile);
            updatedTags["Title"].Should().Be("Completely New Title");
            updatedTags["Artist"].Should().Be("Completely New Artist");
            updatedTags["Album"].Should().Be("Completely New Album");
            updatedTags["Year"].Should().Be("2024");
            updatedTags["Genre"].Should().Be("Electronic");
            updatedTags["TrackNumber"].Should().Be("99");
        }

        [Fact]
        public async Task UpdateTrackTagsAsync_WithNonExistentCoverArt_ShouldNotAddCoverArt()
        {
            // Arrange
            var track = new Track
            {
                Id = 1,
                FilePath = _testAudioFile,
                Title = "Track with Non-existent Cover",
                CoverArtPath = "non-existent-cover.jpg"
            };

            // Act
            var result = await _tagEditorService.UpdateTrackTagsAsync(track);

            // Assert
            result.Should().BeTrue();

            using var file = TagLib.File.Create(_testAudioFile);
            file.Tag.Pictures.Should().BeEmpty();
        }

        public void Dispose()
        {
            foreach (var file in _tempFiles)
            {
                try
                {
                    if (System.IO.File.Exists(file))
                    {
                        // Remove read-only attribute if set
                        System.IO.File.SetAttributes(file, FileAttributes.Normal);
                        System.IO.File.Delete(file);
                    }
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }
        }
    }
}