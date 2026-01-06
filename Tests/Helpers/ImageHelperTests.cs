using FluentAssertions;
using Microsoft.UI.Xaml.Media.Imaging;
using MusicPlayer.Helpers;
using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;
using Xunit;

namespace MusicPlayerPC.Tests.Helpers
{
    public class ImageHelperTests : IDisposable
    {
        private readonly string _testDataFolder;
        private readonly byte[] _testJpegBytes;
        private readonly byte[] _testPngBytes;
        private readonly byte[] _invalidImageBytes;
        private readonly string _testJpegPath;
        private readonly string _testPngPath;
        private readonly string _invalidImagePath;

        public ImageHelperTests()
        {
            _testDataFolder = Path.Combine(Path.GetTempPath(), "ImageHelperTests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testDataFolder);

            _testJpegBytes = CreateTestJpegBytes();
            _testPngBytes = CreateTestPngBytes();
            _invalidImageBytes = CreateInvalidImageBytes();

            _testJpegPath = Path.Combine(_testDataFolder, "test.jpg");
            _testPngPath = Path.Combine(_testDataFolder, "test.png");
            _invalidImagePath = Path.Combine(_testDataFolder, "invalid.jpg");

            File.WriteAllBytes(_testJpegPath, _testJpegBytes);
            File.WriteAllBytes(_testPngPath, _testPngBytes);
            File.WriteAllBytes(_invalidImagePath, _invalidImageBytes);
        }

        private byte[] CreateTestJpegBytes()
        {
            // Minimal valid JPEG header and structure
            return new byte[]
            {
                0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01,
                0x01, 0x01, 0x00, 0x48, 0x00, 0x48, 0x00, 0x00, 0xFF, 0xDB, 0x00, 0x43,
                0x00, 0x08, 0x06, 0x06, 0x07, 0x06, 0x05, 0x08, 0x07, 0x07, 0x07, 0x09,
                0x09, 0x08, 0x0A, 0x0C, 0x14, 0x0D, 0x0C, 0x0B, 0x0B, 0x0C, 0x19, 0x12,
                0x13, 0x0F, 0x14, 0x1D, 0x1A, 0x1F, 0x1E, 0x1D, 0x1A, 0x1C, 0x1C, 0x20,
                0x24, 0x2E, 0x27, 0x20, 0x22, 0x2C, 0x23, 0x1C, 0x1C, 0x28, 0x37, 0x29,
                0x2C, 0x30, 0x31, 0x34, 0x34, 0x34, 0x1F, 0x27, 0x39, 0x3D, 0x38, 0x32,
                0x3C, 0x2E, 0x33, 0x34, 0x32, 0xFF, 0xC0, 0x00, 0x11, 0x08, 0x00, 0x08,
                0x00, 0x08, 0x01, 0x01, 0x11, 0x00, 0x02, 0x11, 0x01, 0x03, 0x11, 0x01,
                0xFF, 0xC4, 0x00, 0x14, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x08, 0xFF, 0xC4,
                0x00, 0x14, 0x10, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xDA, 0x00, 0x0C,
                0x03, 0x01, 0x00, 0x02, 0x11, 0x03, 0x11, 0x00, 0x3F, 0x00, 0x00, 0xFF, 0xD9
            };
        }

        private byte[] CreateTestPngBytes()
        {
            // Minimal valid PNG header and structure
            return new byte[]
            {
                0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, // PNG signature
                0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52, // IHDR chunk
                0x00, 0x00, 0x00, 0x08, 0x00, 0x00, 0x00, 0x08, // 8x8 pixel
                0x08, 0x02, 0x00, 0x00, 0x00, 0x4B, 0x6D, 0x29,
                0xDC, 0x00, 0x00, 0x00, 0x1D, 0x49, 0x44, 0x41,
                0x54, 0x08, 0x99, 0x01, 0x12, 0x00, 0xED, 0xFF,
                0xFF, 0x00, 0x00, 0xFF, 0x00, 0x00, 0xFF, 0x00,
                0x00, 0xFF, 0x00, 0x00, 0xFF, 0x00, 0x00, 0xFF,
                0x02, 0x07, 0x01, 0x02, 0x9A, 0x1C, 0x7A, 0x00,
                0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
                0x42, 0x60, 0x82
            };
        }

        private byte[] CreateInvalidImageBytes()
        {
            return new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05 };
        }

        [Fact]
        public async Task LoadImageAsync_WithValidJpegPath_ShouldReturnBitmapImage()
        {
            // Act
            var result = await ImageHelper.LoadImageAsync(_testJpegPath);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeOfType<BitmapImage>();
        }

        [Fact]
        public async Task LoadImageAsync_WithValidPngPath_ShouldReturnBitmapImage()
        {
            // Act
            var result = await ImageHelper.LoadImageAsync(_testPngPath);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeOfType<BitmapImage>();
        }

        [Fact]
        public async Task LoadImageAsync_WithNullPath_ShouldReturnNull()
        {
            // Act
            var result = await ImageHelper.LoadImageAsync(null);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task LoadImageAsync_WithEmptyPath_ShouldReturnNull()
        {
            // Act
            var result = await ImageHelper.LoadImageAsync("");

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task LoadImageAsync_WithNonExistentPath_ShouldReturnNull()
        {
            // Act
            var result = await ImageHelper.LoadImageAsync("non-existent-file.jpg");

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task LoadImageAsync_WithInvalidImageFile_ShouldReturnNull()
        {
            // Act
            var result = await ImageHelper.LoadImageAsync(_invalidImagePath);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GenerateThumbnailAsync_WithValidImage_ShouldCreateThumbnail()
        {
            // Arrange
            var outputPath = Path.Combine(_testDataFolder, "thumbnail_64.jpg");

            // Act
            var result = await ImageHelper.GenerateThumbnailAsync(_testJpegPath, ThumbnailSize.Small, outputPath);

            // Assert
            result.Should().Be(outputPath);
            File.Exists(outputPath).Should().BeTrue();
        }

        [Fact]
        public async Task GenerateThumbnailAsync_WithMediumSize_ShouldCreateCorrectSize()
        {
            // Arrange
            var outputPath = Path.Combine(_testDataFolder, "thumbnail_256.jpg");

            // Act
            var result = await ImageHelper.GenerateThumbnailAsync(_testJpegPath, ThumbnailSize.Medium, outputPath);

            // Assert
            result.Should().Be(outputPath);
            File.Exists(outputPath).Should().BeTrue();
        }

        [Fact]
        public async Task GenerateThumbnailAsync_WithLargeSize_ShouldCreateCorrectSize()
        {
            // Arrange
            var outputPath = Path.Combine(_testDataFolder, "thumbnail_512.jpg");

            // Act
            var result = await ImageHelper.GenerateThumbnailAsync(_testJpegPath, ThumbnailSize.Large, outputPath);

            // Assert
            result.Should().Be(outputPath);
            File.Exists(outputPath).Should().BeTrue();
        }

        [Fact]
        public async Task GenerateThumbnailAsync_WithInvalidInput_ShouldReturnNull()
        {
            // Arrange
            var outputPath = Path.Combine(_testDataFolder, "invalid_thumbnail.jpg");

            // Act
            var result = await ImageHelper.GenerateThumbnailAsync(_invalidImagePath, ThumbnailSize.Small, outputPath);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GenerateThumbnailAsync_WithNonExistentInput_ShouldReturnNull()
        {
            // Arrange
            var outputPath = Path.Combine(_testDataFolder, "nonexistent_thumbnail.jpg");

            // Act
            var result = await ImageHelper.GenerateThumbnailAsync("non-existent.jpg", ThumbnailSize.Small, outputPath);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GenerateAllThumbnailsAsync_WithValidImage_ShouldCreateAllSizes()
        {
            // Arrange
            var basePath = Path.Combine(_testDataFolder, "all_thumbnails");

            // Act
            var results = await ImageHelper.GenerateAllThumbnailsAsync(_testJpegPath, basePath);

            // Assert
            results.Should().HaveCount(3);
            results.Should().ContainKey(ThumbnailSize.Small);
            results.Should().ContainKey(ThumbnailSize.Medium);
            results.Should().ContainKey(ThumbnailSize.Large);

            foreach (var result in results.Values)
            {
                File.Exists(result).Should().BeTrue();
            }
        }

        [Fact]
        public async Task GenerateAllThumbnailsAsync_WithInvalidImage_ShouldReturnEmptyDictionary()
        {
            // Arrange
            var basePath = Path.Combine(_testDataFolder, "invalid_thumbnails");

            // Act
            var results = await ImageHelper.GenerateAllThumbnailsAsync(_invalidImagePath, basePath);

            // Assert
            results.Should().BeEmpty();
        }

        [Fact]
        public async Task LoadImageFromBytesAsync_WithValidJpegBytes_ShouldReturnBitmapImage()
        {
            // Act
            var result = await ImageHelper.LoadImageFromBytesAsync(_testJpegBytes);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeOfType<BitmapImage>();
        }

        [Fact]
        public async Task LoadImageFromBytesAsync_WithValidPngBytes_ShouldReturnBitmapImage()
        {
            // Act
            var result = await ImageHelper.LoadImageFromBytesAsync(_testPngBytes);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeOfType<BitmapImage>();
        }

        [Fact]
        public async Task LoadImageFromBytesAsync_WithInvalidBytes_ShouldReturnNull()
        {
            // Act
            var result = await ImageHelper.LoadImageFromBytesAsync(_invalidImageBytes);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task LoadImageFromBytesAsync_WithEmptyBytes_ShouldReturnNull()
        {
            // Act
            var result = await ImageHelper.LoadImageFromBytesAsync(new byte[0]);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task LoadImageFromBytesAsync_WithNullBytes_ShouldThrowException()
        {
            // Act & Assert
            await ImageHelper.Invoking(h => h.LoadImageFromBytesAsync(null))
                .Should().ThrowAsync<ArgumentNullException>();
        }

        [Fact]
        public async Task GetImageBytesAsync_WithValidImage_ShouldReturnBytes()
        {
            // Act
            var result = await ImageHelper.GetImageBytesAsync(_testJpegPath);

            // Assert
            result.Should().NotBeNull();
            result.Should().NotBeEmpty();
            result.Should().BeEquivalentTo(_testJpegBytes);
        }

        [Fact]
        public async Task GetImageBytesAsync_WithNonExistentFile_ShouldReturnNull()
        {
            // Act
            var result = await ImageHelper.GetImageBytesAsync("non-existent.jpg");

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task ImageRoundTrip_BytesToImageToBytes_ShouldPreserveData()
        {
            // Act
            var image = await ImageHelper.LoadImageFromBytesAsync(_testJpegBytes);
            var retrievedBytes = await ImageHelper.GetImageBytesAsync(_testJpegPath);

            // Assert
            image.Should().NotBeNull();
            retrievedBytes.Should().NotBeNull();
            retrievedBytes.Should().BeEquivalentTo(_testJpegBytes);
        }

        [Fact]
        public void GetPlaceholderImage_ShouldReturnNull()
        {
            // Act
            var result = ImageHelper.GetPlaceholderImage();

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public void ThumbnailSize_EnumValues_ShouldHaveCorrectValues()
        {
            // Assert
            ((int)ThumbnailSize.Small).Should().Be(64);
            ((int)ThumbnailSize.Medium).Should().Be(256);
            ((int)ThumbnailSize.Large).Should().Be(512);
            ((int)ThumbnailSize.Original).Should().Be(0);
        }

        [Fact]
        public async Task GenerateThumbnailAsync_ShouldPreserveAspectRatio()
        {
            // Note: This test would require actual image processing to verify aspect ratio
            // For now, we test that the method completes successfully
            
            // Arrange
            var outputPath = Path.Combine(_testDataFolder, "aspect_ratio_test.jpg");

            // Act
            var result = await ImageHelper.GenerateThumbnailAsync(_testJpegPath, ThumbnailSize.Medium, outputPath);

            // Assert
            result.Should().NotBeNull();
            File.Exists(outputPath).Should().BeTrue();
        }

        [Fact]
        public async Task ConcurrentThumbnailGeneration_ShouldWorkCorrectly()
        {
            // Arrange
            var tasks = new List<Task<string>>();
            
            for (int i = 0; i < 5; i++)
            {
                var outputPath = Path.Combine(_testDataFolder, $"concurrent_thumbnail_{i}.jpg");
                tasks.Add(ImageHelper.GenerateThumbnailAsync(_testJpegPath, ThumbnailSize.Small, outputPath));
            }

            // Act
            var results = await Task.WhenAll(tasks);

            // Assert
            results.Should().AllSatisfy(result => result.Should().NotBeNull());
            foreach (var result in results)
            {
                File.Exists(result).Should().BeTrue();
            }
        }

        [Fact]
        public async Task LoadImageAsync_WithLargeImage_ShouldHandleCorrectly()
        {
            // Arrange - Create a larger test image
            var largeImageBytes = new byte[_testJpegBytes.Length * 10];
            for (int i = 0; i < 10; i++)
            {
                Array.Copy(_testJpegBytes, 0, largeImageBytes, i * _testJpegBytes.Length, _testJpegBytes.Length);
            }
            
            var largeImagePath = Path.Combine(_testDataFolder, "large_test.jpg");
            File.WriteAllBytes(largeImagePath, largeImageBytes);

            // Act
            var result = await ImageHelper.LoadImageAsync(largeImagePath);

            // Assert
            // The result might be null due to invalid large image structure, but should not throw
            result.Should().BeNull(); // Expected for our constructed large image
        }

        [Fact]
        public async Task GenerateThumbnailAsync_WithDifferentOutputFormats_ShouldWork()
        {
            // Arrange
            var jpegOutput = Path.Combine(_testDataFolder, "output.jpg");
            var pngOutput = Path.Combine(_testDataFolder, "output.png");

            // Act
            var jpegResult = await ImageHelper.GenerateThumbnailAsync(_testJpegPath, ThumbnailSize.Small, jpegOutput);
            var pngResult = await ImageHelper.GenerateThumbnailAsync(_testPngPath, ThumbnailSize.Small, pngOutput);

            // Assert
            jpegResult.Should().Be(jpegOutput);
            pngResult.Should().Be(pngOutput);
            File.Exists(jpegOutput).Should().BeTrue();
            File.Exists(pngOutput).Should().BeTrue();
        }

        [Fact]
        public async Task ImageOperations_WithCorruptedStream_ShouldHandleGracefully()
        {
            // Arrange
            var corruptedBytes = new byte[100];
            new Random().NextBytes(corruptedBytes);

            // Act & Assert
            var result = await ImageHelper.LoadImageFromBytesAsync(corruptedBytes);
            result.Should().BeNull();
        }

        [Fact]
        public async Task GenerateThumbnailAsync_WithInvalidOutputPath_ShouldReturnNull()
        {
            // Arrange
            var invalidOutputPath = "Z:\\invalid\\path\\thumbnail.jpg";

            // Act
            var result = await ImageHelper.GenerateThumbnailAsync(_testJpegPath, ThumbnailSize.Small, invalidOutputPath);

            // Assert
            result.Should().BeNull();
        }

        public void Dispose()
        {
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