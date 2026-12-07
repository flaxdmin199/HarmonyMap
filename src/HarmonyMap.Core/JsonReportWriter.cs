using System.Text.Json;
using System.Text.Json.Serialization;

namespace HarmonyMap.Core;

public static class JsonReportWriter
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string Serialize(HarmonyMapReport report)
        => JsonSerializer.Serialize(report, Options);

    public static void Write(HarmonyMapReport report, string path)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, Serialize(report));
    }
}
