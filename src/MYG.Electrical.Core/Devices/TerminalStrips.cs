using System.Globalization;
using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Devices;

/// <summary>İki klemens arasındaki köprü. Klemens kimliklerine bağlıdır: klemensler ayrılsa da köprü kalır.</summary>
public sealed class TerminalBridge
{
    public Guid A { get; set; }
    public Guid B { get; set; }

    public bool Connects(Guid x, Guid y) => (A == x && B == y) || (A == y && B == x);

    public bool Involves(Guid id) => A == id || B == id;

    public TerminalBridge Clone() => new() { A = A, B = B };
}

/// <summary>
/// Klemens blokları (EPLAN tarzı): aynı etiketli klemensler bir blok (-X1), her klemensin blok içinde numarası
/// vardır (1, 2, 3...). Bir sıraya (aynı hiza, aynı yön) eklenen klemens o sıranın bloğuna katılır ve sıradaki
/// numarayı alır; blok adı sırada yalnızca ilk klemensin yanında yazılır.
/// </summary>
public static class TerminalStrips
{
    /// <summary>Aynı sıra sayılması için hiza toleransı (mm).</summary>
    public const double RowTolerance = 0.5;

    /// <summary>Tek klemens sembolleri (klemens, PE, sigortalı, ayırmalı).</summary>
    public static bool IsTerminal(SymbolObject s) => s.SymbolId.StartsWith("iec.terminal", StringComparison.Ordinal);

    public static bool IsTerminal(DrawingObject o) => o is DeviceObject d && IsTerminal(d);

    /// <summary>Sıranın yönü: 0/180° klemens yatay sırada (X boyunca), 90/270° dikey sırada dizilir.</summary>
    private static bool HorizontalRow(DeviceObject d) => Math.Abs(Math.Round(d.Rotation / 90.0)) % 2 == 0;

    /// <summary>Sıra boyunca konum ve sıranın hizası.</summary>
    private static (double Along, double Across) Axis(DeviceObject d) => HorizontalRow(d) ? (d.X, d.Y) : (d.Y, d.X);

    /// <summary>İki klemens aynı sırada mı (aynı yön, aynı hiza).</summary>
    public static bool SameRow(DeviceObject a, DeviceObject b) =>
        HorizontalRow(a) == HorizontalRow(b) && Math.Abs(Axis(a).Across - Axis(b).Across) <= RowTolerance;

    /// <summary>Sayfada klemensin sırasındaki klemensler (kendisi dahil), sıra boyunca sıralı.</summary>
    public static List<DeviceObject> Row(Page page, DeviceObject d) =>
        page.Objects.OfType<DeviceObject>().Where(o => IsTerminal(o) && SameRow(o, d))
            .OrderBy(o => Axis(o).Along).ToList();

    /// <summary>Sıradaki komşular (önceki ve sonraki klemens); yoksa null.</summary>
    public static (DeviceObject? Previous, DeviceObject? Next) Neighbours(Page page, DeviceObject d)
    {
        var row = Row(page, d);
        var i = row.IndexOf(d);
        return (i > 0 ? row[i - 1] : null, i >= 0 && i < row.Count - 1 ? row[i + 1] : null);
    }

    /// <summary>
    /// Blok adı bu klemensin yanında yazılır mı: sırada aynı bloktan kendisinden önce klemens yoksa evet.
    /// </summary>
    public static bool IsRowStart(Page? page, DeviceObject d)
    {
        if (page is null || !IsTerminal(d))
        {
            return true;
        }
        var along = Axis(d).Along;
        return !page.Objects.OfType<DeviceObject>().Any(o => !ReferenceEquals(o, d) && IsTerminal(o)
            && ReferenceComparer.Equals(o.Reference, d.Reference) && SameRow(o, d)
            && (Axis(o).Along < along - 1e-6 || (Math.Abs(Axis(o).Along - along) <= 1e-6 && page.Objects.IndexOf(o) < page.Objects.IndexOf(d))));
    }

    private static StringComparer ReferenceComparer => DeviceRegistry.ReferenceComparer;

    /// <summary>Bloğun projedeki klemensleri.</summary>
    public static IEnumerable<(Page Page, DeviceObject Terminal)> Terminals(ProjectDocument doc, string strip) =>
        doc.Pages.SelectMany(p => p.Objects.OfType<DeviceObject>()
            .Where(d => IsTerminal(d) && ReferenceComparer.Equals(d.Reference, strip))
            .Select(d => (p, d)));

    /// <summary>Bloktaki en büyük sayısal numaranın bir fazlası (sayısal olmayan numaralar atlanır).</summary>
    public static string NextNumber(ProjectDocument doc, string strip, IEnumerable<DeviceObject>? pending = null)
    {
        var numbers = Terminals(doc, strip).Select(x => x.Terminal)
            .Concat(pending?.Where(d => ReferenceComparer.Equals(d.Reference, strip)) ?? [])
            .Select(d => int.TryParse(d.TerminalNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0);
        return (numbers.DefaultIfEmpty(0).Max() + 1).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Yeni klemens: sırasında başka klemens varsa (en yakını) onun bloğuna katılır, yoksa <paramref name="newStrip"/>
    /// bloğunu başlatır. Numara bloğun sıradaki numarasıdır. Henüz sayfaya eklenmemiş klemensler
    /// <paramref name="pending"/> ile verilir (çoklu yapıştırma).
    /// </summary>
    public static void Assign(ProjectDocument doc, Page page, DeviceObject terminal, Func<string> newStrip, IReadOnlyList<DeviceObject>? pending = null)
    {
        var along = Axis(terminal).Along;
        var neighbour = page.Objects.OfType<DeviceObject>().Concat(pending ?? [])
            .Where(o => !ReferenceEquals(o, terminal) && IsTerminal(o) && !string.IsNullOrWhiteSpace(o.Reference) && SameRow(o, terminal))
            .OrderBy(o => Math.Abs(Axis(o).Along - along))
            .ThenBy(o => Axis(o).Along) // eşit uzaklıkta soldaki
            .FirstOrDefault();
        terminal.Reference = neighbour?.Reference ?? newStrip();
        terminal.TerminalNumber = NextNumber(doc, terminal.Reference, pending?.Where(p => !ReferenceEquals(p, terminal)));
    }

    /// <summary>Klemensin görünen adı: "-X1:3" (numarasızsa yalnızca blok).</summary>
    public static string Designation(DeviceObject d) =>
        string.IsNullOrEmpty(d.TerminalNumber) ? d.Reference : $"{d.Reference}:{d.TerminalNumber}";

    /// <summary>Köprünün çizileceği nokta: klemensin alt bağlantı ucu ile dairesi arası (sembol koordinatında 0; 2,5).</summary>
    public static Point2D BridgePoint(DeviceObject d) => d.LocalToGlobal(new Point2D(0, 2.5));

    /// <summary>Klemensin köprülendiği klemensler (aynı sayfada).</summary>
    public static IEnumerable<DeviceObject> BridgedWith(Page page, DeviceObject d) =>
        page.TerminalBridges.Where(b => b.Involves(d.Id))
            .Select(b => page.Find(b.A == d.Id ? b.B : b.A))
            .OfType<DeviceObject>();
}
