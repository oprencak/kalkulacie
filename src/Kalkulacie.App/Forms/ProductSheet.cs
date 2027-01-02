using System.Drawing.Drawing2D;
using Kalkulacie.Core.Calculations;
using Kalkulacie.Core.Enums;

namespace Kalkulacie.App.Forms;

/// <summary>
/// Tlačový list výrobku: hlavička (názov, typ výroby, databáza, dátum), celé zloženie, rozpis Ceny a Ceny II,
/// koeficienty výpočtu a upozornenia. Kreslí sa rovnako na tlačiareň aj do náhľadu (<see cref="ProductPrintForm"/>).
/// <para>
/// Všetky rozmery sú v stotinách palca (jednotka tlače). Písma majú veľkosť v jednotkách kresliacej plochy,
/// nie v bodoch — veľkosť textu tak určuje len transformácia plochy a náhľad je presnou zmenšeninou tlače.
/// </para>
/// </summary>
internal sealed class ProductSheet
{
    private sealed record Column(string Header, float Weight, StringAlignment Align, Func<SavedCalculationRow, string> Value);

    private static readonly Column[] Columns =
    [
        new("#", 0.4f, StringAlignment.Far, r => r.Position.ToString()),
        new("Typ", 0.85f, StringAlignment.Near, r => r.Type == RowType.Material ? "Materiál" : "Práca"),
        new("Položka", 3.1f, StringAlignment.Near, r => r.Name ?? ""),
        new("MJ", 0.5f, StringAlignment.Near, r => r.Unit ?? ""),
        new("Rozmer A", 0.85f, StringAlignment.Far, r => Quantity(r.DimensionA)),
        new("Rozmer B", 0.85f, StringAlignment.Far, r => Quantity(r.DimensionB)),
        new("Množstvo / počet ks", 1.1f, StringAlignment.Far, r => Quantity(r.Quantity)),
        new("Cena / sadzba", 1.1f, StringAlignment.Far, r => Amount(r.InputPrice)),
        new("Náklad", 1.1f, StringAlignment.Far, r => Amount(r.Cost)),
    ];

    private readonly string _database;
    private readonly SavedCalculation _calculation;
    private readonly List<PriceBreakdownPanel.Breakdown> _prices = [];
    private readonly List<List<CoefficientsPanel.Tile>> _coefficients;

    /// <param name="calculation">Kalkulácia výrobku zachytená v čase tlače (zloženie, ceny, koeficienty, upozornenia).</param>
    public ProductSheet(string name, string database, SavedCalculation calculation)
    {
        Name = name;
        _database = database;
        _calculation = calculation;

        var summary = calculation.Summary;
        var used = calculation.Settings;
        _prices.Add(PriceBreakdownPanel.Price(summary,
            calculation.Mode == CalculationMode.Manual ? used.MarginManual : used.MarginAutomatic));
        if (summary.PriceII is { } priceII && used.PriceIILaborCoefficient is { } labor)
            _prices.Add(PriceBreakdownPanel.PriceII(summary.MaterialTotal, priceII, labor,
                used.PriceIITransport ?? 0, used.PriceIICashPayment ?? 0));

        var (main, forPriceII) = CoefficientsPanel.Tiles(calculation);
        _coefficients = new[] { main, forPriceII }.Where(row => row.Count > 0).ToList();
    }

    public string Name { get; }

    /// <summary>
    /// Nakreslí stranu <paramref name="page"/> (od 1) do plochy <paramref name="area"/> a vráti počet strán.
    /// Strana mimo rozsahu (napr. 0) nič nekreslí — len spočíta strany.
    /// </summary>
    public int Draw(Graphics g, RectangleF area, int page)
    {
        using var renderer = new Renderer(this, g, area, page);
        return renderer.Run();
    }

    /// <summary>Počet strán pri tlačovej ploche <paramref name="area"/>.</summary>
    public int PageCount(RectangleF area)
    {
        using var bitmap = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bitmap);
        return Draw(g, area, 0);
    }

    private static string Amount(decimal? value) => value?.ToString("N4") ?? "";

    private static string Quantity(decimal? value) => value?.ToString("0.####") ?? "";

    /// <summary>
    /// Jeden prechod listom. Obsah sa ukladá zhora nadol a pri nedostatku miesta pokračuje na ďalšej strane;
    /// kreslí sa len to, čo padne na žiadanú stranu. Tlač aj náhľad tak delia list na strany rovnako.
    /// </summary>
    private sealed class Renderer : IDisposable
    {
        private const float SectionGap = 20;
        private const float CellPadding = 4;
        private const float CardPadding = 12;
        private const float CardRadius = 6;

        private readonly ProductSheet _sheet;
        private readonly Graphics _g;
        private readonly GraphicsState _state;
        private readonly RectangleF _area;
        private readonly int _target;

        private readonly Font _eyebrow = SheetFont("Segoe UI Semibold", 7.5f);
        private readonly Font _title = SheetFont("Segoe UI Semibold", 17f);
        private readonly Font _label = SheetFont("Segoe UI", 7.5f);
        private readonly Font _value = SheetFont("Segoe UI Semibold", 10f);
        private readonly Font _section = SheetFont("Segoe UI Semibold", 10.5f);
        private readonly Font _header = SheetFont("Segoe UI Semibold", 7.5f);
        private readonly Font _cell = SheetFont("Segoe UI", 8.5f);
        private readonly Font _cellBold = SheetFont("Segoe UI Semibold", 8.5f);
        private readonly Font _total = SheetFont("Segoe UI Semibold", 13f);

        private readonly SolidBrush _text = new(Theme.Text);
        private readonly SolidBrush _muted = new(Theme.TextMuted);
        private readonly SolidBrush _accent = new(Theme.AccentDark);
        private readonly SolidBrush _headerFill = new(Theme.Hover);
        private readonly SolidBrush _warningFill = new(Theme.WarningBack);
        private readonly Pen _line = new(Theme.Border, 0.5f);
        private readonly Pen _strongLine = new(Theme.TextMuted, 0.75f);
        private readonly Pen _rule = new(Theme.Accent, 1.5f);
        private readonly Pen _warningLine = new(Theme.WarningBorder, 0.75f);

        private readonly float _footerHeight;
        private int _page = 1;
        private float _y;

        public Renderer(ProductSheet sheet, Graphics g, RectangleF area, int target)
        {
            _sheet = sheet;
            _g = g;
            _state = g.Save();
            _area = area;
            _target = target;
            _y = area.Top;
            _footerHeight = LineHeight(_label) + 6;
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        /// <summary>Písmo veľkosti <paramref name="points"/> bodov, zadanej v stotinách palca (jednotka plochy).</summary>
        private static Font SheetFont(string family, float points) =>
            new(family, points * 100f / 72f, FontStyle.Regular, GraphicsUnit.World);

        private static float LineHeight(Font font) =>
            font.Size * font.FontFamily.GetLineSpacing(font.Style) / font.FontFamily.GetEmHeight(font.Style);

        private bool Drawing => _page == _target;

        /// <summary>Spodok miesta pre obsah — pod ním je päta strany.</summary>
        private float Bottom => _area.Bottom - _footerHeight - 8;

        public int Run()
        {
            Header();
            Composition();
            Prices();
            Coefficients();
            Warnings();

            int pages = _page;
            if (_target >= 1 && _target <= pages)
                Footer(pages);
            return pages;
        }

        // ── Ukladanie na strany ──────────────────────────────────────────────

        /// <summary>Ak sa blok výšky <paramref name="height"/> na stranu nezmestí, začne novú.</summary>
        private void Keep(float height)
        {
            if (_y > _area.Top && _y + height > Bottom)
            {
                _page++;
                _y = _area.Top;
            }
        }

        /// <summary>Vyhradí miesto pre blok (podľa potreby na novej strane) a vráti jeho hornú súradnicu.</summary>
        private float Place(float height)
        {
            Keep(height);
            float y = _y;
            _y += height;
            return y;
        }

        /// <summary>Nadpis časti; <paramref name="keepWith"/> je výška obsahu, ktorý má ostať na strane s ním.</summary>
        private void Section(string title, float keepWith, string? note = null)
        {
            if (_y > _area.Top) _y += SectionGap;

            float height = LineHeight(_section);
            Keep(height + 6 + keepWith);
            var bounds = new RectangleF(_area.Left, Place(height + 6), _area.Width, height);
            Text(title, _section, _text, bounds);
            if (note is not null)
                Text(note, _label, _muted, bounds, StringAlignment.Far);
        }

        // ── Kreslenie ────────────────────────────────────────────────────────

        private void Text(string text, Font font, Brush brush, RectangleF bounds,
            StringAlignment align = StringAlignment.Near, bool wrap = false)
        {
            if (!Drawing || text.Length == 0) return;

            using var format = Format(align, wrap);
            _g.DrawString(text, font, brush, wrap ? bounds : Roomy(bounds), format);
        }

        /// <summary>
        /// Riadok textu s trochou miesta nad a pod sebou. Text, ktorý treba skrátiť („…“), GDI+ do plochy vysokej
        /// presne na riadok nenakreslí vôbec; zvislo je vycentrovaný, takže sa tým neposunie.
        /// </summary>
        private static RectangleF Roomy(RectangleF line) => RectangleF.Inflate(line, 0, 2);

        /// <summary>
        /// Formát textu bez okraja, ktorý GDI+ inak pridáva okolo textu (úmerne veľkosti písma) — nadpis, popisy
        /// aj čísla rôznych veľkostí tak začínajú a končia presne na rovnakej zvislici.
        /// </summary>
        private static StringFormat Format(StringAlignment align = StringAlignment.Near, bool wrap = false)
        {
            var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.Alignment = align;
            format.LineAlignment = wrap ? StringAlignment.Near : StringAlignment.Center;
            format.Trimming = StringTrimming.EllipsisCharacter;
            if (!wrap) format.FormatFlags = (format.FormatFlags & ~StringFormatFlags.LineLimit) | StringFormatFlags.NoWrap;
            return format;
        }

        private float Width(string text, Font font)
        {
            using var format = Format();
            return _g.MeasureString(text, font, PointF.Empty, format).Width;
        }

        /// <summary>Výška textu zalomeného do šírky <paramref name="width"/>.</summary>
        private float WrappedHeight(string text, Font font, float width)
        {
            using var format = Format(wrap: true);
            return _g.MeasureString(text, font, new SizeF(width, 10000), format).Height;
        }

        private void HorizontalLine(Pen pen, float y)
        {
            if (Drawing) _g.DrawLine(pen, _area.Left, y, _area.Right, y);
        }

        private void Box(RectangleF bounds, Pen border, Brush? fill = null)
        {
            if (!Drawing) return;

            using var path = Theme.RoundedRect(bounds, CardRadius);
            if (fill is not null) _g.FillPath(fill, path);
            _g.DrawPath(border, path);
        }

        // ── Časti listu ──────────────────────────────────────────────────────

        private void Header()
        {
            float eyebrow = LineHeight(_eyebrow), titleLine = LineHeight(_title);
            // Dlhý názov sa zalomí, najviac na dva riadky
            bool twoLines = WrappedHeight(_sheet.Name, _title, _area.Width) > titleLine * 1.5f;
            float title = titleLine * (twoLines ? 2 : 1);
            float label = LineHeight(_label), value = LineHeight(_value);

            float y = Place(eyebrow + title + 8 + 10 + label + value);
            Text("KALKULÁCIA VÝROBKU", _eyebrow, _accent, new RectangleF(_area.Left, y, _area.Width, eyebrow));
            y += eyebrow;
            Text(_sheet.Name, _title, _text, new RectangleF(_area.Left, y, _area.Width, title + 2), wrap: true);
            y += title + 8;
            HorizontalLine(_rule, y);
            y += 10;

            var calculation = _sheet._calculation;
            (string Label, string Value)[] facts =
            [
                ("TYP VÝROBY", calculation.Mode == CalculationMode.Manual ? "Ručná výroba" : "Strojová výroba"),
                ("DATABÁZA", _sheet._database),
                ("DÁTUM", calculation.CalculatedAtUtc.ToLocalTime().ToString("d.M.yyyy H:mm")),
            ];
            float x = _area.Left;
            foreach (var fact in facts)
            {
                float width = Math.Max(Width(fact.Label, _label), Width(fact.Value, _value));
                width = Math.Min(width, _area.Right - x);
                Text(fact.Label, _label, _muted, new RectangleF(x, y, width, label));
                Text(fact.Value, _value, _text, new RectangleF(x, y + label, width, value));
                x += width + 30;
            }
        }

        private void Composition()
        {
            var rows = _sheet._calculation.Rows;
            float totalWeight = Columns.Sum(c => c.Weight);
            float[] widths = Columns.Select(c => c.Weight / totalWeight * _area.Width).ToArray();

            // Dlhá hlavička stĺpca sa zalomí, výška hlavičky sa prispôsobí najvyššej
            float headerHeight = LineHeight(_header) + 8;
            for (int i = 0; i < Columns.Length; i++)
            {
                float needed = WrappedHeight(Columns[i].Header, _header, widths[i] - 2 * CellPadding) + 6;
                headerHeight = Math.Max(headerHeight, needed);
            }
            float rowHeight = LineHeight(_cell) + 7;

            Section("Zloženie", headerHeight + rowHeight, $"počet riadkov: {rows.Count}");
            ColumnHeaders(widths, headerHeight);

            foreach (var row in rows)
            {
                if (_y + rowHeight > Bottom)
                {
                    Keep(rowHeight);
                    ColumnHeaders(widths, headerHeight); // na každej strane znova
                }

                float y = Place(rowHeight);
                float x = _area.Left;
                for (int i = 0; i < Columns.Length; i++)
                {
                    Text(Columns[i].Value(row), _cell, _text,
                        new RectangleF(x + CellPadding, y, widths[i] - 2 * CellPadding, rowHeight), Columns[i].Align);
                    x += widths[i];
                }
                HorizontalLine(_line, y + rowHeight);
            }

            if (rows.Count == 0)
            {
                float y = Place(rowHeight);
                Text("Výrobok nemá žiadne riadky zloženia.", _cell, _muted,
                    new RectangleF(_area.Left + CellPadding, y, _area.Width - 2 * CellPadding, rowHeight));
            }

            // Súčet stĺpca Náklad — z neho vychádzajú obe ceny
            float totalHeight = rowHeight + 3;
            float top = Place(totalHeight);
            float last = widths[^1];
            HorizontalLine(_strongLine, top);
            Text("Náklady spolu (UVN)", _cellBold, _text,
                new RectangleF(_area.Left, top, _area.Width - last - CellPadding, totalHeight), StringAlignment.Far);
            Text(Amount(_sheet._calculation.Summary.Uvn), _cellBold, _text,
                new RectangleF(_area.Right - last + CellPadding, top, last - 2 * CellPadding, totalHeight), StringAlignment.Far);
        }

        private void ColumnHeaders(float[] widths, float height)
        {
            float y = Place(height);
            if (!Drawing) return;

            _g.FillRectangle(_headerFill, _area.Left, y, _area.Width, height);
            float x = _area.Left;
            for (int i = 0; i < Columns.Length; i++)
            {
                using var format = Format(Columns[i].Align, wrap: true);
                format.LineAlignment = StringAlignment.Center;
                _g.DrawString(Columns[i].Header, _header, _text,
                    new RectangleF(x + CellPadding, y, widths[i] - 2 * CellPadding, height), format);
                x += widths[i];
            }
        }

        /// <summary>Karty s rozpisom cien vedľa seba, rovnako ako v detaile výrobku: položky a pod čiarou výsledok.</summary>
        private void Prices()
        {
            const float gap = 14;
            var prices = _sheet._prices;
            float lineHeight = LineHeight(_cell) + 5;
            float totalHeight = LineHeight(_total) + 12;
            float height = 8 + prices.Max(p => p.Lines.Count) * lineHeight + 6 + totalHeight;

            Section(prices.Count > 1 ? "Ceny výrobku" : "Cena výrobku", height);
            float y = Place(height);

            // Jedna karta (kalkulácia bez Ceny II) ostáva na polovicu šírky
            float width = (_area.Width - gap) / Math.Max(2, prices.Count);
            for (int i = 0; i < prices.Count; i++)
            {
                var card = new RectangleF(_area.Left + i * (width + gap), y, width, height);
                Box(card, _line);

                var inner = RectangleF.Inflate(card, -CardPadding, 0);
                float lineY = card.Top + 8;
                foreach (var line in prices[i].Lines)
                {
                    PriceLine(line, new RectangleF(inner.Left, lineY, inner.Width, lineHeight), _cell, _cell, _text);
                    lineY += lineHeight;
                }

                // Výsledná cena je vždy dole, aby boli karty zarovnané aj pri rôznom počte položiek
                float separator = card.Bottom - totalHeight;
                if (Drawing) _g.DrawLine(_line, inner.Left, separator, inner.Right, separator);
                PriceLine(prices[i].Total, new RectangleF(inner.Left, separator, inner.Width, totalHeight), _value, _total, _accent);
            }
        }

        /// <summary>Riadok rozpisu: popis vľavo, za ním tlmená poznámka (čím sa násobí), hodnota vpravo.</summary>
        private void PriceLine(PriceBreakdownPanel.Line line, RectangleF bounds, Font labelFont, Font valueFont, Brush valueBrush)
        {
            if (!Drawing) return;

            Text(line.Value, valueFont, valueBrush, bounds, StringAlignment.Far);
            float textWidth = bounds.Width - Width(line.Value, valueFont) - 6;
            Text(line.Label, labelFont, _text, new RectangleF(bounds.Left, bounds.Top, textWidth, bounds.Height));
            if (line.Note is null) return;

            float noteLeft = bounds.Left + Width(line.Label, labelFont) + 6;
            if (noteLeft < bounds.Left + textWidth)
                Text(line.Note, _cell, _muted, new RectangleF(noteLeft, bounds.Top, bounds.Left + textWidth - noteLeft, bounds.Height));
        }

        private void Coefficients()
        {
            var rows = _sheet._coefficients;
            if (rows.Count == 0) return;

            float label = LineHeight(_label), value = LineHeight(_value);
            float rowHeight = 7 + label + value + 7;
            float height = rows.Count * rowHeight;

            Section("Koeficienty výpočtu", height);
            var box = new RectangleF(_area.Left, Place(height), _area.Width, height);
            Box(box, _line);

            // Oba rady majú rovnako široké stĺpce, aby boli hodnoty pod sebou
            float width = box.Width / rows.Max(r => r.Count);
            for (int r = 0; r < rows.Count; r++)
            {
                float y = box.Top + r * rowHeight;
                if (r > 0 && Drawing) _g.DrawLine(_line, box.Left + CardPadding, y, box.Right - CardPadding, y);

                for (int i = 0; i < rows[r].Count; i++)
                {
                    float x = box.Left + i * width;
                    if (i > 0 && Drawing) _g.DrawLine(_line, x, y + 7, x, y + rowHeight - 7);
                    Text(rows[r][i].Label, _label, _muted, new RectangleF(x + CardPadding, y + 7, width - CardPadding - 4, label));
                    Text(rows[r][i].Value, _value, _text, new RectangleF(x + CardPadding, y + 7 + label, width - CardPadding - 4, value));
                }
            }
        }

        private void Warnings()
        {
            var warnings = _sheet._calculation.Warnings;
            if (warnings.Count == 0) return;

            float textWidth = _area.Width - 2 * CardPadding;
            const float spacing = 3;
            float[] heights = warnings.Select(w => WrappedHeight(w, _cell, textWidth)).ToArray();
            float height = 8 + heights.Sum() + spacing * (warnings.Count - 1) + 8;

            Section("Upozornenia", height);
            var box = new RectangleF(_area.Left, Place(height), _area.Width, height);
            Box(box, _warningLine, _warningFill);

            float y = box.Top + 8;
            for (int i = 0; i < warnings.Count; i++)
            {
                Text(warnings[i], _cell, _text, new RectangleF(box.Left + CardPadding, y, textWidth, heights[i] + 1), wrap: true);
                y += heights[i] + spacing;
            }
        }

        /// <summary>Päta na každej strane: čo sa tlačí a z ktorej databázy vľavo, číslo strany vpravo.</summary>
        private void Footer(int pages)
        {
            float height = LineHeight(_label);
            var bounds = new RectangleF(_area.Left, _area.Bottom - height, _area.Width, height);
            _g.DrawLine(_line, _area.Left, bounds.Top - 5, _area.Right, bounds.Top - 5);

            string page = $"Strana {_target} z {pages}";
            using var format = Format();
            string printed = _sheet._calculation.CalculatedAtUtc.ToLocalTime().ToString("d.M.yyyy H:mm");
            _g.DrawString($"{_sheet.Name} — {_sheet._database} — {printed}", _label, _muted,
                Roomy(new RectangleF(bounds.Left, bounds.Top, bounds.Width - Width(page, _label) - 10, height)), format);
            format.Alignment = StringAlignment.Far;
            _g.DrawString(page, _label, _muted, Roomy(bounds), format);
        }

        public void Dispose()
        {
            _g.Restore(_state);
            foreach (var font in new[] { _eyebrow, _title, _label, _value, _section, _header, _cell, _cellBold, _total })
                font.Dispose();
            foreach (var brush in new[] { _text, _muted, _accent, _headerFill, _warningFill })
                brush.Dispose();
            foreach (var pen in new[] { _line, _strongLine, _rule, _warningLine })
                pen.Dispose();
        }
    }
}
