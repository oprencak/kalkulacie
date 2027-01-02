using System.Drawing.Drawing2D;
using Kalkulacie.Core.Calculations;

namespace Kalkulacie.App.Forms;

/// <summary>
/// Karta s rozpisom jednej ceny výrobku: položky výpočtu pod sebou (popis vľavo, hodnota vpravo)
/// a pod čiarou výsledná cena. V detaile výrobku sú dve vedľa seba — Cena a Cena II.
/// </summary>
internal sealed class PriceBreakdownPanel : Control, ICustomPainted
{
    /// <param name="Note">Tlmená poznámka za popisom — čím sa položka násobí alebo z čoho vznikla.</param>
    internal sealed record Line(string Label, string Value, string? Note = null);

    /// <summary>Rozpis jednej ceny: výsledná cena a položky, z ktorých vznikla (v poradí výpočtu).</summary>
    internal sealed record Breakdown(Line Total, IReadOnlyList<Line> Lines);

    /// <summary>Rozpis Ceny — vzorec z FoxPro: materiál + práca = UVN, k nemu prirážka <paramref name="margin"/>.</summary>
    public static Breakdown Price(PriceSummary summary, decimal margin) => new(
        new("Cena", Amount(summary.BasePrice), $"UVN {CoefficientsPanel.Percent(margin)}"),
        [
            new("Materiál", Amount(summary.MaterialTotal)),
            new("Práca", Amount(summary.OperationTotal)),
            new("UVN", Amount(summary.Uvn)),
        ]);

    /// <summary>Rozpis Ceny II; doprava a platba v hotovosti sú podiely z UVN II (0,05 = 5 %).</summary>
    public static Breakdown PriceII(decimal materialTotal, PriceIISummary priceII, decimal laborCoefficient,
        decimal transport, decimal cashPayment) => new(
        new("Cena II", Amount(priceII.Price)),
        [
            new("Materiál", Amount(materialTotal)),
            new("Práca", Amount(priceII.Labor), CoefficientsPanel.Percent(laborCoefficient)),
            new("UVN II", Amount(priceII.Uvn)),
            new("Doprava", Amount(priceII.Transport), ShareOfUvnII(transport)),
            new("Platba v hotovosti", Amount(priceII.CashPayment), ShareOfUvnII(cashPayment)),
        ]);

    private static string ShareOfUvnII(decimal share) => $"{share * 100:0.####} % z UVN II";

    private static string Amount(decimal value) => value.ToString("N4");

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

    /// <summary>Zobrazí výslednú cenu a položky, z ktorých vznikla.</summary>
    public void Display(Breakdown breakdown)
    {
        _total = breakdown.Total;
        _lines = breakdown.Lines;
        AccessibleName = _total.Label;
        AccessibleDescription = string.Join(". ", _lines.Append(_total).Select(Describe));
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
