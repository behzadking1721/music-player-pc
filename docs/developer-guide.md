# Developer Guide

This guide covers everything you need to know to contribute to Music Player PC development.

## Development Environment

### Prerequisites
- **Visual Studio 2022** (Community or higher) with:
  - .NET 7.0 SDK
  - Windows App SDK
  - WinUI 3 project templates
- **Git** for version control
- **Windows 10/11** for WinUI 3 development

### Alternative IDEs
- **Visual Studio Code** with C# extension
- **JetBrains Rider**

## Getting Started

### Clone Repository
```bash
git clone https://github.com/USERNAME/REPOSITORY.git
cd music-player-pc
```

### Restore Dependencies
```bash
dotnet restore
```

### Build Solution
```bash
dotnet build
```

### Run Application
```bash
dotnet run --project MusicPlayerPC
```

## Project Structure

```
MusicPlayerPC/
├── Services/           # Business logic and data access
│   ├── Database/       # Entity Framework and database schema
│   ├── Audio/          # Audio processing and playback
│   └── External/       # Third-party API integrations
├── ViewModels/         # MVVM view models
├── Views/              # WinUI 3 pages and controls
├── Models/             # Data models and DTOs
├── Helpers/            # Utility classes and converters
├── Themes/             # XAML resource dictionaries
├── Strings/            # Localization resources
└── Tests/              # Unit and integration tests
    ├── Services/       # Service layer tests
    ├── ViewModels/     # ViewModel tests
    ├── Helpers/        # Helper tests
    └── Integration/    # End-to-end tests
```

## Architecture

### MVVM Pattern
- **Models**: Data structures and business entities
- **Views**: WinUI 3 XAML pages and controls
- **ViewModels**: Presentation logic and data binding

### Dependency Injection
Services are registered in `App.xaml.cs`:
```csharp
services.AddSingleton<IAudioPlayerService, AudioPlayerService>();
services.AddSingleton<IMusicLibraryService, MusicLibraryService>();
// ... other services
```

### Service Layer
- **IAudioPlayerService**: Audio playback and queue management
- **IMusicLibraryService**: Database operations and track management
- **IMetadataFetcherService**: Audio fingerprinting and metadata enrichment
- **ICoverArtService**: Album artwork download and caching
- **ILyricsService**: Lyrics fetching and synchronization

## Development Workflow

### 1. Create Feature Branch
```bash
git checkout -b feature/your-feature-name
```

### 2. Make Changes
- Follow existing code style and patterns
- Add unit tests for new functionality
- Update documentation as needed

### 3. Run Tests
```bash
# Unit tests
dotnet test Tests/Services/
dotnet test Tests/ViewModels/
dotnet test Tests/Helpers/

# Integration tests
dotnet test Tests/Integration/

# All tests
dotnet test
```

### 4. Run Benchmarks (Optional)
```bash
cd Benchmarks
dotnet run --configuration Release
```

### 5. Check Code Quality
```bash
# Static analysis
dotnet build --verbosity normal

# Code coverage
dotnet test --collect:"XPlat Code Coverage"
```

### 6. Commit and Push
```bash
git add .
git commit -m "feat: add your feature description"
git push origin feature/your-feature-name
```

### 7. Create Pull Request
- Use the PR template
- Ensure all checks pass
- Request review from maintainers

## Testing

### Unit Tests
- Use **xUnit** framework
- Mock dependencies with **Moq**
- Assert with **FluentAssertions**

Example:
```csharp
[Fact]
public async Task LoadLibraryAsync_ShouldLoadTracks()
{
    // Arrange
    var mockService = new Mock<IMusicLibraryService>();
    mockService.Setup(x => x.GetAllTracksAsync())
           .ReturnsAsync(testTracks);

    // Act
    await viewModel.LoadLibraryAsync();

    // Assert
    viewModel.Tracks.Should().HaveCount(3);
}
```

### Integration Tests
- Test complete workflows
- Use in-memory database
- Test with real file operations

### Benchmarks
- Use **BenchmarkDotNet**
- Focus on performance-critical operations
- Compare before/after optimizations

## Code Style

### Naming Conventions
- **Classes**: PascalCase (`AudioPlayerService`)
- **Methods**: PascalCase (`PlayAsync`)
- **Properties**: PascalCase (`CurrentTrack`)
- **Fields**: camelCase with underscore (`_audioPlayer`)
- **Constants**: PascalCase (`DefaultVolume`)

### File Organization
- One class per file
- Match filename to class name
- Group related classes in folders

### Documentation
- Use XML documentation comments
- Document public APIs
- Include usage examples for complex methods

## Debugging

### Logging
Use structured logging with `ILogger<T>`:
```csharp
_logger.LogInformation("Loading library with {TrackCount} tracks", tracks.Count);
_logger.LogError(ex, "Failed to load track {TrackId}", trackId);
```

### Debugging Tools
- **Visual Studio Debugger**: Set breakpoints and inspect variables
- **Output Window**: View debug output and logs
- **Performance Profiler**: Analyze memory and CPU usage

## Release Process

### Version Management
1. Update version in `Directory.Build.props`
2. Update `CHANGELOG.md`
3. Create release notes

### Local Release Preparation
```bash
.\scripts\prepare-release.ps1 -Version "1.0.0" -CreateTag
```

### Automated Release
1. Push tag to trigger release workflow
2. GitHub Actions builds and packages
3. Release created automatically

## Contributing Guidelines

### Code Review
- All changes require PR review
- Address feedback promptly
- Ensure CI passes before merge

### Issue Reporting
- Use issue templates
- Provide reproduction steps
- Include system information

### Feature Requests
- Discuss in GitHub Discussions first
- Create detailed specifications
- Consider backward compatibility

## Tools and Extensions

### Recommended VS Extensions
- **XAML Styler**: Format XAML consistently
- **CodeMaid**: Code cleanup and organization
- **SonarLint**: Real-time code quality feedback

### External Tools
- **Git**: Version control
- **DocFX**: Documentation generation
- **BenchmarkDotNet**: Performance testing
- **Sentry**: Error tracking and monitoring

## Resources

- **WinUI 3 Documentation**: [Microsoft Docs](https://docs.microsoft.com/en-us/windows/apps/winui/)
- **.NET Documentation**: [Microsoft Docs](https://docs.microsoft.com/en-us/dotnet/)
- **MVVM Pattern**: [Microsoft Docs](https://docs.microsoft.com/en-us/xamarin/xamarin-forms/enterprise-application-patterns/mvvm)
- **Dependency Injection**: [Microsoft Docs](https://docs.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)