using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Logging.Abstractions;
using MusicPlayer.Models;
using MusicPlayer.Services;
using System.IO;
using System.Text;

namespace MusicPlayer.Benchmarks
{
    [Config(typeof(BenchmarkConfig))]
    [MemoryDiagnoser]
    public class PlaylistServiceBenchmarks
    {
        private PlaylistService _playlistService = null!;
        private List<Track> _tracks = null!;
        private string _tempDirectory = null!;

        [Params(10, 100, 1000)]
        public int TrackCount { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _playlistService = new PlaylistService(NullLogger<PlaylistService>.Instance);
            _tempDirectory = Path.Combine(Path.GetTempPath(), "PlaylistBenchmark");
            
            if (!Directory.Exists(_tempDirectory))
                Directory.CreateDirectory(_tempDirectory);

            _tracks = new List<Track>();
            for (int i = 0; i < TrackCount; i++)
            {
                _tracks.Add(new Track
                {
                    Id = i + 1,
                    Title = $"Track {i + 1}",
                    Artist = new Artist { Name = $"Artist {i + 1}" },
                    Album = new Album { Title = $"Album {i + 1}" },
                    FilePath = $"C:\\Music\\track{i + 1}.mp3",
                    Duration = TimeSpan.FromMinutes(3 + (i % 5))
                });
            }
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_tempDirectory))
                Directory.Delete(_tempDirectory, true);
        }

        [Benchmark]
        public async Task ExportM3U()
        {
            var filePath = Path.Combine(_tempDirectory, $"test_{TrackCount}.m3u");
            await _playlistService.ExportPlaylistAsync(_tracks, filePath, PlaylistFormat.M3U);
            File.Delete(filePath);
        }

        [Benchmark]
        public async Task ExportPLS()
        {
            var filePath = Path.Combine(_tempDirectory, $"test_{TrackCount}.pls");
            await _playlistService.ExportPlaylistAsync(_tracks, filePath, PlaylistFormat.PLS);
            File.Delete(filePath);
        }

        [Benchmark]
        public async Task ExportXSPF()
        {
            var filePath = Path.Combine(_tempDirectory, $"test_{TrackCount}.xspf");
            await _playlistService.ExportPlaylistAsync(_tracks, filePath, PlaylistFormat.XSPF);
            File.Delete(filePath);
        }

        [Benchmark]
        public async Task ImportM3U()
        {
            var filePath = Path.Combine(_tempDirectory, $"import_{TrackCount}.m3u");
            
            // Create test M3U file
            var content = new StringBuilder();
            content.AppendLine("#EXTM3U");
            foreach (var track in _tracks)
            {
                content.AppendLine($"#EXTINF:{(int)track.Duration.TotalSeconds},{track.Artist?.Name} - {track.Title}");
                content.AppendLine(track.FilePath);
            }
            
            await File.WriteAllTextAsync(filePath, content.ToString());
            
            var imported = await _playlistService.ImportPlaylistAsync(filePath);
            File.Delete(filePath);
            
            return imported.Count;
        }

        [Benchmark]
        public async Task RoundTripM3U()
        {
            var exportPath = Path.Combine(_tempDirectory, $"roundtrip_{TrackCount}.m3u");
            
            // Export
            await _playlistService.ExportPlaylistAsync(_tracks, exportPath, PlaylistFormat.M3U);
            
            // Import
            var imported = await _playlistService.ImportPlaylistAsync(exportPath);
            
            // Cleanup
            File.Delete(exportPath);
            
            return imported.Count;
        }
    }
}