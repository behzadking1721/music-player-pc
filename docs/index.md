# Music Player PC Documentation

Welcome to the comprehensive documentation for Music Player PC, a modern music player built with WinUI 3 and .NET 7.

## Quick Start

- **[User Guide](user-guide.md)** - Learn how to use Music Player PC
- **[Developer Guide](developer-guide.md)** - Set up development environment and contribute
- **[API Reference](api/)** - Complete API documentation
- **[Articles](articles/)** - In-depth technical articles

## Features

- **Advanced Audio Processing**: Chromaprint fingerprinting with AcoustID integration
- **Metadata Enrichment**: Automatic track information from MusicBrainz
- **Cover Art Management**: Download and cache album artwork with thumbnail generation
- **Lyrics Support**: Synchronized lyrics from LRCLib with real-time display
- **Playlist Management**: Import/export M3U, PLS, and XSPF playlists
- **Tag Editor**: Batch editing of audio file metadata using TagLib#
- **Localization**: English and Persian language support with RTL layout
- **Accessibility**: Screen reader support, keyboard navigation, and font scaling
- **Modern UI**: WinUI 3 with theme management and responsive design

## Architecture Overview

Music Player PC follows a clean architecture pattern with clear separation of concerns:

```
MusicPlayerPC/
├── Services/           # Core business logic
├── ViewModels/         # MVVM view models
├── Views/             # WinUI 3 pages and controls
├── Models/            # Data models and entities
├── Helpers/           # Utility classes
└── Tests/             # Comprehensive test suite
```

## Getting Started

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

## Documentation Sections

### For Users
- **[User Guide](user-guide.md)** - Complete guide for end users
- **[Troubleshooting](articles/troubleshooting.md)** - Common issues and solutions

### For Developers
- **[Developer Guide](developer-guide.md)** - Development setup and guidelines
- **[Architecture](articles/architecture.md)** - System architecture and design patterns
- **[Services](articles/services.md)** - Core services documentation
- **[ViewModels](articles/viewmodels.md)** - MVVM implementation details
- **[Testing](articles/testing.md)** - Unit, integration, and benchmark testing
- **[CI/CD](articles/ci-cd.md)** - Continuous integration and deployment
- **[Performance](articles/performance.md)** - Performance benchmarks and optimization

### Technical Articles
- **[Telemetry](articles/telemetry.md)** - Crash reporting and analytics
- **[Contributing](articles/contributing.md)** - How to contribute to the project
- **[Changelog](articles/changelog.md)** - Version history and changes

## Support

- **Issues**: [GitHub Issues](https://github.com/USERNAME/REPOSITORY/issues)
- **Discussions**: [GitHub Discussions](https://github.com/USERNAME/REPOSITORY/discussions)
- **Documentation**: This site

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/USERNAME/REPOSITORY/blob/main/LICENSE) file for details.