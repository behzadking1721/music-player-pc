using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Logging.Abstractions;
using MusicPlayer.Services;
using System.IO;

namespace MusicPlayer.Benchmarks
{
    [Config(typeof(BenchmarkConfig))]
    [MemoryDiagnoser]
    public class CoverArtServiceBenchmarks
    {
        private CoverArtService _coverArtService = null!;
        private byte[] _imageData = null!;
        private string _tempDirectory = null!;

        [Params(200, 500, 1000)]
        public int ImageSize { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            var httpClient = new HttpClient();
            _coverArtService = new CoverArtService(httpClient, NullLogger<CoverArtService>.Instance);
            _tempDirectory = Path.Combine(Path.GetTempPath(), "CoverArtBenchmark");
            
            if (!Directory.Exists(_tempDirectory))
                Directory.CreateDirectory(_tempDirectory);

            // Generate dummy image data (simple bitmap header + data)
            var headerSize = 54;
            var imageDataSize = ImageSize * ImageSize * 3; // RGB
            _imageData = new byte[headerSize + imageDataSize];
            
            // Simple BMP header
            _imageData[0] = 0x42; // 'B'
            _imageData[1] = 0x4D; // 'M'
            
            var random = new Random(42);
            random.NextBytes(_imageData.AsSpan(headerSize));
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_tempDirectory))
                Directory.Delete(_tempDirectory, true);
        }

        [Benchmark]
        public async Task<byte[]> GenerateThumbnail()
        {
            using var stream = new MemoryStream(_imageData);
            return await _coverArtService.GenerateThumbnailAsync(stream, 150);
        }

        [Benchmark]
        public async Task<byte[]> ResizeImage()
        {
            using var stream = new MemoryStream(_imageData);
            return await _coverArtService.ResizeImageAsync(stream, 300, 300);
        }

        [Benchmark]
        public string DetectImageFormat()
        {
            return _coverArtService.DetectImageFormat(_imageData);
        }

        [Benchmark]
        public async Task SaveAndLoadImage()
        {
            var filePath = Path.Combine(_tempDirectory, $"test_{ImageSize}.jpg");
            
            // Save
            await File.WriteAllBytesAsync(filePath, _imageData);
            
            // Load
            var loaded = await File.ReadAllBytesAsync(filePath);
            
            // Cleanup
            File.Delete(filePath);
            
            return loaded.Length;
        }
    }
}