using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MYG.Electrical.Core.Editing;
using MYG.Electrical.Core.Rendering;

namespace MYG.Electrical.Drawing;

/// <summary>Yerinde yazı düzenleme olayının bilgisi.</summary>
public sealed class InlineTextEditedEventArgs(InlineTextTarget target, string text) : EventArgs
{
    public InlineTextTarget Target { get; } = target;
    public string Text { get; } = text;
}

/// <summary>
/// Yerinde yazı düzenleme: yazıya çift tıklayınca tam yerinde, aynı boy ve hizada küçük bir yazı kutusu açılır.
/// Enter kaydeder (çok satırlıda Shift+Enter yeni satır), Esc vazgeçer, dışarı tıklamak kaydeder.
/// </summary>
public sealed partial class DrawingCanvas
{
    private Popup? _inlinePopup;
    private TextBox? _inlineBox;
    private InlineTextTarget? _inlineTarget;
    private bool _inlineCancelled;

    /// <summary>Yerinde düzenleme bitti: uygulama değeri (gerekirse soru sorarak) işler.</summary>
    public event EventHandler<InlineTextEditedEventArgs>? InlineTextEdited;

    /// <summary>Yerinde düzenleme açık mı.</summary>
    public bool IsInlineEditing => _inlinePopup?.IsOpen == true;

    /// <summary>Verilen yazı için düzenleme kutusunu açar.</summary>
    public void BeginInlineEdit(InlineTextTarget target)
    {
        EndInlineEdit(commit: true);
        var scale = View.Scale;
        var p = target.Placement;
        var fontSize = Math.Max(9, p.Height * scale);
        var lines = Math.Max(1, TextLines.Split(target.Text).Length);
        var textWidth = AnnotationLayout.TextBounds(target.Text.Length > 0 ? target.Text : "MMMMMM", p.Position, p.Height, p.Align, p.Bold).Width * scale;
        var width = Math.Max(90, textWidth + 40);
        var height = fontSize * 1.35 * lines + 8;
        var anchor = WpfConvert.ToPoint(View.WorldToScreen(p.Position));
        var left = p.Align switch
        {
            TextAlign.Center => anchor.X - width / 2,
            TextAlign.Right => anchor.X - width + 4,
            _ => anchor.X - 4,
        };
        _inlineTarget = target;
        _inlineCancelled = false;
        _inlineBox = new TextBox
        {
            Text = target.Text,
            FontSize = fontSize,
            FontWeight = p.Bold ? FontWeights.Bold : FontWeights.Normal,
            FontFamily = new FontFamily($"{ProjectFont ?? "Arial"}, Arial, Segoe UI"),
            MinWidth = width,
            MinHeight = height,
            Padding = new Thickness(2, 0, 2, 0),
            VerticalContentAlignment = VerticalAlignment.Center,
            TextAlignment = p.Align switch { TextAlign.Center => TextAlignment.Center, TextAlign.Right => TextAlignment.Right, _ => TextAlignment.Left },
            Background = Brushes.White,
            Foreground = Brushes.Black,
            BorderBrush = SelectionBrush,
            BorderThickness = new Thickness(1.5),
            AcceptsReturn = false,
            ToolTip = target.Multiline ? $"{target.Title} — Enter: kaydet · Shift+Enter: yeni satır · Esc: vazgeç" : $"{target.Title} — Enter: kaydet · Esc: vazgeç",
        };
        _inlineBox.PreviewKeyDown += OnInlineKey;
        _inlinePopup = new Popup
        {
            Child = _inlineBox,
            PlacementTarget = this,
            Placement = PlacementMode.Relative,
            HorizontalOffset = left,
            VerticalOffset = anchor.Y - height / 2,
            StaysOpen = false,
            AllowsTransparency = true,
        };
        _inlinePopup.Opened += (_, _) =>
        {
            _inlineBox.Focus();
            Keyboard.Focus(_inlineBox);
            _inlineBox.SelectAll();
        };
        _inlinePopup.Closed += (_, _) => FinishInlineEdit();
        _inlinePopup.IsOpen = true;
    }

    private void OnInlineKey(object sender, KeyEventArgs e)
    {
        if (_inlineBox is null)
        {
            return;
        }
        switch (e.Key)
        {
            case Key.Escape:
                EndInlineEdit(commit: false);
                e.Handled = true;
                break;
            case Key.Enter when Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) && _inlineTarget?.Multiline == true:
                var at = _inlineBox.CaretIndex;
                _inlineBox.Text = _inlineBox.Text.Insert(at, "\n");
                _inlineBox.CaretIndex = at + 1;
                if (_inlinePopup is not null)
                {
                    _inlinePopup.VerticalOffset -= _inlineBox.FontSize * 0.6; // kutu iki yana büyür
                }
                e.Handled = true;
                break;
            case Key.Enter:
                EndInlineEdit(commit: true);
                e.Handled = true;
                break;
        }
    }

    /// <summary>Düzenlemeyi bitirir; <paramref name="commit"/> değilse değer atılır.</summary>
    public void EndInlineEdit(bool commit)
    {
        if (_inlinePopup is null)
        {
            return;
        }
        _inlineCancelled = !commit;
        _inlinePopup.IsOpen = false; // Closed → FinishInlineEdit
    }

    private void FinishInlineEdit()
    {
        var target = _inlineTarget;
        var text = _inlineBox?.Text;
        var cancelled = _inlineCancelled;
        _inlinePopup = null;
        _inlineBox = null;
        _inlineTarget = null;
        Focus();
        if (!cancelled && target is not null && text is not null && text != target.Text)
        {
            InlineTextEdited?.Invoke(this, new InlineTextEditedEventArgs(target, text));
        }
    }
}
