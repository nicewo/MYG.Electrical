using MYG.Electrical.Core.Pages;

namespace MYG.Electrical.Core.Editing;

public sealed partial class EditorSession
{
    /// <summary>Yayınlanacak revizyon: ilk yayında projenin mevcut revizyonu (ör. A), sonrakilerde bir sonraki harf.</summary>
    public string UpcomingRevision => Document.Baseline is null
        ? (string.IsNullOrWhiteSpace(Document.Project.Revision) ? "A" : Document.Project.Revision.Trim())
        : RevisionTracker.Next(Document.Baseline.Revision);

    /// <summary>
    /// Revizyonu yayınlar (tek geri alma adımı): değişen/eklenen sayfalar yeni harfle damgalanır, revizyon tablosuna satır
    /// eklenir ("B: açıklama", tarih, ad), proje revizyonu güncellenir ve fotoğraf yenilenir. Damgalanan sayfa sayısı.
    /// </summary>
    public int PublishRevision(string change, string name, string date)
    {
        var revision = UpcomingRevision;
        var changes = RevisionTracker.Changes(Document);
        var stamped = 0;
        using (BeginBatch($"Revizyon {revision}"))
        {
            if (changes is not null)
            {
                foreach (var page in changes.Changed.Concat(changes.Added))
                {
                    SetDocumentProperty($"Revizyon damgası {page.Name}", () => page.RevisionMark, v => page.RevisionMark = v, revision, page);
                    stamped++;
                }
            }
            var info = Document.Project;
            var entry = new RevisionEntry { Change = $"{revision}: {change.Trim()}".TrimEnd(':', ' '), Date = date, Name = name.Trim() };
            var before = info.Revisions;
            SetDocumentProperty("Revizyon tablosu", () => info.Revisions, v => info.Revisions = v, [.. before, entry]);
            SetDocumentProperty("Revizyon", () => info.Revision, v => info.Revision = v, revision);
            // Fotoğraf damgalardan sonra alınır (damga parmak izine girmez)
            SetDocumentProperty("Revizyon fotoğrafı", () => Document.Baseline, v => Document.Baseline = v, RevisionTracker.Snapshot(Document, revision, date));
        }
        return stamped;
    }
}
