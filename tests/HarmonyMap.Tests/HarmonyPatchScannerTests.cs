using System.Text.Json;
using HarmonyMap.Core;
using Xunit;

namespace HarmonyMap.Tests;

/// <summary>
/// Integration tests for the static Harmony patch scanner.
/// The fixture DLLs are compiled as project references and located at runtime via Assembly.Location.
/// </summary>
public sealed class HarmonyPatchScannerTests
{
    private static HarmonyMapReport ScanFixtures(bool recursive = false)
    {
        // Locate the directory that contains the fixture DLLs
        var modALocation = typeof(Example.ModA.Plugin).Assembly.Location;
        var pluginsDir = Path.GetDirectoryName(modALocation)!;
        return new HarmonyPatchScanner().Scan(new ScanOptions
        {
            PluginsPath = pluginsDir,
            Recursive = recursive
        });
    }

    // --- Basic scanning ---

    [Fact]
    public void Scan_finds_at_least_two_assemblies_with_patches()
    {
        var report = ScanFixtures();
        Assert.True(report.Summary.AssembliesWithPatches >= 2,
            $"Expected >= 2 assemblies with patches, got {report.Summary.AssembliesWithPatches}");
    }

    [Fact]
    public void Scan_finds_known_targets()
    {
        var report = ScanFixtures();

        Assert.Contains(report.Targets,
            t => t.Key.Contains("Game.Player.TakeDamage", StringComparison.Ordinal));
        Assert.Contains(report.Targets,
            t => t.Key.Contains("Game.World.Tick", StringComparison.Ordinal));
        Assert.Contains(report.Targets,
            t => t.Key.Contains("Game.Player.Heal", StringComparison.Ordinal));
    }

    // --- Conflict detection ---

    [Fact]
    public void Scan_detects_conflict_on_shared_target()
    {
        var report = ScanFixtures();

        var conflict = report.Conflicts
            .SingleOrDefault(c => c.TargetKey.Contains("Game.Player.TakeDamage", StringComparison.Ordinal));

        Assert.NotNull(conflict);
        Assert.Equal("warning", conflict.Severity);
        Assert.Contains(conflict.Patches, p => p.Kind == "Transpiler");
        Assert.Contains(conflict.Patches, p => p.Kind == "Prefix");
        Assert.True(conflict.Mods.Count >= 2, $"Expected >= 2 mods in conflict, got {conflict.Mods.Count}");
    }

    [Fact]
    public void Scan_reports_info_conflict_for_shared_save_target()
    {
        var report = ScanFixtures();

        var conflict = report.Conflicts
            .FirstOrDefault(c => c.TargetKey.Contains("Game.World.Save", StringComparison.Ordinal));

        Assert.NotNull(conflict);
        Assert.True(conflict.Severity is "info" or "warning");
    }

    // --- Priority and ordering ---

    [Fact]
    public void Scan_reads_harmony_priority()
    {
        var report = ScanFixtures();

        var prefix = report.PatchClasses
            .SelectMany(c => c.Methods)
            .FirstOrDefault(m => m.Kind == "Prefix"
                && m.TargetKey.Contains("Game.Player.TakeDamage", StringComparison.Ordinal));

        Assert.NotNull(prefix);
        Assert.Equal(200, prefix.Priority);
    }

    [Fact]
    public void Scan_reads_harmony_after_ordering()
    {
        var report = ScanFixtures();

        var savePatch = report.PatchClasses
            .SelectMany(c => c.Methods)
            .FirstOrDefault(m => m.TargetKey.Contains("Game.World.Save", StringComparison.Ordinal)
                && m.ModName.Contains("Mod A", StringComparison.OrdinalIgnoreCase));

        Assert.NotNull(savePatch);
        Assert.Contains("example.mod.b", savePatch.After);
    }

    // --- Dynamic target ---

    [Fact]
    public void Scan_flags_dynamic_target_method()
    {
        var report = ScanFixtures();

        var dynamic = report.PatchClasses
            .SelectMany(c => c.Methods)
            .Any(m => m.UsesDynamicTarget);

        Assert.True(dynamic, "Expected at least one patch with a runtime-resolved target.");
    }

    [Fact]
    public void Scan_adds_diagnostic_for_dynamic_target()
    {
        var report = ScanFixtures();

        Assert.Contains(report.Diagnostics,
            d => d.Code == "HM020" && d.Severity == "info");
    }

    // --- BepInPlugin metadata ---

    [Fact]
    public void Scan_reads_bepinplugin_metadata()
    {
        var report = ScanFixtures();

        var modA = report.Assemblies.FirstOrDefault(a => a.ModId == "example.mod.a");
        Assert.NotNull(modA);
        Assert.Equal("Example Mod A", modA.ModName);
        Assert.Equal("1.0.0", modA.ModVersion);
    }

    // --- HTML report ---

    [Fact]
    public void Html_report_contains_all_key_sections()
    {
        var report = ScanFixtures();
        var html = HtmlReportWriter.Render(report, "Fixture test report");

        Assert.Contains("Fixture test report", html);
        Assert.Contains("Conflict hot spots", html);
        Assert.Contains("Target map", html);
        Assert.Contains("Assemblies", html);
        Assert.Contains("Game.Player.TakeDamage", html);
        Assert.Contains("Example Mod A", html);
        Assert.Contains("Example Mod B", html);
    }

    [Fact]
    public void Html_report_has_no_external_resource_references()
    {
        var report = ScanFixtures();
        var html = HtmlReportWriter.Render(report);

        Assert.DoesNotContain("http://", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://cdn", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<link rel=", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script src=", html, StringComparison.OrdinalIgnoreCase);
    }

    // --- JSON report ---

    [Fact]
    public void Json_report_is_valid_and_round_trips()
    {
        var report = ScanFixtures();
        var json = JsonReportWriter.Serialize(report);

        Assert.False(string.IsNullOrWhiteSpace(json));
        var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.TryGetProperty("summary", out _), "Expected 'summary' property.");
        Assert.True(doc.RootElement.TryGetProperty("conflicts", out _), "Expected 'conflicts' property.");
        Assert.True(doc.RootElement.TryGetProperty("targets", out _), "Expected 'targets' property.");
    }

    // --- Edge cases ---

    [Fact]
    public void Scan_missing_path_throws_DirectoryNotFoundException()
    {
        Assert.Throws<DirectoryNotFoundException>(() =>
            new HarmonyPatchScanner().Scan(new ScanOptions { PluginsPath = @"Z:\does\not\exist" }));
    }

    [Fact]
    public void Scan_empty_folder_returns_empty_report_with_diagnostic()
    {
        var temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(temp);
        try
        {
            var report = new HarmonyPatchScanner().Scan(new ScanOptions { PluginsPath = temp });
            Assert.Equal(0, report.Summary.AssembliesScanned);
            Assert.Contains(report.Diagnostics, d => d.Code == "HM000");
        }
        finally
        {
            Directory.Delete(temp);
        }
    }
}
