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
        sb.AppendLine("<div class=\"hero-text\"><div class=\"brand-lockup\"><span class=\"brand-mark\" aria-hidden=\"true\"><i></i><b></b><em></em></span><p class=\"eyebrow\">HarmonyMap <small>static report</small></p></div>");
        sb.Append("<h1>").Append(E(title)).AppendLine("</h1>");
        sb.Append("<p class=\"sub\">Scanned <code>").Append(E(report.RootPath)).Append("</code><br>")
          .Append(E(report.ScannedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm zzz")))
          .Append(" &middot; HarmonyMap ").Append(E(report.ToolVersion)).AppendLine("</p></div>");
        sb.Append("<div class=\"status-card status-").Append(statusClass).Append("\"><div class=\"status-top\"><span class=\"pill ").Append(statusClass).Append("\">").Append(E(statusText)).Append("</span><span class=\"pulse\" aria-hidden=\"true\"></span></div>")
          .Append("<strong>").Append(report.Summary.Conflicts).Append("</strong><span class=\"muted\">shared targets</span>")
          .Append("<div class=\"status-breakdown\"><span><i class=\"dot critical\"></i>").Append(critical).Append(" critical</span><span><i class=\"dot warning\"></i>").Append(warnings).Append(" warning</span></div></div>");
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
        sb.AppendLine("<section class=\"toolbar\"><label class=\"search\"><span aria-hidden=\"true\">⌕</span><input id=\"q\" type=\"search\" placeholder=\"Filter targets, mods, assemblies or patch kinds\" oninput=\"filterRows()\"><kbd>/</kbd></label>"
                      + "<span id=\"match-count\" class=\"match-count\">All rows</span><button type=\"button\" onclick=\"expandAll()\">Expand all</button><button type=\"button\" onclick=\"collapseAll()\">Collapse all</button></section>");

        // Conflicts
        sb.Append("<section class=\"panel accent-panel\"><div class=\"panel-title\"><div><p class=\"section-kicker\">Investigation queue</p><h2>Conflict hot spots</h2></div><span>").Append(report.Conflicts.Count).AppendLine(" shared targets · sorted by severity</span></div>");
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
        sb.Append("<section class=\"panel\"><div class=\"panel-title\"><div><p class=\"section-kicker\">Complete topology</p><h2>Target map</h2></div><span>").Append(report.Targets.Count).AppendLine(" patched game methods</span></div>");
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

        sb.AppendLine("<footer><span class=\"footer-mark\" aria-hidden=\"true\">H</span><span>Generated by <a href=\"https://github.com/flaxdmin199/HarmonyMap\">HarmonyMap</a><br><small>Static metadata analysis. No mod code was executed.</small></span></footer>");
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
:root{color-scheme:dark;--bg:#050a13;--panel:rgba(13,25,44,.78);--text:#edf5ff;--muted:#8ba0ba;--line:#243a57;--ls:#315071;--blue:#62c3ff;--green:#4fd58f;--yellow:#ffd166;--red:#ff738e;--violet:#b184ff;--mono:"Cascadia Code",ui-monospace,SFMono-Regular,Consolas,monospace}
*{box-sizing:border-box}html{scroll-behavior:smooth}
body{margin:0;background:radial-gradient(900px 600px at 8% -10%,rgba(55,123,190,.24),transparent 62%),radial-gradient(760px 520px at 96% 6%,rgba(133,88,210,.18),transparent 60%),var(--bg);color:var(--text);font:14px/1.55 Inter,"Segoe UI",system-ui,sans-serif}
body::before{content:"";position:fixed;inset:0;pointer-events:none;opacity:.16;background-image:linear-gradient(rgba(120,175,230,.05) 1px,transparent 1px),linear-gradient(90deg,rgba(120,175,230,.05) 1px,transparent 1px);background-size:44px 44px}
a{color:var(--blue)}
.shell{max-width:1200px;margin:auto;padding:30px 20px 60px}
.hero{display:flex;gap:28px;justify-content:space-between;align-items:stretch;padding:34px;border:1px solid var(--ls);border-radius:28px;background:linear-gradient(135deg,rgba(98,195,255,.13),rgba(177,132,255,.07) 60%,transparent),rgba(13,25,44,.78);box-shadow:0 28px 90px rgba(0,0,0,.42)}
.brand-lockup{display:flex;align-items:center;gap:11px;margin-bottom:16px}
.brand-mark{position:relative;width:36px;height:36px;border-radius:10px;background:linear-gradient(145deg,#14294a,#070f1e);border:1px solid var(--ls);flex:none}
.brand-mark i,.brand-mark b{position:absolute;top:8px;width:4px;height:19px;border-radius:2px;background:linear-gradient(180deg,var(--blue),var(--violet))}
.brand-mark i{left:9px}.brand-mark b{right:9px}
.brand-mark em{position:absolute;left:50%;top:50%;width:8px;height:8px;margin:-4px 0 0 -4px;border-radius:50%;background:var(--red);box-shadow:0 0 0 3px rgba(255,115,142,.2)}
.eyebrow{margin:0;color:var(--blue);text-transform:uppercase;letter-spacing:.18em;font-size:12px;font-weight:800}
.eyebrow small{margin-left:8px;color:var(--muted);letter-spacing:.06em;font-weight:600;text-transform:none}
h1{margin:0;font-size:44px;line-height:1.04;letter-spacing:-.035em}
.sub{max-width:760px;color:var(--muted);font-size:14px;margin:14px 0 0;line-height:1.65}
.status-card{min-width:240px;padding:24px;border:1px solid var(--line,var(--ls));border-radius:22px;background:rgba(5,10,19,.75);display:flex;flex-direction:column;justify-content:center;gap:8px}
.status-critical{border-color:rgba(255,115,142,.52);background:rgba(255,115,142,.03)}.status-warning{border-color:rgba(255,209,102,.52);background:rgba(255,209,102,.03)}.status-ok{border-color:rgba(79,213,143,.52);background:rgba(79,213,143,.03)}
.status-top{display:flex;align-items:center;justify-content:space-between}
.pulse{width:9px;height:9px;border-radius:50%;background:var(--pc,#4fd58f);animation:pls 2.4s infinite}
.status-critical .pulse{--pc:var(--red)}.status-warning .pulse{--pc:var(--yellow)}
@keyframes pls{0%,100%{box-shadow:0 0 0 0 transparent}50%{box-shadow:0 0 0 7px transparent}}
.status-card strong{font-size:58px;line-height:1;letter-spacing:-.04em}
.muted{color:var(--muted)}
.status-breakdown{display:flex;gap:16px;font-size:12px;color:var(--muted)}
.status-breakdown span{display:inline-flex;align-items:center;gap:5px}
.dot{width:7px;height:7px;border-radius:50%;display:inline-block}
.dot.critical{background:var(--red)}.dot.warning{background:var(--yellow)}
.metrics{display:grid;grid-template-columns:repeat(5,1fr);gap:14px;margin:18px 0}
.metric{padding:18px 20px;border:1px solid var(--ls);border-radius:20px;background:rgba(13,25,44,.78);transition:.2s transform,.2s border-color}
.metric:hover{border-color:var(--blue);transform:translateY(-2px)}
.metric span,.metric em{display:block;color:var(--muted);font-style:normal;font-size:11px}
.metric span{text-transform:uppercase;letter-spacing:.1em;font-weight:700}
.metric strong{display:block;font-size:34px;margin:5px 0 3px;letter-spacing:-.03em;background:linear-gradient(110deg,#f4f9ff,#9ad4ff);-webkit-background-clip:text;background-clip:text;color:transparent}
.toolbar{position:sticky;top:12px;z-index:5;display:flex;align-items:center;gap:10px;margin:18px 0;padding:10px;border:1px solid var(--ls);border-radius:18px;background:rgba(5,10,19,.88);backdrop-filter:blur(16px);box-shadow:0 14px 40px rgba(0,0,0,.3)}
.search{flex:1;display:flex;align-items:center;gap:8px;padding:0 12px;border:1px solid var(--ls);border-radius:12px;background:#050b15;transition:border-color .2s}
.search:focus-within{border-color:var(--blue);box-shadow:0 0 0 3px rgba(98,195,255,.13)}
.search span{color:var(--muted);font-size:15px}
.search input{flex:1;padding:12px 4px;border:0;background:transparent;color:var(--text);font:inherit;outline:none;min-width:0}
.search kbd{color:var(--muted);border:1px solid var(--ls);border-radius:6px;padding:1px 7px;font:600 11px var(--mono)}
.match-count{color:var(--muted);font-size:12px;white-space:nowrap;padding:0 4px}
.match-count.empty-match{color:var(--red)}
button{border:1px solid var(--ls);border-radius:12px;background:#0f2240;color:var(--text);padding:11px 14px;cursor:pointer;font:600 13px inherit;transition:.2s background,.2s border-color}
button:hover{background:#172e51;border-color:var(--blue)}
.panel{margin-top:18px;padding:22px;border:1px solid var(--ls);border-radius:24px;background:rgba(13,25,44,.78);box-shadow:0 14px 48px rgba(0,0,0,.22)}
.accent-panel{border-color:var(--ls);background:linear-gradient(160deg,rgba(255,115,142,.045),transparent 38%),rgba(13,25,44,.78)}
.panel-title{display:flex;align-items:end;justify-content:space-between;gap:16px;margin-bottom:14px}
.section-kicker{margin:0 0 4px;color:var(--blue);text-transform:uppercase;letter-spacing:.14em;font-size:11px;font-weight:800}
.panel-title h2{margin:0;font-size:22px;letter-spacing:-.02em}
.panel-title span{color:var(--muted);font-size:13px}
.grid2{display:grid;grid-template-columns:1fr 1fr;gap:18px}
.pill{display:inline-flex;align-items:center;border-radius:999px;padding:4px 11px;font-size:11px;font-weight:800;text-transform:uppercase;letter-spacing:.06em;border:1px solid transparent}
.pill.ok{background:rgba(79,213,143,.13);color:var(--green);border-color:rgba(79,213,143,.3)}
.pill.warning{background:rgba(255,209,102,.13);color:var(--yellow);border-color:rgba(255,209,102,.3)}
.pill.critical,.pill.error{background:rgba(255,115,142,.13);color:var(--red);border-color:rgba(255,115,142,.3)}
.pill.info{background:rgba(98,195,255,.13);color:var(--blue);border-color:rgba(98,195,255,.3)}
.tag{display:inline-block;margin:0 6px 6px 0;padding:3px 11px;border-radius:999px;border:1px solid var(--ls);background:rgba(98,195,255,.05);color:#b6c6d9;font-size:12px}
details{border:1px solid var(--ls);border-radius:16px;background:rgba(5,10,19,.52);margin:10px 0;overflow:hidden;transition:.2s border-color}
details:hover{border-color:var(--blue)}
details[open]>summary{border-bottom:1px solid var(--ls);background:rgba(98,195,255,.03)}
summary{list-style:none;cursor:pointer;padding:14px 16px;display:flex;gap:12px;align-items:center}
summary::-webkit-details-marker{display:none}
summary::before{content:"";width:7px;height:7px;border-right:2px solid var(--muted);border-bottom:2px solid var(--muted);transform:rotate(-45deg);transition:transform .2s;flex:none}
details[open]>summary::before{transform:rotate(45deg)}
summary strong{flex:1;font-family:var(--mono);font-size:13px;word-break:break-all;font-weight:600}
summary em{color:var(--muted);font-style:normal;white-space:nowrap;font-size:12px}
.reason{margin:12px 16px 10px;padding:10px 14px;border-left:2px solid var(--ls);color:#b6c6d9;background:rgba(98,195,255,.04);border-radius:0 10px 10px 0}
.mods{margin:0 16px 10px}
.scroll{overflow-x:auto}
table{width:100%;border-collapse:collapse}
th,td{text-align:left;padding:10px 14px;border-top:1px solid var(--ls);vertical-align:top}
tbody tr:hover td{background:rgba(98,195,255,.03)}
th{color:var(--muted);font-size:11px;text-transform:uppercase;letter-spacing:.08em;font-weight:700}
.num{text-align:right;font-variant-numeric:tabular-nums}
code{color:#b7dcff;background:rgba(98,195,255,.08);border:1px solid rgba(98,195,255,.16);border-radius:6px;padding:1px 6px;font-size:12px;font-family:var(--mono)}
.kind{font-weight:800;font-size:12px}
.kind-prefix{color:var(--blue)}.kind-postfix{color:var(--green)}.kind-transpiler,.kind-ilmanipulator,.kind-reversepatch{color:var(--red)}.kind-finalizer{color:var(--violet)}
.empty{padding:28px;border:1px dashed var(--ls);border-radius:16px;color:var(--muted);text-align:center}
.hidden{display:none!important}
small{color:var(--muted)}
footer{display:flex;align-items:center;justify-content:center;gap:12px;margin-top:30px;font-size:13px;color:var(--muted)}
.footer-mark{width:30px;height:30px;display:grid;place-items:center;border-radius:9px;border:1px solid var(--ls);background:linear-gradient(145deg,#14294a,#070f1e);color:var(--blue);font-weight:900;font-family:var(--mono)}
@media(max-width:900px){.hero,.grid2{display:block}.status-card{margin-top:18px}.metrics{grid-template-columns:repeat(2,1fr)}h1{font-size:32px}.toolbar{position:static;flex-wrap:wrap}.search{flex-basis:100%}.panel-title{display:block}.panel-title span{margin-top:4px}}
""";

    private const string Script = """
function filterRows(){var box=document.getElementById('q');var q=box.value.toLowerCase().trim();var rows=document.querySelectorAll('.row');rows.forEach(function(el){el.classList.toggle('hidden',!!q&&(el.getAttribute('data-search')||'').indexOf(q)<0);});if(q){document.querySelectorAll('details.row').forEach(function(d){var self=(d.getAttribute('data-search')||'').indexOf(q)>=0;var child=d.querySelector('tr.row:not(.hidden)');if(self){d.querySelectorAll('tr.row').forEach(function(r){r.classList.remove('hidden');});}if(self||child){d.classList.remove('hidden');d.open=true;}});}updateCount(q);}
function updateCount(q){var el=document.getElementById('match-count');if(!el)return;if(!q){el.textContent='All rows';el.classList.remove('empty-match');return;}var shown=document.querySelectorAll('.row:not(.hidden)').length;el.textContent=shown+' match'+(shown===1?'':'es');el.classList.toggle('empty-match',shown===0);}
function expandAll(){document.querySelectorAll('details').forEach(function(d){d.open=true;});}
function collapseAll(){document.querySelectorAll('details').forEach(function(d){d.open=false;});}
document.addEventListener('keydown',function(e){var box=document.getElementById('q');if(!box)return;if(e.key==='/'&&document.activeElement!==box){e.preventDefault();box.focus();box.select();}if(e.key==='Escape'&&document.activeElement===box){box.value='';filterRows();box.blur();}});
""";
}
