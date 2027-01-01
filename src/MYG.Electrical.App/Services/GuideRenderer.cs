using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Block = System.Windows.Documents.Block;
using Inline = System.Windows.Documents.Inline;
using MdBlock = Markdig.Syntax.Block;
using MdInline = Markdig.Syntax.Inlines.Inline;
using MdTable = Markdig.Extensions.Tables.Table;
using Table = System.Windows.Documents.Table;
using TableCell = System.Windows.Documents.TableCell;
using TableRow = System.Windows.Documents.TableRow;

namespace MYG.Electrical.App.Services;

/// <summary>Kılavuzdaki bir başlık: metni, düzeyi, bağlantı adı (#…) ve belgedeki yeri.</summary>
public sealed record GuideHeading(int Level, string Text, string Anchor, Block Target);

public sealed record GuidePage(FlowDocument Document, IReadOnlyList<GuideHeading> Headings)
{
    public string? Title => Headings.FirstOrDefault(h => h.Level == 1)?.Text;
}

/// <summary>
/// Kılavuz Markdown'ını FlowDocument'e çevirir. İşlenemeyen öğe düz metin olarak görünür.
/// Renkler tema fırçalarından (DynamicResource) gelir.
/// </summary>
public sealed partial class GuideRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UsePipeTables().UseAutoLinks().Build();

    private readonly Func<string, ImageSource?> _image;
    private readonly Action<string> _openLink;
    private readonly List<GuideHeading> _headings = [];
    private string _source = string.Empty;

    private GuideRenderer(Func<string, ImageSource?> image, Action<string> openLink)
    {
        _image = image;
        _openLink = openLink;
    }

    /// <param name="markdown">Konu metni.</param>
    /// <param name="image">Markdown'daki resim yolu → resim (bulunamazsa null).</param>
    /// <param name="openLink">Bağlantıya tıklanınca çağrılır.</param>
    public static GuidePage Render(string markdown, Func<string, ImageSource?> image, Action<string> openLink)
    {
        var renderer = new GuideRenderer(image, openLink) { _source = markdown };
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 14,
            PagePadding = new Thickness(20, 8, 20, 20),
            TextAlignment = TextAlignment.Left,
            // Tek sütun: metin pencere genişliğine göre kayar
            ColumnWidth = 100_000,
        };
        document.SetResourceReference(FlowDocument.ForegroundProperty, "TextBrush");
        document.SetResourceReference(FlowDocument.BackgroundProperty, "AnthraciteBrush");
        renderer.AddBlocks(document.Blocks, Markdown.Parse(markdown, Pipeline));
        return new GuidePage(document, renderer._headings);
    }

    /// <summary>Başlık → bağlantı adı (GitHub kuralı: küçük harf, noktalama atılır, boşluk → "-").</summary>
    public static string Slug(string text) => Core.Help.GuideIndex.Slug(text);

    private void AddBlocks(BlockCollection target, ContainerBlock source)
    {
        foreach (var block in source)
        {
            try
            {
                if (Convert(block) is { } converted)
                {
                    target.Add(converted);
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                target.Add(PlainText(block));
            }
        }
    }

    private Block? Convert(MdBlock block)
    {
        switch (block)
        {
            case HeadingBlock heading:
                return Heading(heading);
            case ParagraphBlock paragraph:
                return Paragraph(paragraph.Inline, new Thickness(0, 0, 0, 8));
            case ListBlock list:
                return BulletList(list);
            case MdTable table:
                return PipeTable(table);
            case CodeBlock code:
                return Code(code.Lines.ToString());
            case QuoteBlock quote:
                var section = new Section { BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(10, 0, 0, 0) };
                section.SetResourceReference(System.Windows.Documents.Block.BorderBrushProperty, "SelectionBrush");
                AddBlocks(section.Blocks, quote);
                return section;
            case ThematicBreakBlock:
                var rule = new Paragraph { FontSize = 1, BorderThickness = new Thickness(0, 0, 0, 1), Margin = new Thickness(0, 8, 0, 12) };
                rule.SetResourceReference(System.Windows.Documents.Block.BorderBrushProperty, "BorderBrush");
                return rule;
            case HtmlBlock html:
                return Html(html.Lines.ToString());
            case LinkReferenceDefinitionGroup:
                return null;
            default:
                return PlainText(block);
        }
    }

    private Paragraph PlainText(MdBlock block) => new(new Run(Slice(block.Span))) { Margin = new Thickness(0, 0, 0, 8) };

    private string Slice(SourceSpan span) =>
        span.Start >= 0 && span.End < _source.Length && span.Length > 0 ? _source.Substring(span.Start, span.Length) : string.Empty;

    private Paragraph Heading(HeadingBlock heading)
    {
        var paragraph = Paragraph(heading.Inline, new Thickness(0, heading.Level == 1 ? 4 : 14, 0, 8));
        paragraph.FontWeight = FontWeights.SemiBold;
        paragraph.FontSize = heading.Level switch { 1 => 24, 2 => 19, 3 => 16, _ => 14 };
        if (heading.Level == 2)
        {
            paragraph.SetResourceReference(TextElement.ForegroundProperty, "SelectionBrush");
        }

        var text = new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text.Trim();
        var slug = Slug(text);
        var anchor = slug;
        for (var i = 1; _headings.Any(h => h.Anchor == anchor); i++)
        {
            anchor = $"{slug}-{i}";
        }
        _headings.Add(new GuideHeading(heading.Level, text, anchor, paragraph));
        return paragraph;
    }

    private Paragraph Paragraph(ContainerInline? inlines, Thickness margin)
    {
        var paragraph = new Paragraph { Margin = margin };
        AddInlines(paragraph.Inlines, inlines);
        return paragraph;
    }

    private List BulletList(ListBlock source)
    {
        var list = new List
        {
            MarkerStyle = source.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
            Margin = new Thickness(0, 0, 0, 8),
            Padding = new Thickness(24, 0, 0, 0),
        };
        if (source.IsOrdered && int.TryParse(source.OrderedStart, out var start) && start > 0)
        {
            list.StartIndex = start;
        }
        foreach (var item in source.OfType<ListItemBlock>())
        {
            var listItem = new ListItem();
            AddBlocks(listItem.Blocks, item);
            foreach (var paragraph in listItem.Blocks.OfType<Paragraph>())
            {
                paragraph.Margin = new Thickness(0, 0, 0, 3);
            }
            list.ListItems.Add(listItem);
        }
        return list;
    }

    private Table PipeTable(MdTable source)
    {
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 12), BorderThickness = new Thickness(1, 1, 0, 0) };
        table.SetResourceReference(System.Windows.Documents.Block.BorderBrushProperty, "BorderBrush");

        var rows = source.OfType<Markdig.Extensions.Tables.TableRow>().ToList();
        var columns = rows.Count == 0 ? 0 : rows.Max(r => r.Count);
        for (var c = 0; c < columns; c++)
        {
            // Sütun genişliği en uzun hücre metniyle orantılı; çok kısa ve çok uzun sütunlar sınırlanır
            var length = rows.Where(r => c < r.Count).Max(r => Slice(r[c].Span).Length);
            table.Columns.Add(new TableColumn { Width = new GridLength(Math.Clamp(length, 8, 48), GridUnitType.Star) });
        }

        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        foreach (var sourceRow in rows)
        {
            var row = new TableRow();
            if (sourceRow.IsHeader)
            {
                row.FontWeight = FontWeights.SemiBold;
                row.SetResourceReference(TextElement.BackgroundProperty, "PanelHeaderBrush");
            }
            foreach (var sourceCell in sourceRow.OfType<Markdig.Extensions.Tables.TableCell>())
            {
                var cell = new TableCell { Padding = new Thickness(8, 4, 8, 4), BorderThickness = new Thickness(0, 0, 1, 1) };
                cell.SetResourceReference(TableCell.BorderBrushProperty, "BorderBrush");
                AddBlocks(cell.Blocks, sourceCell);
                foreach (var paragraph in cell.Blocks.OfType<Paragraph>())
                {
                    paragraph.Margin = new Thickness(0);
                }
                row.Cells.Add(cell);
            }
            group.Rows.Add(row);
        }
        return table;
    }

    private static Paragraph Code(string text)
    {
        var paragraph = new Paragraph(new Run(text))
        {
            FontFamily = new FontFamily("Consolas"),
            FontSize = 13,
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 0, 0, 10),
        };
        paragraph.SetResourceReference(TextElement.BackgroundProperty, "PanelBrush");
        return paragraph;
    }

    private Block Html(string html)
    {
        var image = ImgTag().Match(html);
        if (!image.Success)
        {
            return new Paragraph(new Run(html)) { Margin = new Thickness(0, 0, 0, 8) };
        }
        var width = double.TryParse(Attribute(image.Value, "width"), System.Globalization.CultureInfo.InvariantCulture, out var w) ? w : (double?)null;
        return new Paragraph(Picture(Attribute(image.Value, "src"), Attribute(image.Value, "alt"), width)) { Margin = new Thickness(0, 4, 0, 10) };
    }

    private static string Attribute(string tag, string name) =>
        Regex.Match(tag, $"\\b{name}\\s*=\\s*\"([^\"]*)\"", RegexOptions.IgnoreCase).Groups[1].Value;

    private Inline Picture(string path, string alt, double? width)
    {
        if (_image(path) is not { } source)
        {
            return new Run(alt.Length > 0 ? alt : path);
        }
        var image = new Image
        {
            Source = source,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly,
            MaxWidth = width ?? source.Width,
            ToolTip = alt.Length > 0 ? alt : null,
            Cursor = Cursors.Hand,
        };
        // Down olayı tüketilir: belge görüntüleyici metin seçimine başlamasın
        image.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            ShowFullSize(image, alt);
        };
        return new InlineUIContainer(image);
    }

    /// <summary>Resmi gerçek boyunda ayrı pencerede açar; Esc kapatır.</summary>
    private static void ShowFullSize(Image thumbnail, string title)
    {
        var window = new Window
        {
            Title = title,
            Owner = Window.GetWindow(thumbnail),
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent = SizeToContent.WidthAndHeight,
            MaxWidth = SystemParameters.WorkArea.Width,
            MaxHeight = SystemParameters.WorkArea.Height,
            ShowInTaskbar = false,
            Content = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = new Image { Source = thumbnail.Source, Stretch = Stretch.None },
            },
        };
        window.SetResourceReference(Control.BackgroundProperty, "AnthraciteBrush");
        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                window.Close();
            }
        };
        window.Show();
    }

    private void AddInlines(InlineCollection target, ContainerInline? source)
    {
        if (source is null)
        {
            return;
        }
        foreach (var inline in source)
        {
            try
            {
                if (Convert(inline) is { } converted)
                {
                    target.Add(converted);
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                target.Add(new Run(Slice(inline.Span)));
            }
        }
    }

    private Inline? Convert(MdInline inline)
    {
        switch (inline)
        {
            case LiteralInline literal:
                return new Run(literal.Content.ToString());
            case CodeInline code:
                var run = new Run(code.Content) { FontFamily = new FontFamily("Consolas") };
                run.SetResourceReference(TextElement.ForegroundProperty, "ActiveToolBrush");
                return run;
            case EmphasisInline emphasis:
                Span span = emphasis.DelimiterCount >= 2 ? new Bold() : new Italic();
                AddInlines(span.Inlines, emphasis);
                return span;
            case LinkInline { IsImage: true } image:
                return Picture(image.Url ?? string.Empty, string.Concat(image.Descendants<LiteralInline>().Select(l => l.Content.ToString())), null);
            case LinkInline link:
                var hyperlink = Link(link.Url ?? string.Empty);
                AddInlines(hyperlink.Inlines, link);
                return hyperlink;
            case AutolinkInline auto:
                var autoLink = Link(auto.IsEmail ? "mailto:" + auto.Url : auto.Url);
                autoLink.Inlines.Add(new Run(auto.Url));
                return autoLink;
            case LineBreakInline lineBreak:
                return lineBreak.IsHard ? new LineBreak() : new Run(" ");
            case HtmlEntityInline entity:
                return new Run(entity.Transcoded.ToString());
            case HtmlInline html:
                return html.Tag.StartsWith("<br", StringComparison.OrdinalIgnoreCase) ? new LineBreak() : new Run(html.Tag);
            case ContainerInline container:
                var group = new Span();
                AddInlines(group.Inlines, container);
                return group;
            default:
                return new Run(Slice(inline.Span));
        }
    }

    private Hyperlink Link(string url)
    {
        var hyperlink = new Hyperlink { ToolTip = url };
        hyperlink.SetResourceReference(TextElement.ForegroundProperty, "SelectionBrush");
        hyperlink.Click += (_, _) => _openLink(url);
        return hyperlink;
    }

    [GeneratedRegex("<img\\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ImgTag();
}
