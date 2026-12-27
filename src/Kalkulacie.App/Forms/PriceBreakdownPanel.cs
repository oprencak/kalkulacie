using System.Drawing.Drawing2D;

namespace Kalkulacie.App.Forms;

/// <summary>
/// Karta s rozpisom jednej ceny výrobku: položky výpočtu pod sebou (popis vľavo, hodnota vpravo)
/// a pod čiarou výsledná cena. V detaile výrobku sú dve vedľa seba — Cena a Cena II.
/// </summary>
internal sealed class PriceBreakdownPanel : Control, ICustomPainted
{
    /// <param name="Note">Tlmená poznámka za popisom — čím sa položka násobí alebo z čoho vznikla.</param>
    internal sealed record Line(string Label, string Value, string? Note = null);

    // Písma sa pýtajú pri každom kreslení — zväčšenie rozhrania sa môže zmeniť za behu
    private static Font LabelFont => Theme.ScaledFont("Segoe UI", 9F);
    private static Font TotalLabelFont => Theme.ScaledFont("Segoe UI Semibold", 9.75F);
    private static Font TotalValueFont => Theme.ScaledFont("Segoe UI Semibold", 12F);

    private const TextFormatFlags LeftFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
    private const TextFormatFlags RightFlags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    private IReadOnlyList<Line> _lines = [];
    private Line _total = new("", "");

    public PriceBreakdownPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>Zobrazí výslednú cenu a položky, z ktorých vznikla (v poradí výpočtu).</summary>
    public void Display(Line total, params Line[] lines)
    {
        _total = total;
        _lines = lines;
        AccessibleName = total.Label;
        AccessibleDescription = string.Join(". ", lines.Append(total).Select(Describe));
        Invalidate();
    }

    private static string Describe(Line line) =>
        line.Note is null ? $"{line.Label}: {line.Value}" : $"{line.Label} ({line.Note}): {line.Value}";

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.BackgroundOf(Parent));

        float scale = Theme.Scale(this);
        int S(float value) => (int)Math.Round(value * scale);

        var card = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        using (var path = Theme.RoundedRect(card, 7f * scale))
        {
            using var fill = new SolidBrush(Theme.Surface);
            using var border = new Pen(Theme.Border);
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        int pad = S(14), left = pad, width = Width - 2 * pad;
        if (width <= 0) return;

        // Výsledná cena je vždy dole, aby boli obe karty vedľa seba zarovnané aj pri rôznom počte položiek
        int totalHeight = TotalValueFont.Height + S(14);
        int separator = Height - totalHeight - 1;
        using (var line = new Pen(Theme.GridLine))
            g.DrawLine(line, left, separator, left + width, separator);
        DrawLine(g, _total, new Rectangle(left, separator + 1, width, totalHeight),
            TotalLabelFont, TotalValueFont, Theme.Accent, S(6));

        int rowHeight = LabelFont.Height + S(5);
        int y = S(8);
        foreach (var item in _lines)
        {
            if (y + rowHeight > separator) break;
            DrawLine(g, item, new Rectangle(left, y, width, rowHeight), LabelFont, LabelFont, Theme.Text, S(6));
            y += rowHeight;
        }
    }

    /// <summary>Jeden riadok: hodnota vpravo, vľavo popis a za ním tlmená poznámka (skráti sa, ak sa nezmestí).</summary>
    private static void DrawLine(Graphics g, Line line, Rectangle bounds, Font labelFont, Font valueFont,
        Color valueColor, int gap)
    {
        const TextFormatFlags Measure = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        TextRenderer.DrawText(g, line.Value, valueFont, bounds, valueColor, Theme.Surface, RightFlags);
        int valueWidth = TextRenderer.MeasureText(g, line.Value, valueFont, bounds.Size, Measure).Width;

        var text = new Rectangle(bounds.Left, bounds.Top, bounds.Width - valueWidth - gap * 2, bounds.Height);
        if (text.Width <= 0) return;
        TextRenderer.DrawText(g, line.Label, labelFont, text, Theme.Text, Theme.Surface, LeftFlags);
        if (line.Note is null) return;

        int labelWidth = TextRenderer.MeasureText(g, line.Label, labelFont, text.Size, Measure).Width;
        var note = Rectangle.FromLTRB(text.Left + labelWidth + gap, text.Top, text.Right, text.Bottom);
        if (note.Width > 0)
            TextRenderer.DrawText(g, line.Note, LabelFont, note, Theme.TextMuted, Theme.Surface, LeftFlags);
    }
}
