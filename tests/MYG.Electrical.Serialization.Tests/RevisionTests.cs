using MYG.Electrical.Core.Pages;
using MYG.Electrical.Infrastructure.Serialization;

namespace MYG.Electrical.Serialization.Tests;

/// <summary>Revizyon izleme: harf sırası, parmak izi, değişiklik bulma, yayınlama, geri alma, kayıt.</summary>
public class RevisionTests
{
    [Theory]
    [InlineData("", "A")]
    [InlineData("A", "B")]
    [InlineData("Z", "AA")]
    [InlineData("AZ", "BA")]
    [InlineData("1", "2")]
    [InlineData("R09", "R10")]
    [InlineData("b", "C")]
    public void Next_revision(string current, string next) => Assert.Equal(next, RevisionTracker.Next(current));

    [Fact]
    public void Publish_marks_changed_pages_and_can_be_undone()
    {
        var p = new DuzHatSirlama();
        var s = p.Session;
        var doc = p.Doc;
        Assert.Null(RevisionTracker.Changes(doc));
        Assert.Equal(string.IsNullOrWhiteSpace(doc.Project.Revision) ? "A" : doc.Project.Revision, s.UpcomingRevision);

        // İlk yayın: damga yok, fotoğraf alınır
        var first = s.UpcomingRevision;
        Assert.Equal(0, s.PublishRevision("İlk yayın", "MYG", "23.12.2026"));
        Assert.NotNull(doc.Baseline);
        Assert.True(RevisionTracker.Changes(doc)!.IsEmpty);
        Assert.Equal($"{first}: İlk yayın", doc.Project.Revisions[^1].Change);

        // Bir sayfada bir nesneyi kaydır, bir sayfa ekle
        var page = doc.Pages[3];
        var hash = RevisionTracker.Hash(page);
        page.RevisionMark = "X";
        Assert.Equal(hash, RevisionTracker.Hash(page)); // damga parmak izine girmez
        page.RevisionMark = "";
        s.ActivePage = page;
        var obj = page.Objects.OfType<Core.Model.DeviceObject>().First();
        s.Select(obj);
        s.MoveSelection(10, 0);
        var changes = RevisionTracker.Changes(doc)!;
        Assert.Equal([page], changes.Changed);
        Assert.Contains("Sayfa 4 değişti", RevisionTracker.Summary(doc, changes));

        var next = s.UpcomingRevision;
        Assert.Equal(RevisionTracker.Next(first), next);
        Assert.Equal(1, s.PublishRevision(RevisionTracker.Summary(doc, changes), "MYG", "24.12.2026"));
        Assert.Equal(next, page.RevisionMark);
        Assert.Equal(next, doc.Project.Revision);
        Assert.Equal(next, doc.Baseline!.Revision);
        Assert.Equal("", doc.Pages[2].RevisionMark);
        Assert.True(RevisionTracker.Changes(doc)!.IsEmpty);

        // Tek Ctrl+Z ile yayın geri alınır
        s.Undo();
        Assert.Equal("", page.RevisionMark);
        Assert.Equal(first, doc.Project.Revision);
        Assert.Equal(first, doc.Baseline!.Revision);
        Assert.Equal([page], RevisionTracker.Changes(doc)!.Changed);
        s.Redo();

        // Kayıt / açılış: fotoğraf ve damga korunur, değişiklik yok görünür
        var loaded = ProjectSerializer.Deserialize(ProjectSerializer.Serialize(doc));
        Assert.Equal(next, loaded.Pages[3].RevisionMark);
        Assert.True(RevisionTracker.Changes(loaded)!.IsEmpty);
    }
}
