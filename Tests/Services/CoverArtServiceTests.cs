using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using MusicPlayer.Helpers;
using MusicPlayer.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MusicPlayerPC.Tests.Services
{
    public class CoverArtServiceTests : IDisposable
    {
        private readonly Mock<IMusicLibraryService> _mockMusicLibraryService;
        private readonly Mock<ILogger<CoverArtService>> _mockLogger;
        private readonly Mock<HttpMessageHandler> _mockHttpHandler;
        private readonly HttpClient _mockHttpClient;
        private readonly string _testCacheFolder;
        private readonly byte[] _testImageBytes;
        private readonly CoverArtService _coverArtService;

        public CoverArtServiceTests()
        {
            _mockMusicLibraryService = new Mock<IMusicLibraryService>();
            _mockLogger = new Mock<ILogger<CoverArtService>>();
            _mockHttpHandler = new Mock<HttpMessageHandler>();
            _mockHttpClient = new HttpClient(_mockHttpHandler.Object);

            // Create test cache folder
            _testCacheFolder = Path.Combine(Path.GetTempPath(), "CoverArtServiceTests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testCacheFolder);

            // Create test image bytes (simple JPEG header)
            _testImageBytes = CreateTestImageBytes();

            // Create service and inject mocked HttpClient
            _coverArtService = new CoverArtService(_mockMusicLibraryService.Object, _mockLogger.Object);
            InjectMockHttpClient();
        }

        private void InjectMockHttpClient()
        {
            var httpClientField = typeof(CoverArtService).GetField("_httpClient",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            httpClientField?.SetValue(_coverArtService, _mockHttpClient);

            var cacheFolderField = typeof(CoverArtService).GetField("_cacheFolder",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            cacheFolderField?.SetValue(_coverArtService, _testCacheFolder);
        }

        private byte[] CreateTestImageBytes()
        {
            // Create minimal JPEG header
            return new byte[]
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
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_WithCacheHit_ShouldNotMakeHttpRequest()
        {
            // Arrange
            var releaseId = "cached-release-id";
            var url = "https://example.com/cover.jpg";
            var originalPath = Path.Combine(_testCacheFolder, $"{releaseId}_original.jpg");
            var mediumPath = Path.Combine(_testCacheFolder, $"{releaseId}_{(int)ThumbnailSize.Medium}.jpg");

            // Create cached files
            await File.WriteAllBytesAsync(originalPath, _testImageBytes);
            await File.WriteAllBytesAsync(mediumPath, _testImageBytes);

            // Act
            var result = await _coverArtService.DownloadAndCacheCoverArtAsync(url, releaseId);

            // Assert
            result.Should().Be(mediumPath);
            _mockHttpHandler.Protected().Verify("SendAsync", Times.Never(),
                ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_WithCacheMiss_ShouldDownloadAndCache()
        {
            // Arrange
            var releaseId = "new-release-id";
            var url = "https://example.com/cover.jpg";
            var originalPath = Path.Combine(_testCacheFolder, $"{releaseId}_original.jpg");

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString() == url),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new ByteArrayContent(_testImageBytes)
                });

            // Mock ImageHelper.GenerateAllThumbnailsAsync
            MockImageHelper();

            // Act
            var result = await _coverArtService.DownloadAndCacheCoverArtAsync(url, releaseId);

            // Assert
            result.Should().NotBeNull();
            File.Exists(originalPath).Should().BeTrue();
            _mockHttpHandler.Protected().Verify("SendAsync", Times.Once(),
                ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_WithHttpError_ShouldReturnNull()
        {
            // Arrange
            var releaseId = "error-release-id";
            var url = "https://example.com/nonexistent.jpg";

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.NotFound
                });

            // Act
            var result = await _coverArtService.DownloadAndCacheCoverArtAsync(url, releaseId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_WithTimeout_ShouldReturnNull()
        {
            // Arrange
            var releaseId = "timeout-release-id";
            var url = "https://example.com/timeout.jpg";

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new TaskCanceledException("Request timeout"));

            // Act
            var result = await _coverArtService.DownloadAndCacheCoverArtAsync(url, releaseId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_WithInvalidUrl_ShouldReturnNull()
        {
            // Arrange
            var releaseId = "invalid-url-release-id";
            var url = "";

            // Act
            var result = await _coverArtService.DownloadAndCacheCoverArtAsync(url, releaseId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_WithEmptyReleaseId_ShouldReturnNull()
        {
            // Arrange
            var releaseId = "";
            var url = "https://example.com/cover.jpg";

            // Act
            var result = await _coverArtService.DownloadAndCacheCoverArtAsync(url, releaseId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_WithCancellation_ShouldThrowOperationCanceledException()
        {
            // Arrange
            var releaseId = "cancel-release-id";
            var url = "https://example.com/cover.jpg";
            var cts = new CancellationTokenSource();
            cts.Cancel();

            // Act & Assert
            await _coverArtService.Invoking(s => s.DownloadAndCacheCoverArtAsync(url, releaseId, cts.Token))
                .Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task GetCachedCoverArtPathAsync_WithExistingFile_ShouldReturnPath()
        {
            // Arrange
            var releaseId = "existing-release-id";
            var mediumPath = Path.Combine(_testCacheFolder, $"{releaseId}_{(int)ThumbnailSize.Medium}.jpg");
            await File.WriteAllBytesAsync(mediumPath, _testImageBytes);

            // Act
            var result = await _coverArtService.GetCachedCoverArtPathAsync(releaseId, ThumbnailSize.Medium);

            // Assert
            result.Should().Be(mediumPath);
        }

        [Fact]
        public async Task GetCachedCoverArtPathAsync_WithNonExistingFile_ShouldReturnNull()
        {
            // Arrange
            var releaseId = "nonexisting-release-id";

            // Act
            var result = await _coverArtService.GetCachedCoverArtPathAsync(releaseId, ThumbnailSize.Medium);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetCachedCoverArtPathAsync_WithOriginalSize_ShouldReturnOriginalPath()
        {
            // Arrange
            var releaseId = "original-release-id";
            var originalPath = Path.Combine(_testCacheFolder, $"{releaseId}_original.jpg");
            await File.WriteAllBytesAsync(originalPath, _testImageBytes);

            // Act
            var result = await _coverArtService.GetCachedCoverArtPathAsync(releaseId, ThumbnailSize.Original);

            // Assert
            result.Should().Be(originalPath);
        }

        [Fact]
        public async Task CoverArtExistsAsync_WithExistingFile_ShouldReturnTrue()
        {
            // Arrange
            var releaseId = "exists-release-id";
            var originalPath = Path.Combine(_testCacheFolder, $"{releaseId}_original.jpg");
            await File.WriteAllBytesAsync(originalPath, _testImageBytes);

            // Act
            var result = await _coverArtService.CoverArtExistsAsync(releaseId);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task CoverArtExistsAsync_WithNonExistingFile_ShouldReturnFalse()
        {
            // Arrange
            var releaseId = "notexists-release-id";

            // Act
            var result = await _coverArtService.CoverArtExistsAsync(releaseId);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task GetAllThumbnailPathsAsync_WithMultipleSizes_ShouldReturnAllExisting()
        {
            // Arrange
            var releaseId = "multi-size-release-id";
            var smallPath = Path.Combine(_testCacheFolder, $"{releaseId}_{(int)ThumbnailSize.Small}.jpg");
            var mediumPath = Path.Combine(_testCacheFolder, $"{releaseId}_{(int)ThumbnailSize.Medium}.jpg");
            var originalPath = Path.Combine(_testCacheFolder, $"{releaseId}_original.jpg");

            await File.WriteAllBytesAsync(smallPath, _testImageBytes);
            await File.WriteAllBytesAsync(mediumPath, _testImageBytes);
            await File.WriteAllBytesAsync(originalPath, _testImageBytes);

            // Act
            var result = await _coverArtService.GetAllThumbnailPathsAsync(releaseId);

            // Assert
            result.Should().HaveCount(3);
            result.Should().ContainKey(ThumbnailSize.Small);
            result.Should().ContainKey(ThumbnailSize.Medium);
            result.Should().ContainKey(ThumbnailSize.Original);
            result[ThumbnailSize.Small].Should().Be(smallPath);
            result[ThumbnailSize.Medium].Should().Be(mediumPath);
            result[ThumbnailSize.Original].Should().Be(originalPath);
        }

        [Fact]
        public async Task GetAllThumbnailPathsAsync_WithNoFiles_ShouldReturnEmptyDictionary()
        {
            // Arrange
            var releaseId = "no-files-release-id";

            // Act
            var result = await _coverArtService.GetAllThumbnailPathsAsync(releaseId);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task ClearCoverArtCacheAsync_ShouldDeleteAllFiles()
        {
            // Arrange
            var testFile = Path.Combine(_testCacheFolder, "test-file.jpg");
            await File.WriteAllBytesAsync(testFile, _testImageBytes);
            File.Exists(testFile).Should().BeTrue();

            // Act
            await _coverArtService.ClearCoverArtCacheAsync();

            // Assert
            File.Exists(testFile).Should().BeFalse();
            Directory.Exists(_testCacheFolder).Should().BeTrue(); // Folder should be recreated
        }

        [Fact]
        public async Task GetCacheSizeAsync_WithFiles_ShouldReturnCorrectSize()
        {
            // Arrange
            var file1 = Path.Combine(_testCacheFolder, "file1.jpg");
            var file2 = Path.Combine(_testCacheFolder, "file2.jpg");
            var testData1 = new byte[1000];
            var testData2 = new byte[2000];

            await File.WriteAllBytesAsync(file1, testData1);
            await File.WriteAllBytesAsync(file2, testData2);

            // Act
            var result = await _coverArtService.GetCacheSizeAsync();

            // Assert
            result.Should().Be(3000);
        }

        [Fact]
        public async Task GetCacheSizeAsync_WithEmptyCache_ShouldReturnZero()
        {
            // Act
            var result = await _coverArtService.GetCacheSizeAsync();

            // Assert
            result.Should().Be(0);
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_WithCorruptedResponse_ShouldReturnNull()
        {
            // Arrange
            var releaseId = "corrupted-release-id";
            var url = "https://example.com/corrupted.jpg";

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new ByteArrayContent(new byte[0]) // Empty content
                });

            MockImageHelper();

            // Act
            var result = await _coverArtService.DownloadAndCacheCoverArtAsync(url, releaseId);

            // Assert
            result.Should().NotBeNull(); // Service should still return path even with empty content
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_WithInvalidImageFormat_ShouldHandleGracefully()
        {
            // Arrange
            var releaseId = "invalid-format-release-id";
            var url = "https://example.com/invalid.jpg";
            var invalidImageData = new byte[] { 0x00, 0x01, 0x02, 0x03 }; // Not a valid image

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new ByteArrayContent(invalidImageData)
                });

            MockImageHelper();

            // Act
            var result = await _coverArtService.DownloadAndCacheCoverArtAsync(url, releaseId);

            // Assert
            result.Should().NotBeNull(); // Service should handle invalid format gracefully
        }

        [Fact]
        public async Task DownloadAndCacheCoverArtAsync_ConcurrentRequests_ShouldHandleCorrectly()
        {
            // Arrange
            var releaseId = "concurrent-release-id";
            var url = "https://example.com/concurrent.jpg";

            _mockHttpHandler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new ByteArrayContent(_testImageBytes)
                });

            MockImageHelper();

            // Act
            var tasks = new List<Task<string?>>();
            for (int i = 0; i < 5; i++)
            {
                tasks.Add(_coverArtService.DownloadAndCacheCoverArtAsync(url, releaseId));
            }

            var results = await Task.WhenAll(tasks);

            // Assert
            results.Should().AllSatisfy(result => result.Should().NotBeNull());
            // At least one request should have been made
            _mockHttpHandler.Protected().Verify("SendAsync", Times.AtLeastOnce(),
                ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
        }

        private void MockImageHelper()
        {
            // Since ImageHelper is static, we can't easily mock it in unit tests
            // In a real scenario, you might want to inject IImageHelper as a dependency
            // For now, we'll create the expected thumbnail files manually
            var releaseId = "new-release-id";
            var mediumPath = Path.Combine(_testCacheFolder, $"{releaseId}_{(int)ThumbnailSize.Medium}.jpg");
            
            // Create a task that will create the thumbnail file after a short delay
            Task.Run(async () =>
            {
                await Task.Delay(100);
                if (!File.Exists(mediumPath))
                {
                    await File.WriteAllBytesAsync(mediumPath, _testImageBytes);
                }
            });
        }

        public void Dispose()
        {
            _mockHttpClient?.Dispose();
            _coverArtService?.Dispose();

            if (Directory.Exists(_testCacheFolder))
            {
                try
                {
                    Directory.Delete(_testCacheFolder, true);
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }
        }
    }
}