using System.Text.Json.Serialization;

namespace MusicPlayer.Models;

public class MusicBrainzMetadata
{
    public string? RecordingId { get; set; }
    public string? Title { get; set; }
    public string? ArtistName { get; set; }
    public string? ArtistId { get; set; }
    public string? AlbumTitle { get; set; }
    public string? ReleaseId { get; set; }
    public string? ReleaseDate { get; set; }
    public int? TrackNumber { get; set; }
    public int? Duration { get; set; }
    public List<string> Genres { get; set; } = new();
    public string? CoverArtUrl { get; set; }
}

public class MusicBrainzRecording
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("length")]
    public int? Length { get; set; }

    [JsonPropertyName("artist-credit")]
    public List<MusicBrainzArtistCredit>? ArtistCredit { get; set; }

    [JsonPropertyName("releases")]
    public List<MusicBrainzRelease>? Releases { get; set; }

    [JsonPropertyName("genres")]
    public List<MusicBrainzGenre>? Genres { get; set; }
}

public class MusicBrainzArtistCredit
{
    [JsonPropertyName("artist")]
    public MusicBrainzArtist? Artist { get; set; }
}

public class MusicBrainzArtist
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class MusicBrainzRelease
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("date")]
    public string? Date { get; set; }

    [JsonPropertyName("media")]
    public List<MusicBrainzMedia>? Media { get; set; }

    [JsonPropertyName("release-group")]
    public MusicBrainzReleaseGroup? ReleaseGroup { get; set; }
}

public class MusicBrainzMedia
{
    [JsonPropertyName("track")]
    public List<MusicBrainzTrack>? Track { get; set; }
}

public class MusicBrainzTrack
{
    [JsonPropertyName("position")]
    public int? Position { get; set; }

    [JsonPropertyName("recording")]
    public MusicBrainzRecording? Recording { get; set; }
}

public class MusicBrainzReleaseGroup
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }
}

public class MusicBrainzGenre
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

