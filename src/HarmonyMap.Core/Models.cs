namespace HarmonyMap.Core;

public sealed record HarmonyMapSummary(
    int AssembliesScanned,
    int AssembliesWithPatches,
    int PatchClasses,
    int PatchMethods,
    int Targets,
    int Conflicts,
    int Diagnostics);

public sealed record ScanDiagnostic(
    string Severity,
    string Code,
    string Message,
    string? Path = null);

public sealed record AssemblyReport(
    string Name,
    string Path,
    string? Version,
    string? ModId,
    string? ModName,
    string? ModVersion,
    int PatchClassCount,
    IReadOnlyList<AssemblyReferenceReport> References);

public sealed record AssemblyReferenceReport(string Name, string? Version);

public sealed record HarmonyMapReport(
    string ToolVersion,
    DateTimeOffset ScannedAt,
    string RootPath,
    HarmonyMapSummary Summary,
    IReadOnlyList<AssemblyReport> Assemblies,
    IReadOnlyList<PatchClassReport> PatchClasses,
    IReadOnlyList<TargetReport> Targets,
    IReadOnlyList<ConflictReport> Conflicts,
    IReadOnlyList<DependencyRiskReport> DependencyRisks,
    IReadOnlyList<ScanDiagnostic> Diagnostics);

public sealed record PatchClassReport(
    string ModId,
    string ModName,
    string AssemblyName,
    string AssemblyPath,
    string TypeName,
    IReadOnlyList<PatchMethodReport> Methods);

public sealed record PatchMethodReport(
    string Kind,
    string MethodName,
    string DeclaringType,
    string ModId,
    string ModName,
    string TargetKey,
    string? TargetType,
    string? TargetMethod,
    IReadOnlyList<string> ArgumentTypes,
    int? Priority,
    IReadOnlyList<string> Before,
    IReadOnlyList<string> After,
    bool UsesDynamicTarget);

public sealed record TargetReport(
    string Key,
    string? Type,
    string? Method,
    int PatchCount,
    int ModCount,
    IReadOnlyList<string> Mods,
    IReadOnlyList<PatchMethodReport> Patches);

public sealed record ConflictReport(
    string Severity,
    string TargetKey,
    string Reason,
    int PatchCount,
    IReadOnlyList<string> Mods,
    IReadOnlyList<PatchMethodReport> Patches);

public sealed record DependencyRiskReport(
    string ReferenceName,
    IReadOnlyList<string> Versions,
    IReadOnlyList<string> Assemblies,
    string Reason);

internal sealed record PatchTarget(string? TypeName, string? MethodName, IReadOnlyList<string> ArgumentTypes)
{
    public static readonly PatchTarget Empty = new(null, null, Array.Empty<string>());

    public string Key
    {
        get
        {
            var type = string.IsNullOrWhiteSpace(TypeName) ? "<unknown-type>" : TypeName!;
            var method = string.IsNullOrWhiteSpace(MethodName) ? "<all-methods>" : MethodName!;
            var args = ArgumentTypes.Count == 0 ? string.Empty : "(" + string.Join(", ", ArgumentTypes) + ")";
            return $"{type}.{method}{args}";
        }
    }
}

public sealed class ScanOptions
{
    public required string PluginsPath { get; init; }
    public string? GameAssembliesPath { get; init; }
    public bool Recursive { get; init; } = true;
    public bool IncludeDependencyRisks { get; init; } = true;
}
