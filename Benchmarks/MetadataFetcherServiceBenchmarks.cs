using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Logging.Abstractions;
using MusicPlayer.Models;
using MusicPlayer.Services;
using System.IO;

namespace MusicPlayer.Benchmarks
{
    [Config(typeof(BenchmarkConfig))]
    [MemoryDiagnoser]
    public class MetadataFetcherServiceBenchmarks
    {
        private MetadataFetcherService _metadataService = null!;
        private Track _testTrack = null!;
        private byte[] _audioData = null!;

        [GlobalSetup]
        public void Setup()
        {
            var httpClient = new HttpClient();
            _metadataService = new MetadataFetcherService(httpClient, NullLogger<MetadataFetcherService>.Instance);
            
            _testTrack = new Track
            {
                Id = 1,
                Title = "Test Track",
                FilePath = "test.mp3",
                Duration = TimeSpan.FromMinutes(3)
            };

            // Generate dummy audio data (44.1kHz, 16-bit, mono, 3 seconds)
            var sampleRate = 44100;
            var duration = 3;
            var sampleCount = sampleRate * duration;
            _audioData = new byte[sampleCount * 2]; // 16-bit = 2 bytes per sample
            
            var random = new Random(42);
            random.NextBytes(_audioData);
        }

        [Benchmark]
        public string GenerateFingerprint()
        {
            return _metadataService.GenerateFingerprint(_audioData, 44100);
        }

        [Benchmark]
        public byte[] ResampleAudio()
        {
            return _metadataService.ResampleToMono(_audioData, 44100, 11025);
        }

        [Benchmark]
        public async Task<MusicBrainzMetadata?> FetchMetadata()
        {
            // Mock fingerprint for testing
            var fingerprint = "AQADtEmUaEkSRZEGHcmh";
            return await _metadataService.FetchMetadataFromFingerprintAsync(fingerprint, 180);
        }

        [Benchmark]
        public MusicBrainzMetadata ParseJsonResponse()
        {
            var json = """
            {
                "results": [{
                    "recordings": [{
                        "title": "Test Song",
                        "artist-credit": [{"artist": {"name": "Test Artist"}}],
                        "releases": [{"title": "Test Album", "date": "2023"}]
                    }]
                }]
            }
            """;
            
            return _metadataService.ParseMusicBrainzResponse(json);
        }
    }
}