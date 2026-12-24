using System.Net;
using System.Text;
using System.Text.Json;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Reports;

/// <summary>
/// Kablolama listesinden tek dosyalık, internetsiz çalışan HTML: pano teknisyeni telefonda açıp çektiği kabloyu işaretler.
/// İşaretler tarayıcının localStorage'ında proje kimliği + revizyonla saklanır (revizyon değişince temiz liste).
/// Beklenen sütunlar <see cref="Cabinet.WiringList.Table"/> sırasıyla: kablo no, nereden, nereye, kesit, renk, boy, yüksük, demet.
/// </summary>
public static class WiringChecklistHtml
{
    private const int ColNumber = 0, ColFrom = 1, ColTo = 2, ColSection = 3, ColColor = 4, ColLength = 5, ColFerrule = 6, ColBundle = 7;

    private static readonly Dictionary<string, string> Ui = new(StringComparer.Ordinal)
    {
        ["rev"] = "Rev.", ["cables"] = "kablo", ["search"] = "Ara: kablo no, cihaz, klemens…", ["remaining"] = "Yalnız kalanlar",
        ["group"] = "Cihaza göre grupla", ["copy"] = "Özeti kopyala", ["copied"] = "Özet kopyalandı.", ["copyFail"] = "Kopyalanamadı; metin aşağıda, elle kopyalayın.",
        ["issue"] = "Sorun var", ["note"] = "Kısa not", ["storageWarn"] = "Bu tarayıcıda işaretler saklanamıyor (özel gezinti ya da kapalı depolama). Sayfa çalışır ama kapatınca işaretler kaybolur.",
        ["empty"] = "Listede kablo yok.", ["summaryRemaining"] = "Kalan kablolar", ["summaryIssues"] = "Sorunlu kablolar", ["none"] = "yok",
        ["reset"] = "İşaretleri sıfırla", ["resetAsk"] = "Bütün işaretler silinsin mi?", ["done"] = "yapıldı",
    };

    private static readonly Dictionary<string, string> UiEn = new(StringComparer.Ordinal)
    {
        ["rev"] = "Rev.", ["cables"] = "wires", ["search"] = "Search: wire no., device, terminal…", ["remaining"] = "Remaining only",
        ["group"] = "Group by device", ["copy"] = "Copy summary", ["copied"] = "Summary copied.", ["copyFail"] = "Copy failed; the text is shown below, copy it manually.",
        ["issue"] = "Problem", ["note"] = "Short note", ["storageWarn"] = "Marks cannot be stored in this browser (private mode or storage disabled). The page works, but marks are lost when it is closed.",
        ["empty"] = "No wires in the list.", ["summaryRemaining"] = "Remaining wires", ["summaryIssues"] = "Wires with problems", ["none"] = "none",
        ["reset"] = "Reset marks", ["resetAsk"] = "Clear all marks?", ["done"] = "done",
    };

    /// <summary>HTML için kaçırma (&amp; &lt; &gt; " ').</summary>
    public static string Esc(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

    /// <param name="table">Kablolama listesi tablosu (çıktı diline çevrilmiş olabilir).</param>
    /// <param name="projectId">Saklama anahtarı için proje kimliği (proje no, yoksa ad).</param>
    public static string Build(ReportTable table, string projectName, string revision, string projectId, OutputLanguage lang = OutputLanguage.Turkish)
    {
        var ui = lang == OutputLanguage.English ? UiEn : Ui;
        var rows = table.Rows.Where(r => r.Count >= 8).ToList();
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html>\n<html lang=\"").Append(lang == OutputLanguage.English ? "en" : "tr").Append("\">\n<head>\n<meta charset=\"utf-8\">\n");
        sb.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n<meta name=\"color-scheme\" content=\"dark light\">\n");
        sb.Append("<title>").Append(Esc(table.Title)).Append(" — ").Append(Esc(projectName)).Append("</title>\n<style>\n").Append(Css).Append("</style>\n</head>\n<body>\n");
        sb.Append("<header>\n<div class=\"top\"><h1>").Append(Esc(projectName)).Append("</h1><span class=\"rev\">")
            .Append(Esc(ui["rev"])).Append(' ').Append(Esc(revision)).Append("</span></div>\n");
        sb.Append("<div class=\"sub\">").Append(Esc(table.Title)).Append("</div>\n");
        sb.Append("<div class=\"bar\"><div id=\"fill\"></div></div><div id=\"progress\" class=\"progress\"></div>\n");
        sb.Append("<div id=\"warn\" class=\"warn\" hidden>").Append(Esc(ui["storageWarn"])).Append("</div>\n");
        sb.Append("<input id=\"q\" type=\"search\" placeholder=\"").Append(Esc(ui["search"])).Append("\" autocomplete=\"off\">\n");
        sb.Append("<div class=\"tools\"><label><input id=\"onlyLeft\" type=\"checkbox\"> ").Append(Esc(ui["remaining"])).Append("</label>");
        sb.Append("<label><input id=\"byDevice\" type=\"checkbox\"> ").Append(Esc(ui["group"])).Append("</label>");
        sb.Append("<button id=\"copy\" type=\"button\">").Append(Esc(ui["copy"])).Append("</button>");
        sb.Append("<button id=\"reset\" type=\"button\" class=\"quiet\">").Append(Esc(ui["reset"])).Append("</button></div>\n");
        sb.Append("<textarea id=\"out\" readonly hidden></textarea>\n</header>\n<main id=\"list\">\n");
        if (rows.Count == 0)
        {
            sb.Append("<p class=\"empty\">").Append(Esc(ui["empty"])).Append("</p>\n");
        }
        for (var i = 0; i < rows.Count; i++)
        {
            AppendRow(sb, rows[i], i, ui);
        }
        sb.Append("</main>\n<script>\n");
        var config = new Dictionary<string, object>
        {
            ["storageKey"] = "myg-wiring:" + projectId + ":" + revision,
            ["total"] = rows.Count,
            ["ui"] = ui,
        };
        // Varsayılan JavaScriptEncoder < > & ' karakterlerini \uXXXX yapar: "</script>" metinden kaçamaz
        sb.Append("const CFG = ").Append(JsonSerializer.Serialize(config)).Append(";\n").Append(Script).Append("</script>\n</body>\n</html>\n");
        return sb.ToString();
    }

    private static void AppendRow(StringBuilder sb, IReadOnlyList<string> r, int index, Dictionary<string, string> ui)
    {
        var key = r[ColNumber] + "|" + r[ColFrom] + "|" + r[ColTo] + "|" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var device = DeviceOf(r[ColFrom]);
        var label = r[ColNumber].Length > 0 ? r[ColNumber] : "#" + (index + 1);
        var search = string.Join(' ', r).ToLowerInvariant();
        sb.Append("<div class=\"row\" data-key=\"").Append(Esc(key)).Append("\" data-dev=\"").Append(Esc(device))
            .Append("\" data-label=\"").Append(Esc(label)).Append("\" data-text=\"").Append(Esc(search)).Append("\">\n");
        sb.Append("<button type=\"button\" class=\"tap\" aria-pressed=\"false\">\n");
        sb.Append("<span class=\"no\">").Append(Esc(label)).Append("</span>\n");
        sb.Append("<span class=\"route\">").Append(Esc(r[ColFrom])).Append(" <b>→</b> ").Append(Esc(r[ColTo])).Append("</span>\n");
        sb.Append("<span class=\"meta\">");
        AppendChip(sb, r[ColSection], "mm²");
        AppendChip(sb, r[ColColor], string.Empty);
        AppendChip(sb, r[ColLength], "mm");
        AppendChip(sb, r[ColFerrule], string.Empty);
        AppendChip(sb, r[ColBundle], string.Empty);
        sb.Append("</span>\n</button>\n");
        sb.Append("<button type=\"button\" class=\"flag\" aria-pressed=\"false\" title=\"").Append(Esc(ui["issue"])).Append("\">⚠ ").Append(Esc(ui["issue"])).Append("</button>\n");
        sb.Append("<input type=\"text\" class=\"note\" maxlength=\"120\" placeholder=\"").Append(Esc(ui["note"])).Append("\" hidden>\n</div>\n");
    }

    private static void AppendChip(StringBuilder sb, string value, string unit)
    {
        if (value.Length > 0)
        {
            sb.Append("<i>").Append(Esc(value)).Append(unit.Length > 0 && !value.Contains(unit, StringComparison.Ordinal) ? " " + Esc(unit) : string.Empty).Append("</i>");
        }
    }

    /// <summary>"-Q1:2 (2×)" → "-Q1".</summary>
    private static string DeviceOf(string end)
    {
        var colon = end.IndexOf(':');
        return (colon > 0 ? end[..colon] : end).Trim();
    }

    private const string Css = """
:root{color-scheme:dark light;--bg:#14171c;--fg:#e8ecf1;--mut:#9aa4b2;--card:#1e232b;--line:#2f3743;--ok:#2e9e5b;--okbg:#17321f;--bad:#e5484d;--badbg:#3a1c1e;--acc:#3b82f6}
@media (prefers-color-scheme:light){:root{--bg:#f4f6f9;--fg:#13171d;--mut:#5b6573;--card:#fff;--line:#d5dbe3;--ok:#1e8a4c;--okbg:#e2f4e8;--bad:#c62a2f;--badbg:#fde8e8;--acc:#1d62d6}}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--fg);font:16px/1.35 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif}
header{position:sticky;top:0;z-index:2;background:var(--bg);padding:10px 12px 8px;border-bottom:1px solid var(--line)}
.top{display:flex;justify-content:space-between;align-items:baseline;gap:8px}h1{font-size:18px;margin:0}.rev{color:var(--mut);white-space:nowrap}.sub{color:var(--mut);font-size:13px}
.bar{height:10px;background:var(--line);border-radius:5px;margin-top:8px;overflow:hidden}#fill{height:100%;width:0;background:var(--ok);transition:width .2s}
.progress{font-weight:600;margin:4px 0 8px}.warn{background:var(--badbg);color:var(--bad);border:1px solid var(--bad);padding:8px;border-radius:8px;margin-bottom:8px;font-size:14px}
#q{width:100%;font-size:16px;padding:12px;border-radius:10px;border:1px solid var(--line);background:var(--card);color:var(--fg)}
.tools{display:flex;flex-wrap:wrap;gap:8px 14px;align-items:center;margin-top:8px;font-size:14px}.tools label{display:flex;align-items:center;gap:6px;min-height:36px}
.tools input[type=checkbox]{width:20px;height:20px}button{font:inherit;color:var(--fg)}
#copy,#reset{min-height:40px;padding:0 14px;border-radius:10px;border:1px solid var(--line);background:var(--card)}#copy{border-color:var(--acc)}.quiet{color:var(--mut)}
#out{width:100%;height:120px;margin-top:8px;background:var(--card);color:var(--fg);border:1px solid var(--line);border-radius:8px}
main{padding:8px 12px 40px}.empty{color:var(--mut);text-align:center;margin-top:40px}
.group{margin:16px 0 6px;font-weight:700;color:var(--acc);font-size:15px}
.row{background:var(--card);border:1px solid var(--line);border-radius:12px;margin-bottom:8px;overflow:hidden}
.row.done{background:var(--okbg);border-color:var(--ok)}.row.bad{background:var(--badbg);border-color:var(--bad)}
.tap{display:block;width:100%;text-align:left;background:none;border:0;padding:12px;min-height:64px;cursor:pointer}
.no{display:block;font-weight:700;font-size:17px}.route{display:block;font-size:17px;margin:2px 0;word-break:break-word}.route b{color:var(--acc)}
.row.done .no::before{content:"✓ ";color:var(--ok)}.row.done .route{opacity:.75}
.meta{display:flex;flex-wrap:wrap;gap:6px;margin-top:4px}.meta i{font-style:normal;font-size:13px;color:var(--mut);border:1px solid var(--line);border-radius:6px;padding:2px 7px}
.flag{display:block;width:100%;min-height:44px;background:none;border:0;border-top:1px solid var(--line);color:var(--mut);text-align:left;padding:0 12px;cursor:pointer}
.row.bad .flag{color:var(--bad);font-weight:700}.note{display:block;width:100%;font-size:16px;padding:10px 12px;border:0;border-top:1px solid var(--line);background:transparent;color:var(--fg)}
""";

    private const string Script = """
const U = CFG.ui, $ = s => document.querySelector(s), rows = [...document.querySelectorAll('.row')];
let state = {done: {}, bad: {}}, canStore = true;
try { const raw = localStorage.getItem(CFG.storageKey); if (raw) { const p = JSON.parse(raw); state = {done: p.done || {}, bad: p.bad || {}}; } }
catch (e) { canStore = false; }
function save() { if (!canStore) return; try { localStorage.setItem(CFG.storageKey, JSON.stringify(state)); } catch (e) { canStore = false; $('#warn').hidden = false; } }
if (!canStore) $('#warn').hidden = false;
function paint(row) {
  const k = row.dataset.key, d = !!state.done[k], b = k in state.bad;
  row.classList.toggle('done', d); row.classList.toggle('bad', b);
  row.querySelector('.tap').setAttribute('aria-pressed', d); row.querySelector('.flag').setAttribute('aria-pressed', b);
  const n = row.querySelector('.note'); n.hidden = !b; if (b) n.value = state.bad[k] || '';
}
function progress() {
  const n = rows.filter(r => state.done[r.dataset.key]).length;
  $('#progress').textContent = n + ' / ' + CFG.total + ' ' + U.cables;
  $('#fill').style.width = (CFG.total ? 100 * n / CFG.total : 0) + '%';
}
function apply() {
  const q = $('#q').value.trim().toLowerCase(), left = $('#onlyLeft').checked;
  rows.forEach(r => { r.hidden = (q && !r.dataset.text.includes(q)) || (left && state.done[r.dataset.key]); });
  document.querySelectorAll('.group').forEach(g => g.remove());
  const main = $('#list');
  if ($('#byDevice').checked) {
    const sorted = [...rows].sort((a, b) => a.dataset.dev.localeCompare(b.dataset.dev, undefined, {numeric: true}));
    let last = null; sorted.forEach(r => { main.appendChild(r); if (r.hidden) return;
      if (r.dataset.dev !== last) { last = r.dataset.dev; const h = document.createElement('div'); h.className = 'group'; h.textContent = last; main.insertBefore(h, r); } });
  } else rows.forEach(r => main.appendChild(r));
}
rows.forEach(r => {
  const k = r.dataset.key;
  r.querySelector('.tap').addEventListener('click', () => { if (state.done[k]) delete state.done[k]; else state.done[k] = 1; save(); paint(r); progress(); if ($('#onlyLeft').checked) apply(); });
  r.querySelector('.flag').addEventListener('click', () => { if (k in state.bad) delete state.bad[k]; else state.bad[k] = ''; save(); paint(r); });
  r.querySelector('.note').addEventListener('input', e => { state.bad[k] = e.target.value; save(); });
  paint(r);
});
['q', 'onlyLeft', 'byDevice'].forEach(id => $('#' + id).addEventListener('input', apply));
$('#reset').addEventListener('click', () => { if (!confirm(U.resetAsk)) return; state = {done: {}, bad: {}}; save(); rows.forEach(paint); progress(); apply(); });
$('#copy').addEventListener('click', async () => {
  const line = r => r.dataset.label + '  ' + r.querySelector('.route').textContent.replace(/\s+/g, ' ').trim();
  const left = rows.filter(r => !state.done[r.dataset.key]).map(line);
  const bad = rows.filter(r => r.dataset.key in state.bad).map(r => line(r) + (state.bad[r.dataset.key] ? ' — ' + state.bad[r.dataset.key] : ''));
  const text = $('title').textContent + '\n' + $('#progress').textContent + '\n\n' + U.summaryRemaining + ' (' + left.length + '):\n' + (left.join('\n') || U.none)
    + '\n\n' + U.summaryIssues + ' (' + bad.length + '):\n' + (bad.join('\n') || U.none) + '\n';
  const out = $('#out'); out.value = text;
  try { await navigator.clipboard.writeText(text); out.hidden = true; alert(U.copied); }
  catch (e) { out.hidden = false; out.focus(); out.select(); }
});
progress(); apply();
""";
}
