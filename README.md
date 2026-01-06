# Music Player PC

<div align="center">
  <img src="branding/logos/logo-full.svg" alt="Music Player PC" width="300">
</div>

<div align="center">

🌐 **[Visit Landing Page](https://USERNAME.github.io/REPOSITORY/)** | 📖 **[Documentation](https://USERNAME.github.io/REPOSITORY/docs/)** | 📥 **[Download](https://USERNAME.github.io/REPOSITORY/download.html)**

</div>

[![Build Status](https://github.com/USERNAME/REPOSITORY/actions/workflows/ci.yml/badge.svg)](https://github.com/USERNAME/REPOSITORY/actions/workflows/ci.yml)
[![Coverage](https://img.shields.io/endpoint?url=https://gist.githubusercontent.com/USERNAME/GIST_ID/raw/coverage-badge.json)](https://USERNAME.github.io/REPOSITORY/coverage/)
[![Tests](https://github.com/USERNAME/REPOSITORY/actions/workflows/coverage.yml/badge.svg)](https://github.com/USERNAME/REPOSITORY/actions/workflows/coverage.yml)
[![Quality Gate Status](https://sonarcloud.io/api/project_badges/measure?project=music-player-pc&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=music-player-pc)
[![Maintainability Rating](https://sonarcloud.io/api/project_badges/measure?project=music-player-pc&metric=sqale_rating)](https://sonarcloud.io/summary/new_code?id=music-player-pc)
[![Reliability Rating](https://sonarcloud.io/api/project_badges/measure?project=music-player-pc&metric=reliability_rating)](https://sonarcloud.io/summary/new_code?id=music-player-pc)
[![Security Rating](https://sonarcloud.io/api/project_badges/measure?project=music-player-pc&metric=security_rating)](https://sonarcloud.io/summary/new_code?id=music-player-pc)
[![Latest Release](https://img.shields.io/github/v/release/USERNAME/REPOSITORY)](https://github.com/USERNAME/REPOSITORY/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/USERNAME/REPOSITORY/total)](https://github.com/USERNAME/REPOSITORY/releases)
[![.NET](https://img.shields.io/badge/.NET-7.0-blue)](https://dotnet.microsoft.com/download/dotnet/7.0)
[![WinUI 3](https://img.shields.io/badge/WinUI-3.0-purple)](https://docs.microsoft.com/en-us/windows/apps/winui/)

A modern, feature-rich music player built with WinUI 3 and .NET 7, featuring advanced audio fingerprinting, metadata enrichment, and comprehensive playlist management.

## 📚 Documentation

Comprehensive documentation is available:

- **[📖 Documentation Site](https://USERNAME.github.io/REPOSITORY/)** - Complete documentation
- **[👤 User Guide](https://USERNAME.github.io/REPOSITORY/user-guide.html)** - How to use Music Player PC
- **[👨‍💻 Developer Guide](https://USERNAME.github.io/REPOSITORY/developer-guide.html)** - Development setup and contribution
- **[🔧 API Reference](https://USERNAME.github.io/REPOSITORY/api/)** - Complete API documentation
- **[📝 Articles](https://USERNAME.github.io/REPOSITORY/articles/)** - Technical deep-dives

## 🎵 Features

- **Advanced Audio Processing**: Chromaprint fingerprinting with AcoustID integration
- **Metadata Enrichment**: Automatic track information from MusicBrainz
- **Cover Art Management**: Download and cache album artwork with thumbnail generation
- **Lyrics Support**: Synchronized lyrics from LRCLib with real-time display
- **Playlist Management**: Import/export M3U, PLS, and XSPF playlists
- **Tag Editor**: Batch editing of audio file metadata using TagLib#
- **Localization**: English and Persian language support with RTL layout
- **Accessibility**: Screen reader support, keyboard navigation, and font scaling
- **Modern UI**: WinUI 3 with theme management and responsive design

## 📈 Performance Benchmarks

View detailed performance benchmarks: [Benchmark Results](https://USERNAME.github.io/REPOSITORY/)

### Running Benchmarks Locally

```bash
cd Benchmarks
dotnet run --configuration Release
```

**Note**: Benchmark results may vary significantly between different hardware configurations. The published results are from GitHub Actions runners and should be used for relative performance comparisons only.

### Benchmark Categories
- **ScanService**: Directory scanning with different file counts
- **MetadataFetcherService**: Audio fingerprinting and metadata fetching
- **CoverArtService**: Image processing and thumbnail generation
- **PlaylistService**: Playlist import/export operations

## 📊 Code Coverage

Current test coverage: [![Coverage](https://img.shields.io/endpoint?url=https://gist.githubusercontent.com/USERNAME/GIST_ID/raw/coverage-badge.json)](https://USERNAME.github.io/REPOSITORY/coverage/)

View detailed coverage report: [Coverage Dashboard](https://USERNAME.github.io/REPOSITORY/coverage/)

### Coverage Requirements
- **Minimum Threshold**: 80%
- **CI Failure**: Build fails if coverage drops below threshold
- **Automated Reports**: HTML reports generated on every push to main branch

## 🏗️ Architecture

```
MusicPlayerPC/
├── Services/           # Core business logic
├── ViewModels/         # MVVM view models
├── Views/             # WinUI 3 pages and controls
├── Models/            # Data models and entities
├── Helpers/           # Utility classes
└── Tests/             # Comprehensive test suite
    ├── Services/      # Service unit tests
    ├── ViewModels/    # ViewModel unit tests
    ├── Helpers/       # Helper unit tests
    └── Integration/   # End-to-end integration tests
```

## 🧪 Testing Strategy

- **Unit Tests**: xUnit with FluentAssertions and Moq
- **Integration Tests**: Real file operations and database interactions
- **Coverage Tools**: dotnet-coverage with Cobertura reports
- **CI/CD**: GitHub Actions with automated testing and deployment

### Test Categories
- **Services**: Audio processing, metadata fetching, playlist management
- **ViewModels**: UI logic and command handling
- **Helpers**: Utility functions and image processing
- **Integration**: Complete workflow testing with real dependencies

## 🚀 Getting Started

### Prerequisites
- .NET 7.0 SDK
- Windows 10/11 (for WinUI 3)
- Visual Studio 2022 or VS Code

### Installation
```bash
git clone https://github.com/USERNAME/REPOSITORY.git
cd music-player-pc
dotnet restore
dotnet build
```

### Running Tests
```bash
# Unit tests
dotnet test Tests/Services/
dotnet test Tests/ViewModels/
dotnet test Tests/Helpers/

# Integration tests
dotnet test Tests/Integration/

# Coverage report
dotnet-coverage collect "dotnet test Tests/" -f cobertura -o coverage.xml
reportgenerator -reports:coverage.xml -targetdir:coverage-report -reporttypes:Html
```

## 📈 CI/CD Pipeline

- **Build**: Automated builds on Windows and Linux
- **Tests**: Unit and integration test execution
- **Coverage**: Automated coverage reporting with threshold enforcement
- **Deployment**: MSIX package generation for releases
- **Pages**: Coverage dashboard deployment to GitHub Pages

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Ensure tests pass and coverage meets threshold (≥80%)
4. Submit a pull request

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🔗 Links

- [Coverage Dashboard](https://USERNAME.github.io/REPOSITORY/coverage/)
- [GitHub Actions](https://github.com/USERNAME/REPOSITORY/actions)
- [Releases](https://github.com/USERNAME/REPOSITORY/releases)