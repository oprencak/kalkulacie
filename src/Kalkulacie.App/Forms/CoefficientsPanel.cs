using System.Drawing.Drawing2D;
using Kalkulacie.Core.Calculations;
using Kalkulacie.Core.Enums;

namespace Kalkulacie.App.Forms;

/// <summary>
/// Prehľad koeficientov, s ktorými bola uložená kalkulácia výrobku vypočítaná: karta s dlaždicami
/// (prirážky v percentách ako v okne Koeficienty). Zobrazuje len koeficienty platné pre typ výroby výrobku.
/// V druhom rade sú hodnoty Ceny II; chýba pri kalkuláciách uložených skôr, než Cena II pribudla.
/// </summary>
internal sealed class CoefficientsPanel : Control, ICustomPainted
{
    // Písma sa pýtajú pri každom kreslení — zväčšenie rozhrania sa môže zmeniť za behu
    private static Font TitleFont => Theme.ScaledFont("Segoe UI Semibold", 9F);
    private static Font LabelFont => Theme.ScaledFont("Segoe UI", 8.25F);
    private static Font ValueFont => Theme.ScaledFont("Segoe UI Semibold", 12F);

    private const TextFormatFlags TextFlags = TextFormatFlags.Left | TextFormatFlags.SingleLine |
        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    internal sealed record Tile(string Label, string Value);

    /// <summary>Výška, ktorú karta práve potrebuje: jeden rad dlaždíc, s Cenou II dva.</summary>
    public int PreferredHeight => UiZoom.Px(_priceIITiles.Count > 0 ? 112 : 70);

    private string _subtitle = "";
    private List<Tile> _tiles = [];
    private List<Tile> _priceIITiles = [];

    public CoefficientsPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.StaticText;
        AccessibleName = "Koeficienty výpočtu";
    }

    /// <summary>Zobrazí koeficienty, s ktorými bola uložená kalkulácia vypočítaná.</summary>
    public void Display(SavedCalculation? calculation)
    {
        if (calculation is null)
        {
            _subtitle = "";
            _tiles = [];
            _priceIITiles = [];
        }
        else
        {
            bool manual = calculation.Mode == CalculationMode.Manual;
            _subtitle = $"{(manual ? "Ručná" : "Strojová")} výroba · {calculation.CalculatedAtUtc.ToLocalTime():d.M.yyyy HH:mm}";
            (_tiles, _priceIITiles) = Tiles(calculation);
        }

        AccessibleDescription = _tiles.Count == 0
            ? ""
            : _subtitle + ". " + string.Join(". ", _tiles.Concat(_priceIITiles).Select(t => $"{t.Label}: {t.Value}"));
        Invalidate();
    }

    /// <summary>
    /// Koeficienty, s ktorými bola kalkulácia vypočítaná — len tie, ktoré platia pre jej typ výroby. Druhý
    /// zoznam sú hodnoty Ceny II; prázdny pri kalkulácii uloženej skôr, než Cena II pribudla.
    /// </summary>
    internal static (List<Tile> Main, List<Tile> PriceII) Tiles(SavedCalculation calculation)
    {
        bool manual = calculation.Mode == CalculationMode.Manual;
        var used = calculation.Settings;
        List<Tile> main =
        [
            new("Plošný materiál – odpad", Percent(manual ? used.AreaMaterialManual : used.AreaMaterialAutomatic)),
            new("Kusový materiál – odpad", Percent(used.PieceMaterial)),
            new("Prirážka k UVN", Percent(manual ? used.MarginManual : used.MarginAutomatic)),
            new("Zaokrúhľovanie", Rounding(used.RoundingDecimals)),
        ];
        List<Tile> priceII = calculation.Summary.PriceII is not null && used.PriceIILaborCoefficient is { } labor
            ?
            [
                new("Cena II – koeficient práce", Percent(labor)),
                new("Cena II – doprava", Share(used.PriceIITransport)),
                new("Cena II – platba v hotovosti", Share(used.PriceIICashPayment)),
            ]
            : [];
        return (main, priceII);
    }

    /// <summary>Koeficient ako prirážka v percentách (1,15 → „+15 %“), rovnako ako v okne Koeficienty.</summary>
    internal static string Percent(decimal coefficient)
    {
        decimal percent = (coefficient - 1) * 100;
        string sign = percent > 0 ? "+" : percent < 0 ? "−" : "";
        return $"{sign}{Math.Abs(percent):0.####} %";
    }

    /// <summary>Podiel z UVN II ako percentá (0,05 → „+5 %“); „—“, ak ho uložená kalkulácia nemá.</summary>
    private static string Share(decimal? share) => share is { } value ? Percent(1 + value) : "—";

    private static string Rounding(int? decimals) => decimals switch
    {
        null => "bez zaokrúhlenia",
        1 => "1 des. miesto",
        >= 2 and <= 4 => $"{decimals} des. miesta",
        _ => $"{decimals} des. miest",
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.BackgroundOf(Parent));

        float scale = Theme.Scale(this);
        int S(float value) => (int)Math.Round(value * scale);

        var rect = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        using (var path = Theme.RoundedRect(rect, 7f * scale))
        {
            using var fill = new SolidBrush(Theme.Surface);
            using var border = new Pen(Theme.Border);
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        if (_tiles.Count == 0)
        {
            TextRenderer.DrawText(g, "Vyberte výrobok — zobrazia sa koeficienty, s ktorými bol vypočítaný.", LabelFont,
                ClientRectangle, Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            return;
        }

        int labelHeight = LabelFont.Height, valueHeight = ValueFont.Height;
        int blockHeight = labelHeight + S(1) + valueHeight;
        int pad = S(14);

        // Jeden rad dlaždíc je zvislo v strede karty; s Cenou II sú rady dva a karta sa delí na polovice
        int rows = _priceIITiles.Count > 0 ? 2 : 1;
        int rowHeight = Height / rows;
        int top = Math.Max(S(4), (rowHeight - blockHeight) / 2);

        // Nadpis vľavo: čo karta ukazuje, pre aký typ výroby a kedy sa počítalo
        int headingWidth = Math.Min(S(200), Width / 4);
        var heading = new Rectangle(pad, top, headingWidth - pad, TitleFont.Height);
        TextRenderer.DrawText(g, "Koeficienty výpočtu", TitleFont, heading, Theme.Text, Theme.Surface, TextFlags);
        heading.Offset(0, TitleFont.Height + S(3));
        heading.Height = labelHeight;
        TextRenderer.DrawText(g, _subtitle, LabelFont, heading, Theme.TextMuted, Theme.Surface, TextFlags);

        // Dlaždice: popis a hodnota. Oba rady majú rovnako široké stĺpce, aby boli pod sebou.
        float tileWidth = (Width - headingWidth) / (float)_tiles.Count;
        using var line = new Pen(Theme.GridLine);
        for (int i = 0; i < _tiles.Count; i++)
        {
            int x = (int)(headingWidth + i * tileWidth);
            g.DrawLine(line, x, S(10), x, Height - S(10));
        }
        if (rows == 2)
            g.DrawLine(line, headingWidth, rowHeight, Width - S(10), rowHeight);

        DrawTiles(_tiles, top);
        DrawTiles(_priceIITiles, rowHeight + top);

        void DrawTiles(List<Tile> tiles, int y)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                int x = (int)(headingWidth + i * tileWidth);
                var text = new Rectangle(x + pad, y, (int)tileWidth - pad - S(6), labelHeight);
                TextRenderer.DrawText(g, tiles[i].Label, LabelFont, text, Theme.TextMuted, Theme.Surface, TextFlags);
                text.Offset(0, labelHeight + S(1));
                text.Height = valueHeight;
                TextRenderer.DrawText(g, tiles[i].Value, ValueFont, text, Theme.Text, Theme.Surface, TextFlags);
            }
        }
    }
}
