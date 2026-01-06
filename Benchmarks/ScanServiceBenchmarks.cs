using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Logging.Abstractions;
using MusicPlayer.Services;
using System.IO;

namespace MusicPlayer.Benchmarks
{
    [Config(typeof(BenchmarkConfig))]
    [MemoryDiagnoser]
    public class ScanServiceBenchmarks
    {
        private ScanService _scanService = null!;
        private string _testDirectory = null!;
        private readonly string[] _testFiles = { "test1.mp3", "test2.wav", "test3.flac" };

        [Params(10, 100, 1000)]
        public int FileCount { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _scanService = new ScanService(NullLogger<ScanService>.Instance);
            _testDirectory = Path.Combine(Path.GetTempPath(), "BenchmarkTest");
            
            if (Directory.Exists(_testDirectory))
                Directory.Delete(_testDirectory, true);
            
            Directory.CreateDirectory(_testDirectory);
            
            // Create test files
            for (int i = 0; i < FileCount; i++)
            {
                var fileName = $"test{i}.mp3";
                var filePath = Path.Combine(_testDirectory, fileName);
                File.WriteAllBytes(filePath, new byte[1024]); // 1KB dummy file
            }
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_testDirectory))
                Directory.Delete(_testDirectory, true);
        }

        [Benchmark]
        public async Task<int> ScanDirectory()
        {
            var progress = new Progress<ScanProgress>();
            var result = await _scanService.ScanDirectoryAsync(_testDirectory, progress, CancellationToken.None);
            return result.Count;
        }

        [Benchmark]
        public bool IsAudioFile()
        {
            return _scanService.IsAudioFile("test.mp3");
        }

        [Benchmark]
        public async Task<List<string>> GetAudioFiles()
        {
            return await _scanService.GetAudioFilesAsync(_testDirectory);
        }
    }
}