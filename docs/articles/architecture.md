# Architecture

Music Player PC follows a clean architecture pattern with clear separation of concerns and dependency inversion.

## Overview

The application is built using the MVVM (Model-View-ViewModel) pattern with WinUI 3 and follows SOLID principles for maintainable and testable code.

## Architectural Layers

### Presentation Layer
- **Views**: WinUI 3 XAML pages and user controls
- **ViewModels**: Presentation logic and data binding
- **Converters**: Value converters for data binding
- **Behaviors**: Reusable UI behaviors

### Business Layer
- **Services**: Core business logic and operations
- **Models**: Domain entities and data structures
- **Interfaces**: Service contracts and abstractions

### Data Layer
- **Database**: Entity Framework Core with SQLite
- **External APIs**: Third-party service integrations
- **File System**: Local file operations and caching

## Core Components

### Dependency Injection Container
All services are registered in the DI container for loose coupling:

```csharp
// App.xaml.cs
services.AddSingleton<IAudioPlayerService, AudioPlayerService>();
services.AddSingleton<IMusicLibraryService, MusicLibraryService>();
services.AddSingleton<IMetadataFetcherService, MetadataFetcherService>();
```

### Service Interfaces

#### IAudioPlayerService
Handles audio playback, queue management, and playback state:
- Play/pause/stop operations
- Queue management with shuffle and repeat
- Volume control and crossfading
- Gapless playback support

#### IMusicLibraryService
Manages the music library and database operations:
- Track CRUD operations
- Search and filtering
- Database initialization and migrations
- Batch operations for performance

#### IMetadataFetcherService
Enriches track metadata using audio fingerprinting:
- Chromaprint fingerprint generation
- AcoustID API integration
- MusicBrainz metadata lookup
- Audio resampling and processing

#### ICoverArtService
Manages album artwork download and caching:
- Cover Art Archive integration
- Image processing and thumbnail generation
- Local caching with expiration
- Format detection and conversion

#### ILyricsService
Handles lyrics fetching and synchronization:
- LRCLib API integration
- LRC file parsing and validation
- Time-synchronized display
- Local lyrics file support

### MVVM Implementation

#### ViewModels
- Implement `INotifyPropertyChanged` for data binding
- Use `RelayCommand` for command binding
- Handle UI state and user interactions
- Coordinate between services and views

#### Models
- Plain C# objects (POCOs) for data representation
- Entity Framework entities for database mapping
- DTOs for API communication
- Validation attributes where appropriate

#### Views
- WinUI 3 XAML pages and controls
- Data binding to ViewModels
- Minimal code-behind (event handlers only)
- Responsive design with adaptive layouts

## Data Flow

### Typical User Action Flow
1. **User Interaction**: User clicks play button
2. **View**: Raises command through data binding
3. **ViewModel**: Handles command, calls service
4. **Service**: Performs business logic
5. **Model**: Data is updated
6. **ViewModel**: Notifies view of changes
7. **View**: Updates UI through data binding

### Audio Processing Pipeline
1. **File Selection**: User selects audio file
2. **Metadata Extraction**: TagLib# reads embedded tags
3. **Fingerprinting**: Chromaprint generates audio fingerprint
4. **Metadata Enrichment**: AcoustID/MusicBrainz lookup
5. **Cover Art**: Download from Cover Art Archive
6. **Database Storage**: Save enriched metadata
7. **UI Update**: Display updated information

## Design Patterns

### Repository Pattern
`MusicLibraryService` acts as a repository for track data:
- Abstracts database operations
- Provides consistent interface
- Enables easy testing with mocks

### Observer Pattern
- ViewModels implement `INotifyPropertyChanged`
- Services raise events for state changes
- Loose coupling between components

### Command Pattern
- UI commands implemented as `ICommand`
- Encapsulates user actions
- Enables undo/redo functionality

### Factory Pattern
- Service factory for creating instances
- Dependency injection container acts as factory
- Enables runtime service resolution

## Threading Model

### UI Thread
- All UI operations on main thread
- ViewModels update properties on UI thread
- Commands executed on UI thread

### Background Threads
- File I/O operations on background threads
- Network requests on background threads
- Audio processing on dedicated threads
- Database operations on background threads

### Synchronization
- `ConfigureAwait(false)` for library code
- `Dispatcher.BeginInvoke` for UI updates
- `SemaphoreSlim` for resource protection
- `CancellationToken` for operation cancellation

## Error Handling

### Exception Strategy
- Services catch and log exceptions
- ViewModels handle service exceptions
- Global exception handlers for unhandled exceptions
- User-friendly error messages in UI

### Logging
- Structured logging with `ILogger<T>`
- Different log levels (Debug, Info, Warning, Error)
- Log correlation for request tracking
- Telemetry integration for production monitoring

## Performance Considerations

### Memory Management
- Dispose pattern for resources
- Weak event patterns to prevent leaks
- Image caching with size limits
- Database connection pooling

### Async/Await
- All I/O operations are async
- Proper cancellation token usage
- ConfigureAwait for library code
- Avoid async void except for event handlers

### Caching
- In-memory caching for frequently accessed data
- File system caching for images and metadata
- Cache invalidation strategies
- LRU eviction policies

## Testing Architecture

### Unit Tests
- Service layer fully unit tested
- ViewModels tested with mocked services
- Helpers and utilities tested in isolation
- High code coverage (>80%)

### Integration Tests
- End-to-end workflow testing
- Real database and file operations
- External API integration testing
- Performance regression testing

### Benchmarks
- BenchmarkDotNet for performance testing
- Critical path performance monitoring
- Memory allocation tracking
- Regression detection

## Security Considerations

### Data Protection
- No sensitive data in logs
- Secure API key storage
- File path sanitization
- Input validation and sanitization

### Privacy
- Optional telemetry with user consent
- No personal data collection
- Local data storage only
- GDPR compliance considerations