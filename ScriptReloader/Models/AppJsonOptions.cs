using System.Text.Json;

namespace ScriptReloader.Models;

/// <summary>Canonical JSON serialization settings for app persistence and docker output parsing.</summary>
public static class AppJsonOptions
{
    public static JsonSerializerOptions Read { get; } = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static JsonSerializerOptions WriteIndented { get; } = new()
    {
        WriteIndented = true,
    };
}
