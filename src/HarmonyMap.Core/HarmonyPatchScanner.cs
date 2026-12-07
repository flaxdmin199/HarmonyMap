using System.Reflection;
using Mono.Cecil;

namespace HarmonyMap.Core;

/// <summary>
/// Reads compiled plugin assemblies with Mono.Cecil and builds a map of Harmony patches.
/// The scanner never executes scanned assemblies.
/// </summary>
public sealed class HarmonyPatchScanner
{
    public HarmonyMapReport Scan(ScanOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.PluginsPath))
            throw new ArgumentException("PluginsPath is required.", nameof(options));

        var root = Path.GetFullPath(options.PluginsPath);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException($"Plugins path does not exist: {root}");

        var diagnostics = new List<ScanDiagnostic>();
        var assemblies = new List<AssemblyReport>();
        var patchClasses = new List<PatchClassReport>();

        var searchOption = options.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var dlls = Directory.EnumerateFiles(root, "*.dll", searchOption)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (dlls.Length == 0)
            diagnostics.Add(new ScanDiagnostic("warning", "HM000", "No .dll files found in the scanned folder.", root));

        using var resolver = new DefaultAssemblyResolver();
        AddSearchDirectories(resolver, root, options.Recursive);
        if (!string.IsNullOrWhiteSpace(options.GameAssembliesPath) && Directory.Exists(options.GameAssembliesPath))
            AddSearchDirectories(resolver, Path.GetFullPath(options.GameAssembliesPath), recursive: false);

        foreach (var dll in dlls)
        {
            try
            {
                using var assembly = AssemblyDefinition.ReadAssembly(dll, new ReaderParameters
                {
                    AssemblyResolver = resolver,
                    ReadSymbols = false,
                    InMemory = true,
                    ReadingMode = ReadingMode.Deferred
                });

                var plugin = ReadPluginMetadata(assembly);
                var references = assembly.MainModule.AssemblyReferences
                    .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(r => new AssemblyReferenceReport(r.Name, r.Version?.ToString()))
                    .ToArray();

                var found = new List<PatchClassReport>();
                foreach (var type in assembly.MainModule.Types.SelectMany(FlattenTypes))
                {
                    var report = ReadPatchClass(type, assembly, dll, plugin);
                    if (report is not null)
                        found.Add(report);
                }

                assemblies.Add(new AssemblyReport(
                    assembly.Name.Name,
                    dll,
                    assembly.Name.Version?.ToString(),
                    plugin.ModId,
                    plugin.ModName,
                    plugin.ModVersion,
                    found.Count,
                    references));

                patchClasses.AddRange(found);
            }
            catch (BadImageFormatException)
            {
                diagnostics.Add(new ScanDiagnostic("info", "HM001", "Skipped file: not a managed .NET assembly.", dll));
            }
            catch (Exception ex)
            {
                diagnostics.Add(new ScanDiagnostic("error", "HM002", $"Failed to scan assembly: {ex.GetType().Name}: {ex.Message}", dll));
            }
        }

        var patchMethods = patchClasses.SelectMany(c => c.Methods).ToArray();
        var targets = BuildTargets(patchMethods);
        var conflicts = DetectConflicts(targets);
        var dependencyRisks = options.IncludeDependencyRisks
            ? DetectDependencyRisks(assemblies)
            : Array.Empty<DependencyRiskReport>();

        foreach (var risk in dependencyRisks)
            diagnostics.Add(new ScanDiagnostic("warning", "HM010", risk.Reason));

        foreach (var dynamicPatch in patchMethods.Where(p => p.UsesDynamicTarget).Select(p => p.DeclaringType).Distinct(StringComparer.Ordinal))
            diagnostics.Add(new ScanDiagnostic("info", "HM020", $"{dynamicPatch} resolves its target at runtime (TargetMethod/TargetMethods). The static map may be incomplete for this patch."));

        var summary = new HarmonyMapSummary(
            AssembliesScanned: assemblies.Count,
            AssembliesWithPatches: assemblies.Count(a => a.PatchClassCount > 0),
            PatchClasses: patchClasses.Count,
            PatchMethods: patchMethods.Length,
            Targets: targets.Count,
            Conflicts: conflicts.Count,
            Diagnostics: diagnostics.Count);

        return new HarmonyMapReport(
            ToolVersion: ToolVersion(),
            ScannedAt: DateTimeOffset.UtcNow,
            RootPath: root,
            Summary: summary,
            Assemblies: assemblies.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToArray(),
            PatchClasses: patchClasses
                .OrderBy(c => c.ModName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.TypeName, StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            Targets: targets,
            Conflicts: conflicts,
            DependencyRisks: dependencyRisks,
            Diagnostics: diagnostics);
    }

    private static string ToolVersion()
        => typeof(HarmonyPatchScanner).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
           ?? typeof(HarmonyPatchScanner).Assembly.GetName().Version?.ToString()
           ?? "0.1.0";

    private static void AddSearchDirectories(DefaultAssemblyResolver resolver, string root, bool recursive)
    {
        resolver.AddSearchDirectory(root);
        if (!recursive)
            return;

        foreach (var dir in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories))
            resolver.AddSearchDirectory(dir);
    }

    private static IEnumerable<TypeDefinition> FlattenTypes(TypeDefinition type)
    {
        yield return type;
        foreach (var nested in type.NestedTypes.SelectMany(FlattenTypes))
            yield return nested;
    }

    // ---------- plugin metadata ----------

    private static PluginMetadata ReadPluginMetadata(AssemblyDefinition assembly)
    {
        foreach (var attr in assembly.CustomAttributes)
        {
            var meta = TryReadBepInPlugin(attr);
            if (meta is not null)
                return meta;
        }

        foreach (var type in assembly.MainModule.Types.SelectMany(FlattenTypes))
        {
            foreach (var attr in type.CustomAttributes)
            {
                var meta = TryReadBepInPlugin(attr);
                if (meta is not null)
                    return meta;
            }
        }

        var name = assembly.Name.Name;
        return new PluginMetadata(name, name, assembly.Name.Version?.ToString());
    }

    private static PluginMetadata? TryReadBepInPlugin(CustomAttribute attr)
    {
        if (!IsAttribute(attr, "BepInPlugin"))
            return null;

        var args = attr.ConstructorArguments.Select(a => a.Value?.ToString()).ToArray();
        return args.Length switch
        {
            >= 3 => new PluginMetadata(args[0] ?? "unknown", args[1] ?? args[0] ?? "unknown", args[2]),
            >= 1 => new PluginMetadata(args[0] ?? "unknown", args[0] ?? "unknown", null),
            _ => null
        };
    }

    // ---------- patch reading ----------

    private static PatchClassReport? ReadPatchClass(TypeDefinition type, AssemblyDefinition assembly, string assemblyPath, PluginMetadata plugin)
    {
        var classTarget = ReadHarmonyPatchTarget(type.CustomAttributes);
        var hasClassPatchAttribute = type.CustomAttributes.Any(a => IsAttribute(a, "HarmonyPatch"));
        var dynamicTarget = type.Methods.Any(m =>
            m.Name is "TargetMethod" or "TargetMethods" ||
            m.CustomAttributes.Any(a => IsAttribute(a, "HarmonyTargetMethod") || IsAttribute(a, "HarmonyTargetMethods")));

        var modId = plugin.ModId ?? assembly.Name.Name;
        var modName = plugin.ModName ?? modId;
        var methods = new List<PatchMethodReport>();

        foreach (var method in type.Methods)
        {
            if (method.IsConstructor || method.IsGetter || method.IsSetter || method.IsAddOn || method.IsRemoveOn)
                continue;

            var hasMethodPatchAttribute = method.CustomAttributes.Any(a => IsAttribute(a, "HarmonyPatch"));
            var kind = ReadPatchKind(method);

            if (kind is null && (hasClassPatchAttribute || hasMethodPatchAttribute))
                kind = InferPatchKindFromMethodName(method.Name);

            if (kind is null)
                continue;

            if (!hasClassPatchAttribute && !hasMethodPatchAttribute && !dynamicTarget)
                continue;

            var methodTarget = ReadHarmonyPatchTarget(method.CustomAttributes);
            var target = MergeTargets(classTarget, methodTarget);
            var ordering = ReadOrdering(method.CustomAttributes.Concat(type.CustomAttributes));
            var priority = ReadPriority(method.CustomAttributes.Concat(type.CustomAttributes));

            methods.Add(new PatchMethodReport(
                Kind: kind,
                MethodName: method.Name,
                DeclaringType: type.FullName,
                ModId: modId,
                ModName: modName,
                TargetKey: dynamicTarget && string.IsNullOrWhiteSpace(target.TypeName)
                    ? $"<runtime-target> {type.FullName}"
                    : target.Key,
                TargetType: target.TypeName,
                TargetMethod: target.MethodName,
                ArgumentTypes: target.ArgumentTypes,
                Priority: priority,
                Before: ordering.Before,
                After: ordering.After,
                UsesDynamicTarget: dynamicTarget));
        }

        if (methods.Count == 0)
            return null;

        return new PatchClassReport(
            modId,
            modName,
            assembly.Name.Name,
            assemblyPath,
            type.FullName,
            methods
                .OrderBy(m => m.TargetKey, StringComparer.OrdinalIgnoreCase)
                .ThenBy(m => m.Kind, StringComparer.OrdinalIgnoreCase)
                .ToArray());
    }

    private static PatchTarget ReadHarmonyPatchTarget(IEnumerable<CustomAttribute> attributes)
    {
        var current = PatchTarget.Empty;
        foreach (var attr in attributes.Where(a => IsAttribute(a, "HarmonyPatch")))
            current = MergeTargets(current, ReadHarmonyPatchTarget(attr));
        return current;
    }

    private static PatchTarget ReadHarmonyPatchTarget(CustomAttribute attr)
    {
        string? typeName = null;
        string? methodName = null;
        var argumentTypes = new List<string>();

        foreach (var arg in attr.ConstructorArguments)
            ReadTargetArgument(arg, ref typeName, ref methodName, argumentTypes);

        foreach (var prop in attr.Properties)
            ReadNamedTargetValue(prop.Name, prop.Argument, ref typeName, ref methodName, argumentTypes);

        foreach (var field in attr.Fields)
            ReadNamedTargetValue(field.Name, field.Argument, ref typeName, ref methodName, argumentTypes);

        return new PatchTarget(typeName, methodName, argumentTypes);
    }

    private static void ReadNamedTargetValue(string name, CustomAttributeArgument arg, ref string? typeName, ref string? methodName, List<string> argumentTypes)
    {
        var lower = name.ToLowerInvariant();

        if (lower.Contains("declaringtype") || lower == "type")
        {
            if (arg.Value is TypeReference typeRef)
                typeName ??= NormalizeTypeName(typeRef);
            else if (arg.Value is string text)
                typeName ??= text;
            return;
        }

        if (lower.Contains("methodname") || lower == "method")
        {
            if (arg.Value is string text)
                methodName ??= text;
            return;
        }

        if (lower.Contains("argument"))
            ReadTargetArgument(arg, ref typeName, ref methodName, argumentTypes);
    }

    private static void ReadTargetArgument(CustomAttributeArgument arg, ref string? typeName, ref string? methodName, List<string> argumentTypes)
    {
        switch (arg.Value)
        {
            case TypeReference typeRef:
                typeName ??= NormalizeTypeName(typeRef);
                return;

            case string text:
                methodName ??= text;
                return;

            case CustomAttributeArgument[] array:
                foreach (var item in array)
                {
                    switch (item.Value)
                    {
                        case TypeReference itemType:
                            argumentTypes.Add(NormalizeTypeName(itemType));
                            break;
                        case CustomAttributeArgument nested when nested.Value is TypeReference nestedType:
                            argumentTypes.Add(NormalizeTypeName(nestedType));
                            break;
                    }
                }
                return;
        }

        // Harmony MethodType enum: Normal = 0, Getter = 1, Setter = 2, Constructor = 3, StaticConstructor = 4.
        if (arg.Type.Name.Contains("MethodType", StringComparison.OrdinalIgnoreCase) && arg.Value is not null)
        {
            var value = Convert.ToInt32(arg.Value);
            methodName ??= value switch
            {
                3 => ".ctor",
                4 => ".cctor",
                _ => methodName
            };
        }
    }

    private static PatchTarget MergeTargets(PatchTarget first, PatchTarget second)
    {
        var args = second.ArgumentTypes.Count > 0 ? second.ArgumentTypes : first.ArgumentTypes;
        return new PatchTarget(
            string.IsNullOrWhiteSpace(second.TypeName) ? first.TypeName : second.TypeName,
            string.IsNullOrWhiteSpace(second.MethodName) ? first.MethodName : second.MethodName,
            args);
    }

    private static string? ReadPatchKind(MethodDefinition method)
    {
        foreach (var attr in method.CustomAttributes)
        {
            var name = AttributeShortName(attr);
            if (name.Equals("HarmonyPrefix", StringComparison.OrdinalIgnoreCase)) return "Prefix";
            if (name.Equals("HarmonyPostfix", StringComparison.OrdinalIgnoreCase)) return "Postfix";
            if (name.Equals("HarmonyTranspiler", StringComparison.OrdinalIgnoreCase)) return "Transpiler";
            if (name.Equals("HarmonyFinalizer", StringComparison.OrdinalIgnoreCase)) return "Finalizer";
            if (name.Equals("HarmonyILManipulator", StringComparison.OrdinalIgnoreCase)) return "ILManipulator";
            if (name.Equals("HarmonyReversePatch", StringComparison.OrdinalIgnoreCase)) return "ReversePatch";
        }
        return null;
    }

    private static string? InferPatchKindFromMethodName(string methodName) => methodName switch
    {
        "Prefix" => "Prefix",
        "Postfix" => "Postfix",
        "Transpiler" => "Transpiler",
        "Finalizer" => "Finalizer",
        "ILManipulator" => "ILManipulator",
        _ => null
    };

    private static int? ReadPriority(IEnumerable<CustomAttribute> attributes)
    {
        foreach (var attr in attributes)
        {
            if (!IsAttribute(attr, "HarmonyPriority"))
                continue;

            var value = attr.ConstructorArguments.FirstOrDefault().Value;
            if (value is int priority)
                return priority;
            if (value is not null && int.TryParse(value.ToString(), out var parsed))
                return parsed;
        }
        return null;
    }

    private static (IReadOnlyList<string> Before, IReadOnlyList<string> After) ReadOrdering(IEnumerable<CustomAttribute> attributes)
    {
        var before = new List<string>();
        var after = new List<string>();

        foreach (var attr in attributes)
        {
            if (IsAttribute(attr, "HarmonyBefore"))
                before.AddRange(ReadStringArray(attr));
            if (IsAttribute(attr, "HarmonyAfter"))
                after.AddRange(ReadStringArray(attr));
        }

        return (
            before.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            after.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private static IEnumerable<string> ReadStringArray(CustomAttribute attr)
    {
        foreach (var arg in attr.ConstructorArguments)
        {
            if (arg.Value is string text)
                yield return text;

            if (arg.Value is CustomAttributeArgument[] array)
            {
                foreach (var item in array)
                    if (item.Value is string itemText)
                        yield return itemText;
            }
        }
    }

    // ---------- aggregation ----------

    private static IReadOnlyList<TargetReport> BuildTargets(IReadOnlyList<PatchMethodReport> patches)
        => patches
            .GroupBy(p => p.TargetKey, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var mods = g.Select(p => p.ModName).Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
                return new TargetReport(
                    g.Key,
                    g.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.TargetType))?.TargetType,
                    g.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.TargetMethod))?.TargetMethod,
                    g.Count(),
                    mods.Length,
                    mods,
                    g.OrderBy(p => p.Kind, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(p => p.DeclaringType, StringComparer.OrdinalIgnoreCase)
                     .ToArray());
            })
            .OrderByDescending(t => t.PatchCount)
            .ThenBy(t => t.Key, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static IReadOnlyList<ConflictReport> DetectConflicts(IReadOnlyList<TargetReport> targets)
    {
        var result = new List<ConflictReport>();

        foreach (var target in targets)
        {
            if (target.PatchCount <= 1)
                continue;

            var ilPatches = target.Patches.Count(p => p.Kind is "Transpiler" or "ILManipulator" or "ReversePatch");
            var prefixes = target.Patches.Count(p => p.Kind == "Prefix");
            var hasExplicitOrder = target.Patches.Any(p => p.Priority is not null || p.Before.Count > 0 || p.After.Count > 0);
            var multiMod = target.ModCount > 1;

            var (severity, reason) = (ilPatches, prefixes, multiMod, hasExplicitOrder) switch
            {
                ( >= 2, _, true, _) => ("critical",
                    "Two or more IL-level patches from different mods rewrite the same method. Load order changes the generated IL and this is the classic silent breakage."),
                ( >= 1, _, true, _) => ("warning",
                    "An IL-level patch shares this target with another mod. Review ordering and whether the transpiler still finds its anchor instructions."),
                (0, >= 2, true, false) => ("warning",
                    "Several prefixes from different mods patch this method without explicit HarmonyPriority/Before/After ordering. A skipping prefix can cancel the others."),
                (_, _, true, _) => ("info",
                    "Multiple mods patch this method. Often safe, but this is the first place to look when behaviour changes."),
                _ => ("info",
                    "One mod applies multiple patches to this method.")
            };

            result.Add(new ConflictReport(severity, target.Key, reason, target.PatchCount, target.Mods, target.Patches));
        }

        return result
            .OrderBy(c => c.Severity switch { "critical" => 0, "warning" => 1, "info" => 2, _ => 3 })
            .ThenByDescending(c => c.PatchCount)
            .ThenBy(c => c.TargetKey, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IReadOnlyList<DependencyRiskReport> DetectDependencyRisks(IReadOnlyList<AssemblyReport> assemblies)
    {
        var risks = new List<DependencyRiskReport>();

        var references = assemblies
            .SelectMany(a => a.References.Select(r => new
            {
                Assembly = a.Name,
                Reference = r.Name,
                Version = r.Version ?? "unknown"
            }))
            .Where(x => !IsFrameworkReference(x.Reference));

        foreach (var group in references.GroupBy(x => x.Reference, StringComparer.OrdinalIgnoreCase))
        {
            var versions = group.Select(x => x.Version)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (versions.Length <= 1)
                continue;

            var users = group
                .Select(x => $"{x.Assembly} -> {x.Reference} {x.Version}")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            risks.Add(new DependencyRiskReport(
                group.Key,
                versions,
                users,
                $"Plugins reference {group.Key} with different versions: {string.Join(", ", versions)}. Only one version is loaded at runtime."));
        }

        return risks.OrderBy(r => r.ReferenceName, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool IsFrameworkReference(string name)
        => name.StartsWith("System", StringComparison.OrdinalIgnoreCase)
           || name.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase)
           || name.Equals("mscorlib", StringComparison.OrdinalIgnoreCase)
           || name.Equals("netstandard", StringComparison.OrdinalIgnoreCase);

    private static bool IsAttribute(CustomAttribute attr, string shortName)
        => AttributeShortName(attr).Equals(shortName, StringComparison.OrdinalIgnoreCase);

    private static string AttributeShortName(CustomAttribute attr)
    {
        var name = attr.AttributeType.Name;
        return name.EndsWith("Attribute", StringComparison.OrdinalIgnoreCase)
            ? name[..^"Attribute".Length]
            : name;
    }

    private static string NormalizeTypeName(TypeReference type) => type.FullName.Replace('/', '+');

    private sealed record PluginMetadata(string? ModId, string? ModName, string? ModVersion);
}
