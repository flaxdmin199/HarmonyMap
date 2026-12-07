using System.Net;
using System.Text;

namespace HarmonyMap.Core;

/// <summary>
/// Renders a standalone, dependency-free HTML report (inline CSS + JS, no external requests).
/// </summary>
public static class HtmlReportWriter
{
    public static void Write(HarmonyMapReport report, string path, string? title = null)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, Render(report, title), new UTF8Encoding(false));
    }

    public static string Render(HarmonyMapReport report, string? title = null)
    {
        title ??= "HarmonyMap report";
        var sb = new StringBuilder(64 * 1024);

        var critical = report.Conflicts.Count(c => c.Severity == "critical");
        var warnings = report.Conflicts.Count(c => c.Severity == "warning");
        var statusClass = critical > 0 ? "critical" : warnings > 0 ? "warning" : "ok";
        var statusText = critical > 0 ? "Critical conflicts" : warnings > 0 ? "Review needed" : "Clean map";

        sb.AppendLine("<!doctype html>");
        sb.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        sb.Append("<title>").Append(E(title)).AppendLine("</title>");
        sb.Append("<style>").Append(Css).AppendLine("</style></head><body>");
        sb.AppendLine("<div class=\"shell\">");

        // Hero
        sb.AppendLine("<header class=\"hero\">");
        sb.AppendLine("<div class=\"hero-text\"><p class=\"eyebrow\">HarmonyMap</p>");
        sb.Append("<h1>").Append(E(title)).AppendLine("</h1>");
        sb.Append("<p class=\"sub\">Scanned <code>").Append(E(report.RootPath)).Append("</code><br>")
          .Append(E(report.ScannedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm zzz")))
          .Append(" &middot; HarmonyMap ").Append(E(report.ToolVersion)).AppendLine("</p></div>");
        sb.Append("<div class=\"status-card status-").Append(statusClass).Append("\"><span class=\"pill ").Append(statusClass).Append("\">").Append(E(statusText)).Append("</span>")
          .Append("<strong>").Append(report.Summary.Conflicts).Append("</strong><span class=\"muted\">shared targets</span>")
          .Append("<small>").Append(critical).Append(" critical &middot; ").Append(warnings).Append(" warning</small></div>");
        sb.AppendLine("</header>");

        // Metrics
        sb.AppendLine("<section class=\"metrics\">");
        Metric(sb, "Assemblies", report.Summary.AssembliesScanned, $"{report.Summary.AssembliesWithPatches} with patches");
        Metric(sb, "Patch classes", report.Summary.PatchClasses, "Harmony containers");
        Metric(sb, "Patch methods", report.Summary.PatchMethods, "prefix / postfix / transpiler");
        Metric(sb, "Targets", report.Summary.Targets, "game methods touched");
        Metric(sb, "Diagnostics", report.Summary.Diagnostics, "notes and risks");
        sb.AppendLine("</section>");

        // Toolbar
        sb.AppendLine("<section class=\"toolbar\"><input id=\"q\" type=\"search\" placeholder=\"Filter by target, mod, assembly or patch kind\" oninput=\"filterRows()\">"
                      + "<button type=\"button\" onclick=\"expandAll()\">Expand all</button><button type=\"button\" onclick=\"collapseAll()\">Collapse all</button></section>");

        // Conflicts
        sb.AppendLine("<section class=\"panel\"><div class=\"panel-title\"><h2>Conflict hot spots</h2><span>sorted by severity</span></div>");
        if (report.Conflicts.Count == 0)
        {
            sb.AppendLine("<div class=\"empty\">No game method is patched by more than one patch. Nothing to untangle.</div>");
        }
        else
        {
            foreach (var conflict in report.Conflicts)
            {
                sb.Append("<details class=\"row\" open data-search=\"").Append(SearchText(conflict.TargetKey, string.Join(' ', conflict.Mods), conflict.Reason, conflict.Severity)).AppendLine("\">");
                sb.Append("<summary><span class=\"pill ").Append(E(conflict.Severity)).Append("\">").Append(E(conflict.Severity)).Append("</span>")
                  .Append("<strong>").Append(E(conflict.TargetKey)).Append("</strong>")
                  .Append("<em>").Append(conflict.PatchCount).Append(" patches &middot; ").Append(conflict.Mods.Count).AppendLine(" mods</em></summary>");
                sb.Append("<p class=\"reason\">").Append(E(conflict.Reason)).AppendLine("</p>");
                sb.Append("<p class=\"mods\">").Append(string.Join(" ", conflict.Mods.Select(m => "<span class=\"tag\">" + E(m) + "</span>"))).AppendLine("</p>");
                PatchTable(sb, conflict.Patches);
                sb.AppendLine("</details>");
            }
        }
        sb.AppendLine("</section>");

        // Target map
        sb.AppendLine("<section class=\"panel\"><div class=\"panel-title\"><h2>Target map</h2><span>every patched game method</span></div>");
        if (report.Targets.Count == 0)
            sb.AppendLine("<div class=\"empty\">No Harmony patches found.</div>");
        foreach (var target in report.Targets)
        {
            sb.Append("<details class=\"row\" data-search=\"").Append(SearchText(target.Key, string.Join(' ', target.Mods))).AppendLine("\">");
            sb.Append("<summary><strong>").Append(E(target.Key)).Append("</strong><em>").Append(target.PatchCount).Append(" patches &middot; ").Append(target.ModCount).AppendLine(" mods</em></summary>");
            PatchTable(sb, target.Patches);
            sb.AppendLine("</details>");
        }
        sb.AppendLine("</section>");

        // Assemblies + diagnostics
        sb.AppendLine("<section class=\"grid2\">");
        sb.AppendLine("<div class=\"panel\"><div class=\"panel-title\"><h2>Assemblies</h2><span>plugins found</span></div><div class=\"scroll\"><table><thead><tr><th>Assembly</th><th>Mod</th><th>Version</th><th class=\"num\">Patch classes</th></tr></thead><tbody>");
        foreach (var asm in report.Assemblies)
        {
            sb.Append("<tr class=\"row\" data-search=\"").Append(SearchText(asm.Name, asm.ModName ?? string.Empty, asm.ModId ?? string.Empty, asm.Path)).Append("\">")
              .Append("<td><code title=\"").Append(E(asm.Path)).Append("\">").Append(E(asm.Name)).Append("</code></td>")
              .Append("<td>").Append(E(asm.ModName ?? asm.ModId ?? "-")).Append("</td>")
              .Append("<td>").Append(E(asm.ModVersion ?? asm.Version ?? "-")).Append("</td>")
              .Append("<td class=\"num\">").Append(asm.PatchClassCount).AppendLine("</td></tr>");
        }
        sb.AppendLine("</tbody></table></div></div>");

        sb.AppendLine("<div class=\"panel\"><div class=\"panel-title\"><h2>Diagnostics</h2><span>scan notes</span></div>");
        if (report.Diagnostics.Count == 0)
        {
            sb.AppendLine("<div class=\"empty\">No diagnostics.</div>");
        }
        else
        {
            sb.AppendLine("<div class=\"scroll\"><table><thead><tr><th>Level</th><th>Code</th><th>Message</th></tr></thead><tbody>");
            foreach (var d in report.Diagnostics)
            {
                sb.Append("<tr class=\"row\" data-search=\"").Append(SearchText(d.Severity, d.Code, d.Message, d.Path ?? string.Empty)).Append("\">")
                  .Append("<td><span class=\"pill ").Append(E(d.Severity)).Append("\">").Append(E(d.Severity)).Append("</span></td>")
                  .Append("<td><code>").Append(E(d.Code)).Append("</code></td>")
                  .Append("<td>").Append(E(d.Message));
                if (d.Path is not null)
                    sb.Append("<br><small>").Append(E(d.Path)).Append("</small>");
                sb.AppendLine("</td></tr>");
            }
            sb.AppendLine("</tbody></table></div>");
        }
        sb.AppendLine("</div></section>");

        sb.AppendLine("<footer>Generated by <a href=\"https://github.com/flaxdmin199/HarmonyMap\">HarmonyMap</a>. Static analysis only: no mod code was executed.</footer>");
        sb.AppendLine("</div>");
        sb.Append("<script>").Append(Script).AppendLine("</script></body></html>");
        return sb.ToString();
    }

    private static void Metric(StringBuilder sb, string label, int value, string note)
        => sb.Append("<div class=\"metric\"><span>").Append(E(label)).Append("</span><strong>").Append(value).Append("</strong><em>").Append(E(note)).AppendLine("</em></div>");

    private static void PatchTable(StringBuilder sb, IReadOnlyList<PatchMethodReport> patches)
    {
        sb.AppendLine("<div class=\"scroll\"><table><thead><tr><th>Kind</th><th>Mod</th><th>Patch method</th><th class=\"num\">Priority</th><th>Before</th><th>After</th></tr></thead><tbody>");
        foreach (var p in patches)
        {
            sb.Append("<tr class=\"row\" data-search=\"").Append(SearchText(p.Kind, p.ModName, p.MethodName, p.DeclaringType, p.TargetKey)).Append("\">")
              .Append("<td><span class=\"kind kind-").Append(E(p.Kind.ToLowerInvariant())).Append("\">").Append(E(p.Kind)).Append("</span></td>")
              .Append("<td>").Append(E(p.ModName)).Append("</td>")
              .Append("<td><code>").Append(E(p.DeclaringType)).Append('.').Append(E(p.MethodName)).Append("</code>")
              .Append(p.UsesDynamicTarget ? " <small>(runtime target)</small>" : string.Empty).Append("</td>")
              .Append("<td class=\"num\">").Append(p.Priority?.ToString() ?? "-").Append("</td>")
              .Append("<td>").Append(E(p.Before.Count == 0 ? "-" : string.Join(", ", p.Before))).Append("</td>")
              .Append("<td>").Append(E(p.After.Count == 0 ? "-" : string.Join(", ", p.After))).AppendLine("</td></tr>");
        }
        sb.AppendLine("</tbody></table></div>");
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);

    private static string SearchText(params string[] values) => E(string.Join(' ', values).ToLowerInvariant());

    private const string Css = """
:root{color-scheme:dark;--bg:#07101d;--panel:rgba(16,27,45,.86);--text:#e9f1ff;--muted:#8fa3bf;--line:#243650;--blue:#5fb2ff;--green:#4fd58f;--yellow:#ffd166;--red:#ff6b7a;--violet:#a78bfa}
*{box-sizing:border-box}
body{margin:0;background:radial-gradient(1200px 600px at 10% -10%,#17365c 0,#07101d 55%,#04080f 100%);color:var(--text);font:14px/1.5 Inter,"Segoe UI",system-ui,sans-serif}
a{color:var(--blue)}
.shell{max-width:1180px;margin:auto;padding:32px 20px 56px}
.hero{display:flex;gap:24px;justify-content:space-between;align-items:stretch;padding:32px;border:1px solid var(--line);border-radius:28px;background:linear-gradient(135deg,rgba(95,178,255,.16),rgba(167,139,250,.08)),var(--panel);box-shadow:0 24px 80px rgba(0,0,0,.4)}
.eyebrow{margin:0 0 8px;color:var(--blue);text-transform:uppercase;letter-spacing:.18em;font-size:12px;font-weight:800}
h1{margin:0;font-size:44px;line-height:1.05;letter-spacing:-.03em}
.sub{max-width:760px;color:var(--muted);font-size:15px;margin:12px 0 0}
.status-card{min-width:220px;padding:22px;border:1px solid var(--line);border-radius:22px;background:rgba(7,16,29,.75);display:flex;flex-direction:column;justify-content:center;gap:6px}
.status-card strong{font-size:56px;line-height:1}
.status-card small,.muted{color:var(--muted)}
.status-critical{border-color:rgba(255,107,122,.5)}.status-warning{border-color:rgba(255,209,102,.5)}.status-ok{border-color:rgba(79,213,143,.5)}
.metrics{display:grid;grid-template-columns:repeat(5,1fr);gap:14px;margin:18px 0}
.metric{padding:18px;border:1px solid var(--line);border-radius:20px;background:var(--panel)}
.metric span,.metric em{display:block;color:var(--muted);font-style:normal;font-size:12px}
.metric span{text-transform:uppercase;letter-spacing:.1em;font-weight:700}
.metric strong{display:block;font-size:32px;margin:4px 0}
.toolbar{position:sticky;top:0;z-index:2;display:flex;gap:10px;margin:18px 0;padding:12px;border:1px solid var(--line);border-radius:18px;background:rgba(7,16,29,.9);backdrop-filter:blur(12px)}
input{flex:1;padding:12px 14px;border:1px solid var(--line);border-radius:12px;background:#060d19;color:var(--text);font:inherit}
button{border:1px solid var(--line);border-radius:12px;background:#132540;color:var(--text);padding:0 14px;cursor:pointer;font:inherit}
button:hover{background:#1a3254}
.panel{margin-top:18px;padding:20px;border:1px solid var(--line);border-radius:24px;background:var(--panel)}
.panel-title{display:flex;align-items:baseline;justify-content:space-between;margin-bottom:12px}
.panel-title h2{margin:0;font-size:21px}
.panel-title span,footer{color:var(--muted)}
.grid2{display:grid;grid-template-columns:1fr 1fr;gap:18px}
.pill{display:inline-flex;align-items:center;border-radius:999px;padding:3px 10px;font-size:11px;font-weight:800;text-transform:uppercase;letter-spacing:.06em}
.pill.ok{background:rgba(79,213,143,.15);color:var(--green)}
.pill.warning{background:rgba(255,209,102,.15);color:var(--yellow)}
.pill.critical,.pill.error{background:rgba(255,107,122,.15);color:var(--red)}
.pill.info{background:rgba(95,178,255,.15);color:var(--blue)}
.tag{display:inline-block;margin:0 6px 6px 0;padding:2px 10px;border-radius:999px;border:1px solid var(--line);color:var(--muted);font-size:12px}
details{border:1px solid var(--line);border-radius:16px;background:rgba(7,16,29,.5);margin:10px 0;overflow:hidden}
summary{list-style:none;cursor:pointer;padding:14px 16px;display:flex;gap:12px;align-items:center}
summary::-webkit-details-marker{display:none}
summary strong{flex:1;font-family:ui-monospace,Consolas,monospace;font-size:13px;word-break:break-all}
summary em{color:var(--muted);font-style:normal;white-space:nowrap}
.reason{margin:0 16px 10px;color:var(--muted)}
.mods{margin:0 16px 6px}
.scroll{overflow-x:auto}
table{width:100%;border-collapse:collapse}
th,td{text-align:left;padding:10px 12px;border-top:1px solid var(--line);vertical-align:top}
th{color:var(--muted);font-size:11px;text-transform:uppercase;letter-spacing:.08em}
.num{text-align:right}
code{color:#b7dcff;background:rgba(95,178,255,.08);border:1px solid rgba(95,178,255,.16);border-radius:6px;padding:1px 5px;font-size:12px}
.kind{font-weight:800}
.kind-prefix{color:var(--blue)}.kind-postfix{color:var(--green)}.kind-transpiler,.kind-ilmanipulator,.kind-reversepatch{color:var(--red)}.kind-finalizer{color:var(--violet)}
.empty{padding:24px;border:1px dashed var(--line);border-radius:16px;color:var(--muted);text-align:center}
.hidden{display:none!important}
small{color:var(--muted)}
footer{text-align:center;margin-top:26px;font-size:13px}
@media(max-width:900px){.hero,.grid2{display:block}.status-card{margin-top:18px}.metrics{grid-template-columns:repeat(2,1fr)}h1{font-size:32px}.toolbar{position:static;flex-wrap:wrap}.toolbar input{flex-basis:100%}}
""";

    private const string Script = """
function filterRows(){var q=document.getElementById('q').value.toLowerCase().trim();var rows=document.querySelectorAll('.row');rows.forEach(function(el){el.classList.toggle('hidden',!!q&&(el.getAttribute('data-search')||'').indexOf(q)<0);});if(!q)return;document.querySelectorAll('details.row').forEach(function(d){var self=(d.getAttribute('data-search')||'').indexOf(q)>=0;var child=d.querySelector('tr.row:not(.hidden)');if(self){d.querySelectorAll('tr.row').forEach(function(r){r.classList.remove('hidden');});}if(self||child){d.classList.remove('hidden');d.open=true;}});}
function expandAll(){document.querySelectorAll('details').forEach(function(d){d.open=true;});}
function collapseAll(){document.querySelectorAll('details').forEach(function(d){d.open=false;});}
""";
}
