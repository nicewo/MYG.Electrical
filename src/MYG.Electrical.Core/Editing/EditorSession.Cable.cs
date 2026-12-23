using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;
using MYG.Electrical.Core.Network;

namespace MYG.Electrical.Core.Editing;

public sealed partial class EditorSession
{
    /// <summary>
    /// Kablo tanımı çizer (iki nokta, tellerin üzerinden çapraz). Etiket sıradaki boş "-W" numarası; damar sayısı kesilen
    /// tel sayısı (en az 2), kesilenlerde PE varsa "G" (yeşil-sarı damarlı), kesit tellerin girilmiş kesitinden.
    /// </summary>
    public CableObject? AddCable(Point2D a, Point2D b)
    {
        if (a == b)
        {
            return null;
        }
        var cable = new CableObject { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Reference = NextCableReference() };
        if (Network.Wires.TryGetValue(_activePage, out var wires))
        {
            var crossed = CableCores.Crossed(cable, wires);
            if (crossed.Count > 0)
            {
                cable.HasPe = crossed.Any(c => CableCores.IsPe(Document, Network, c.Wire));
                cable.Cores = Math.Max(2, crossed.Count);
                var section = crossed.Select(c => _activePage.FindWireData(c.Wire.From, c.Wire.To)?.CrossSection.Trim() ?? string.Empty)
                    .FirstOrDefault(s => s.Length > 0);
                if (section is not null)
                {
                    cable.CrossSection = section.Replace("mm²", string.Empty, StringComparison.Ordinal).Trim();
                }
            }
        }
        AddObject(cable);
        return cable;
    }

    /// <summary>Projede kullanılmayan ilk "-Wn".</summary>
    public string NextCableReference()
    {
        var used = Document.Pages.SelectMany(p => p.Objects.OfType<CableObject>()).Select(c => c.Reference.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; ; i++)
        {
            if (!used.Contains($"-W{i}"))
            {
                return $"-W{i}";
            }
        }
    }
}
