using MYG.Electrical.Core.Geometry;
using MYG.Electrical.Core.Model;

namespace MYG.Electrical.Core.Editing;

/// <summary>Seçimi hizalama yönü.</summary>
public enum AlignMode
{
    Left,
    CenterX,
    Right,
    Top,
    CenterY,
    Bottom,
}

/// <summary>Seçimi öne/arkaya alma.</summary>
public enum ZOrderMove
{
    Forward,
    Backward,
    ToFront,
    ToBack,
}

/// <summary>
/// Düzenle araç çubuğu: hizalama, aralıkları eşitleme, aynı boyut ve öne/arkaya alma. Yakalama açıksa sonuç
/// ızgaraya oturur (bağlantı noktaları ızgarada kalır, kablolar düzgün çıkar); kapalıysa tam değerle hizalanır.
/// Her işlem tek geri alma adımıdır.
/// </summary>
public sealed partial class EditorSession
{
    /// <summary>Hizalama/aralık için nesnenin kapladığı alan (cihazda sembolün kendisi, etiket hariç).</summary>
    private Rect2D ArrangeBounds(DrawingObject o) => ObjectBounds.Get(o, Catalog);

    /// <summary>
    /// Yakalama açıkken hizalanan nokta: cihaz, potansiyel gibi nesnelerde bağlantı noktası (ızgarada duran yer),
    /// diğerlerinde sınır kenarı. Kapalıyken daima sınır.
    /// </summary>
    private double Coordinate(DrawingObject o, AlignMode mode)
    {
        var b = ArrangeBounds(o);
        return mode switch
        {
            AlignMode.Left => b.Left,
            AlignMode.Right => b.Right,
            AlignMode.CenterX => Settings.SnapEnabled && o is SymbolObject or SinglePinObject ? o.SnapPoint.X : b.Center.X,
            AlignMode.Top => b.Top,
            AlignMode.Bottom => b.Bottom,
            _ => Settings.SnapEnabled && o is SymbolObject or SinglePinObject ? o.SnapPoint.Y : b.Center.Y,
        };
    }

    private double SnapDelta(double d) =>
        Settings.SnapEnabled && Settings.GridSpacing > 0 ? Math.Round(d / Settings.GridSpacing) * Settings.GridSpacing : d;

    /// <summary>
    /// Seçili nesneleri hizalar: sol/sağ/üst/alt seçimin en dış kenarına, ortalar seçimin ortasına. Yakalama açıkken
    /// her nesnenin kayması ızgara adımına yuvarlanır. Taşınan nesne sayısını döndürür.
    /// </summary>
    public int AlignSelection(AlignMode mode)
    {
        var targets = SelectedObjects;
        if (targets.Count < 2)
        {
            return 0;
        }
        var values = targets.Select(o => Coordinate(o, mode)).ToList();
        var all = targets.Select(ArrangeBounds).Aggregate((a, b) => a.Union(b));
        var target = mode switch
        {
            AlignMode.Left => values.Min(),
            AlignMode.Top => values.Min(),
            AlignMode.Right => values.Max(),
            AlignMode.Bottom => values.Max(),
            AlignMode.CenterX => Settings.SnapEnabled ? Snap(all.Center).X : all.Center.X,
            _ => Settings.SnapEnabled ? Snap(all.Center).Y : all.Center.Y,
        };
        var horizontal = mode is AlignMode.Left or AlignMode.CenterX or AlignMode.Right;
        var moves = new List<(DrawingObject Obj, double D)>();
        for (var i = 0; i < targets.Count; i++)
        {
            var d = SnapDelta(target - values[i]);
            if (Math.Abs(d) > 1e-9)
            {
                moves.Add((targets[i], d));
            }
        }
        return ApplyMoves(moves, horizontal, "Hizala");
    }

    /// <summary>
    /// Aralıkları eşitler: en dıştaki iki nesne yerinde kalır, aradakiler aralarındaki boşluk eşit olacak şekilde
    /// dizilir (sınırdan sınıra). Yakalama açıkken konumlar ızgaraya yuvarlanır. En az üç nesne gerekir.
    /// </summary>
    public int DistributeSelection(bool horizontal)
    {
        var targets = SelectedObjects;
        if (targets.Count < 3)
        {
            return 0;
        }
        var items = targets.Select(o => (Obj: o, B: ArrangeBounds(o)))
            .OrderBy(x => horizontal ? x.B.Center.X : x.B.Center.Y).ToList();
        double Start(Rect2D b) => horizontal ? b.Left : b.Top;
        double Size(Rect2D b) => horizontal ? b.Width : b.Height;
        var first = items[0].B;
        var last = items[^1].B;
        var span = Start(last) + Size(last) - Start(first);
        var gap = (span - items.Sum(x => Size(x.B))) / (items.Count - 1);
        var moves = new List<(DrawingObject Obj, double D)>();
        var pos = Start(first) + Size(first) + gap;
        for (var i = 1; i < items.Count - 1; i++)
        {
            var d = SnapDelta(pos - Start(items[i].B));
            if (Math.Abs(d) > 1e-9)
            {
                moves.Add((items[i].Obj, d));
            }
            pos += Size(items[i].B) + gap;
        }
        return ApplyMoves(moves, horizontal, "Aralıkları eşitle");
    }

    private int ApplyMoves(List<(DrawingObject Obj, double D)> moves, bool horizontal, string description)
    {
        if (moves.Count == 0)
        {
            return 0;
        }
        var commands = moves.Select(m => (IEditCommand)new MoveObjectsCommand([m.Obj], horizontal ? m.D : 0, horizontal ? 0 : m.D, _activePage)).ToList();
        Execute(new PageCompositeCommand(description, _activePage, commands), moves.Select(m => m.Obj.Id).ToList());
        return moves.Count;
    }

    /// <summary>
    /// Seçili dikdörtgen ve resimleri aynı genişlik ve/veya yüksekliğe getirir (seçimdeki en büyük değer). Sol üst
    /// köşe yerinde kalır; yakalama açıkken boyut ızgara adımına yuvarlanır. Değişen nesne sayısını döndürür.
    /// </summary>
    public int MakeSameSize(bool width, bool height)
    {
        var sized = SelectedObjects.Where(o => o is RectangleObject or ImageObject).ToList();
        if (sized.Count < 2 || (!width && !height))
        {
            return 0;
        }
        static (double W, double H) SizeOf(DrawingObject o) => o switch
        {
            RectangleObject r => (r.Width, r.Height),
            ImageObject i => (i.Width, i.Height),
            _ => (0, 0),
        };
        var w = sized.Max(o => SizeOf(o).W);
        var h = sized.Max(o => SizeOf(o).H);
        if (Settings.SnapEnabled && Settings.GridSpacing > 0)
        {
            w = Math.Max(Settings.GridSpacing, SnapDelta(w));
            h = Math.Max(Settings.GridSpacing, SnapDelta(h));
        }
        var commands = new List<IEditCommand>();
        foreach (var o in sized)
        {
            var before = ObjectResize.Capture(o);
            var after = (double[])before.Clone();
            if (width)
            {
                after[2] = w;
            }
            if (height)
            {
                after[3] = h;
            }
            if (!after.SequenceEqual(before))
            {
                var obj = o;
                commands.Add(new SetPropertyCommand<double[]>("Aynı boyut", v => ObjectResize.Restore(obj, v), before, after, obj, _activePage));
            }
        }
        if (commands.Count == 0)
        {
            return 0;
        }
        Execute(new PageCompositeCommand("Aynı boyut", _activePage, commands), sized.Select(o => o.Id).ToList());
        return commands.Count;
    }

    /// <summary>Seçimi çizim sırasında öne/arkaya alır (üstte görünen sonra çizilir). Seçimin kendi sırası korunur.</summary>
    public bool MoveZOrder(ZOrderMove move)
    {
        var objects = _activePage.Objects;
        var before = objects.ToList();
        var selected = before.Where(o => _selection.Contains(o.Id)).ToList();
        if (selected.Count == 0)
        {
            return false;
        }
        var after = before.ToList();
        switch (move)
        {
            case ZOrderMove.ToFront:
                after = [.. before.Except(selected), .. selected];
                break;
            case ZOrderMove.ToBack:
                after = [.. selected, .. before.Except(selected)];
                break;
            case ZOrderMove.Forward:
                for (var i = after.Count - 2; i >= 0; i--)
                {
                    if (_selection.Contains(after[i].Id) && !_selection.Contains(after[i + 1].Id))
                    {
                        (after[i], after[i + 1]) = (after[i + 1], after[i]);
                    }
                }
                break;
            case ZOrderMove.Backward:
                for (var i = 1; i < after.Count; i++)
                {
                    if (_selection.Contains(after[i].Id) && !_selection.Contains(after[i - 1].Id))
                    {
                        (after[i], after[i - 1]) = (after[i - 1], after[i]);
                    }
                }
                break;
        }
        if (after.SequenceEqual(before))
        {
            return false;
        }
        void Apply(List<DrawingObject> order)
        {
            objects.Clear();
            objects.AddRange(order);
        }
        var name = move switch
        {
            ZOrderMove.ToFront => "En öne getir",
            ZOrderMove.ToBack => "En arkaya gönder",
            ZOrderMove.Forward => "Bir öne getir",
            _ => "Bir arkaya gönder",
        };
        Execute(new SetPropertyCommand<List<DrawingObject>>(name, Apply, before, after, selected[0], _activePage), null);
        return true;
    }
}
