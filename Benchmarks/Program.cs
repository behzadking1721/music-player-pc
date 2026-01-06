using BenchmarkDotNet.Running;
using MusicPlayer.Benchmarks;

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);