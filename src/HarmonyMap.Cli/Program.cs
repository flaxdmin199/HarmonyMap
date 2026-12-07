using HarmonyMap.Core;
using Spectre.Console;

try
{
    return Run(args);
}
catch (Exception ex)
{
    AnsiConsole.MarkupLine($"[red]Error:[/] {Markup.Escape(ex.Message)}");
    if (Environment.GetEnvironmentVariable("HMAP_DEBUG") == "1")
        AnsiConsole.WriteException(ex);
    return 1;
}

static int Run(string[] args)
{
    if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
    {
        PrintHelp();
        return 0;
    }

    string? plugins = null;
    string? game = null;
    var html = "harmony-map.html";
    string? json = null;
    var title = "HarmonyMap report";
    var failOnConflict = false;
    var recursive = true;

    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];
        switch (arg)
        {
            case "scan":
                break;
            case "--plugins":
            case "-p":
                plugins = ReadValue(args, ref i, arg);
                break;
            case "--game":
            case "-g":
                game = ReadValue(args, ref i, arg);
                break;
            case "--html":
            case "-o":
                html = ReadValue(args, ref i, arg);
                break;
            case "--json":
                json = ReadValue(args, ref i, arg);
                break;
            case "--title":
                title = ReadValue(args, ref i, arg);
                break;
            case "--fail-on-conflict":
                failOnConflict = true;
                break;
            case "--no-recursive":
                recursive = false;
                break;
            default:
                if (arg.StartsWith('-'))
                    throw new ArgumentException($"Unknown option: {arg}");
                plugins ??= arg;
                break;
        }
    }

    plugins ??= Directory.GetCurrentDirectory();
    HarmonyMapReport report = null!;

    AnsiConsole.Status()
        .Spinner(Spinner.Known.Dots)
        .Start("Scanning Harmony patches...", _ =>
        {
            report = new HarmonyPatchScanner().Scan(new ScanOptions
            {
                PluginsPath = plugins,
                GameAssembliesPath = game,
                Recursive = recursive
            });
        });

    HtmlReportWriter.Write(report, html, title);
    if (!string.IsNullOrWhiteSpace(json))
        JsonReportWriter.Write(report, json);

    PrintSummary(report, html, json);
    return failOnConflict && report.Conflicts.Count > 0 ? 2 : 0;
}

static string ReadValue(string[] args, ref int index, string option)
{
    if (index + 1 >= args.Length)
        throw new ArgumentException($"Missing value for {option}");
    return args[++index];
}

static void PrintHelp()
{
    AnsiConsole.Write(new FigletText("HarmonyMap").Color(Color.DeepSkyBlue1));
    AnsiConsole.MarkupLine("[grey]Visual Harmony patch map and conflict detector for BepInEx / Unity modpacks.[/]");
    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine("[bold]Usage[/]");
    AnsiConsole.MarkupLine("  hmap scan --plugins <BepInEx/plugins> --game <Managed> --html report.html --json report.json");
    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine("[bold]Options[/]");
    AnsiConsole.MarkupLine("  [blue]-p, --plugins[/]          Folder with plugin DLLs. A positional path also works.");
    AnsiConsole.MarkupLine("  [blue]-g, --game[/]             Optional game Managed folder for assembly resolution.");
    AnsiConsole.MarkupLine("  [blue]-o, --html[/]             HTML report path. Default: harmony-map.html");
    AnsiConsole.MarkupLine("      [blue]--json[/]             Optional JSON report path.");
    AnsiConsole.MarkupLine("      [blue]--title[/]            Report title.");
    AnsiConsole.MarkupLine("      [blue]--fail-on-conflict[/] Exit with code 2 when conflicts are found.");
    AnsiConsole.MarkupLine("      [blue]--no-recursive[/]     Scan only the top-level plugin folder.");
    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine("[grey]HarmonyMap performs static analysis and does not execute scanned mod assemblies.[/]");
}

static void PrintSummary(HarmonyMapReport report, string html, string? json)
{
    var table = new Table().RoundedBorder().BorderColor(Color.Grey);
    table.AddColumn("Metric");
    table.AddColumn(new TableColumn("Value").RightAligned());
    table.AddRow("Assemblies scanned", report.Summary.AssembliesScanned.ToString());
    table.AddRow("Assemblies with patches", report.Summary.AssembliesWithPatches.ToString());
    table.AddRow("Patch classes", report.Summary.PatchClasses.ToString());
    table.AddRow("Patch methods", report.Summary.PatchMethods.ToString());
    table.AddRow("Targets", report.Summary.Targets.ToString());
    table.AddRow("Conflict groups", report.Summary.Conflicts.ToString());
    table.AddRow("Diagnostics", report.Summary.Diagnostics.ToString());
    AnsiConsole.Write(table);

    if (report.Conflicts.Count > 0)
    {
        var conflicts = new Table().RoundedBorder().BorderColor(Color.Yellow);
        conflicts.AddColumn("Severity");
        conflicts.AddColumn("Target");
        conflicts.AddColumn(new TableColumn("Patches").RightAligned());

        foreach (var conflict in report.Conflicts.Take(8))
        {
            var colour = conflict.Severity switch
            {
                "critical" => "red",
                "warning" => "yellow",
                _ => "blue"
            };
            conflicts.AddRow($"[{colour}]{Markup.Escape(conflict.Severity)}[/]", Markup.Escape(conflict.TargetKey), conflict.PatchCount.ToString());
        }
        AnsiConsole.Write(conflicts);
    }

    AnsiConsole.MarkupLine($"[green]HTML report:[/] {Markup.Escape(Path.GetFullPath(html))}");
    if (!string.IsNullOrWhiteSpace(json))
        AnsiConsole.MarkupLine($"[green]JSON report:[/] {Markup.Escape(Path.GetFullPath(json))}");
}
