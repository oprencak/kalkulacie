using System.Drawing.Printing;
using System.Globalization;
using System.Text;
using Kalkulacie.Core;
using Kalkulacie.Core.Calculations;
using Kalkulacie.Core.Entities;
using Kalkulacie.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace Kalkulacie.App.Forms;

public partial class PriceListForm : AppForm
{
    private const string ManualLabel = "Ručné";
    private const string AutomaticLabel = "Automat";

    private sealed record PriceListEntry(PriceListRow Row, IReadOnlyList<string> Warnings, DateTime? CalculatedAt = null);

    private readonly KalkulacieDbContext? _db;
    private readonly CalculationEdition? _edition;
    private List<PriceListEntry> _allRows = [];
    /// <summary>Riadky po filtri typu a hľadaní — to, čo je v gride, sa aj tlačí a exportuje.</summary>
    private List<PriceListEntry> _rows = [];

    /// <summary>
    /// Stĺpec výstupu. <c>Key</c> sa ukladá v <see cref="CalculationEdition.HiddenColumns"/> — nemeniť.
    /// <c>Header</c> je zároveň názov stĺpca v gride (vlastnosť <see cref="PriceListRow"/>), ak ho neurčuje
    /// <c>Property</c> — hlavička s medzerou nemôže byť názvom vlastnosti.
    /// <c>CsvOnly</c> = stĺpec je len v CSV, nie v tabuľke, náhľade a tlači.
    /// </summary>
    private sealed record Column(string Key, string Header, float Weight, StringAlignment Align,
        Func<PriceListEntry, string, string> Value, bool CsvOnly = false, string? Property = null)
    {
        public string GridColumn => Property ?? Header;
    }

    private const string NameKey = "name";

    private readonly List<Column> _columns =
    [
        new(NameKey,    "Výrobok",  3.5f, StringAlignment.Near, (e, _) => e.Row.Výrobok),
        new("type",     "Typ",      0.8f, StringAlignment.Near, (e, _) => e.Row.Typ),
        new("material", "Materiál", 1.0f, StringAlignment.Far,  (e, f) => e.Row.Materiál.ToString(f)),
        new("labor",    "Práca",    1.0f, StringAlignment.Far,  (e, f) => e.Row.Práca.ToString(f)),
        new("uvn",      "UVN",      1.0f, StringAlignment.Far,  (e, f) => e.Row.UVN.ToString(f)),
        new("price",    "Cena",     1.0f, StringAlignment.Far,  (e, f) => e.Row.Cena.ToString(f)),
        // Cena II a jej rozpis — prázdne pri kalkulácii uloženej skôr, než Cena II pribudla
        new("labor2",    "Práca II",           1.0f, StringAlignment.Far, (e, f) => e.Row.PrácaII?.ToString(f) ?? "",
            Property: nameof(PriceListRow.PrácaII)),
        new("uvn2",      "UVN II",             1.0f, StringAlignment.Far, (e, f) => e.Row.UVNII?.ToString(f) ?? "",
            Property: nameof(PriceListRow.UVNII)),
        new("transport", "Doprava",            1.0f, StringAlignment.Far, (e, f) => e.Row.Doprava?.ToString(f) ?? ""),
        new("cash",      "Platba v hotovosti", 1.4f, StringAlignment.Far, (e, f) => e.Row.PlatbaVHotovosti?.ToString(f) ?? "",
            Property: nameof(PriceListRow.PlatbaVHotovosti)),
        new("price2",    "Cena II",            1.0f, StringAlignment.Far, (e, f) => e.Row.CenaII?.ToString(f) ?? "",
            Property: nameof(PriceListRow.CenaII)),
    ];

    /// <summary>Od tejto súhrnnej šírky stĺpcov sa tlač predvolí na šírku — na výšku by sa čísla nezmestili.</summary>
    private const float LandscapeWeight = 10.5f;

    /// <summary>Papier a okraj náhľadu v stotinách palca (jednotka tlače): A4 a predvolený okraj tlače 1 palec.</summary>
    private static readonly Size PreviewPaper = new(827, 1169);
    private const int PreviewMargin = 100;
    private const float TitleGap = 8;

    private sealed class PrintFonts : IDisposable
    {
        public Font Title { get; } = new("Segoe UI", 12F, FontStyle.Bold);
        public Font Header { get; } = new("Segoe UI", 8F, FontStyle.Bold);
        public Font Row { get; } = new("Segoe UI", 8F);

        public void Dispose()
        {
            Title.Dispose();
            Header.Dispose();
            Row.Dispose();
        }
    }

    /// <summary>
    /// Rozmery strany v stotinách palca. Počíta ich <see cref="MeasurePage"/> pre tlač aj pre náhľad,
    /// aby náhľad delil riadky na strany rovnako ako tlač.
    /// </summary>
    private sealed record PageLayout(float[] ColumnWidths, float TitleHeight, float HeaderHeight, float RowHeight,
        float FooterHeight, int FirstPageRows, int NextPageRows)
    {
        public int RowsOnPage(int page) => page == 1 ? FirstPageRows : NextPageRows;

        public int PageCount(int rows) =>
            rows <= FirstPageRows ? 1 : 1 + (rows - FirstPageRows + NextPageRows - 1) / NextPageRows;
    }

    /// <summary>Kľúče vypnutých stĺpcov; pri uloženej zostave sa pamätajú v DB, v cenníku len do zatvorenia okna.</summary>
    private readonly HashSet<string> _hidden = [];

    private int _printRowIndex;
    private int _printPageNumber;
    private DateTime _printTime;

    public PriceListForm() : this(null) { }

    internal PriceListForm(CalculationEdition? edition)
    {
        InitializeComponent();
        _edition = edition;
        if (edition is null)
        {
            _db = AppDb.CreateContext();
        }
        else
        {
            Text = Title;
            btnRefresh.Visible = false;
            int offset = btnPreview.Left - btnRefresh.Left;
            btnPreview.Left -= offset;
            btnPrint.Left -= offset;
            btnExport.Left -= offset;
            btnColumns.Left -= offset;

            _columns.Add(new("edition", "Zostava", 0, StringAlignment.Near, (_, _) => edition.Name, CsvOnly: true));
            _columns.Add(new("editionDate", "Dátum zostavy", 0, StringAlignment.Near, (_, _) => EditionDate, CsvOnly: true));
            _columns.Add(new("calculatedAt", "Dátum výpočtu", 0, StringAlignment.Near,
                (e, _) => $"{e.CalculatedAt:d.M.yyyy HH:mm}", CsvOnly: true));
            _hidden.UnionWith(edition.HiddenColumns.Split(',', StringSplitOptions.RemoveEmptyEntries));
            _hidden.Remove(NameKey);
        }
        Load += OnLoad;
    }

    private void OnLoad(object? sender, EventArgs e)
    {
        RefreshGrid();
        // Zostava je vždy pre jeden typ výroby, predvolene ručnú; ak v nej nie je, nech okno nezačína prázdne
        if (_rows.Count == 0 && _allRows.Count > 0)
            rdAutomatic.Checked = true;
    }

    private string NumberFormat => $"N{(int)numDecimals.Value}";
    /// <summary>Nadpis tlače a náhľadu (titulok okna je „Tlačové zostavy“, resp. názov uloženej zostavy).</summary>
    private string Title => _edition is null ? "Cenník" : _edition.Name;
    private string EditionDate => _edition?.Date.ToString("d.M.yyyy") ?? "";
    private string OutputContext => _edition is null ? AppDb.DbName : $"{AppDb.DbName} — dátum zostavy {EditionDate}";

    private string FilterLabel => rdManual.Checked ? "ručná výroba" : "strojová výroba";

    private void RefreshGrid()
    {
        if (_edition is not null)
        {
            _allRows = _edition.Products.OrderBy(p => p.Calculation.Mode)
                .ThenBy(p => p.ProductName, StringComparer.CurrentCultureIgnoreCase)
                .Select(p => CreateEntry(p.ProductName, p.Calculation.Mode, p.Calculation.Summary,
                    p.Calculation.Warnings, p.Calculation.CalculatedAtUtc.ToLocalTime()))
                .ToList();
        }
        else if (_db is not null)
        {
            _db.ChangeTracker.Clear();
            var settings = _db.GetPricingSettings();
            _allRows = _db.Products
                .Include(p => p.CompositionRows).ThenInclude(r => r.Material)
                .Include(p => p.CompositionRows).ThenInclude(r => r.Operation)
                .AsEnumerable().OrderBy(p => p.Mode)
                .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(p => CreateEntry(p.Name, p.Mode, PriceCalculator.Calculate(p, settings), PriceWarnings.ForProduct(p)))
                .ToList();
        }

        ApplyFilter();
    }

    private static PriceListEntry CreateEntry(string name, CalculationMode mode, PriceSummary summary,
        IEnumerable<string> warnings, DateTime? calculatedAt = null)
    {
        var type = mode == CalculationMode.Manual ? ManualLabel : AutomaticLabel;
        var two = summary.PriceII;
        var row = new PriceListRow(name, type, summary.MaterialTotal, summary.OperationTotal, summary.Uvn, summary.BasePrice,
            two?.Labor, two?.Uvn, two?.Transport, two?.CashPayment, two?.Price);
        return new PriceListEntry(row, warnings.Select(w => $"{name} ({type}) · {w}").ToArray(), calculatedAt);
    }

    private void ApplyFilter()
    {
        var term = txtSearch.Text.Trim();
        var type = rdManual.Checked ? ManualLabel : AutomaticLabel;
        _rows = _allRows
            .Where(r => r.Row.Typ == type)
            .Where(r => TextSearch.Matches(r.Row.Výrobok, term))
            .ToList();

        grid.DataSource = _rows.Select(r => r.Row).ToList();
        lblCount.Text = $"Počet: {_rows.Count}";
        ApplyFormat();
    }

    private void ApplyFormat()
    {
        if (grid.Columns.Count == 0) return;

        foreach (var column in _columns.Where(c => !c.CsvOnly))
        {
            var gridColumn = grid.Columns[column.GridColumn]!;
            gridColumn.HeaderText = column.Header;
            gridColumn.Visible = !_hidden.Contains(column.Key);
            gridColumn.FillWeight = column.Weight * 100; // rovnaký pomer šírok ako v tlači
            if (column.Align == StringAlignment.Far)
            {
                gridColumn.DefaultCellStyle.Format = NumberFormat;
                gridColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }
        grid.Invalidate();
    }

    /// <summary>Zapnuté stĺpce pre tabuľku, náhľad a tlač; s <paramref name="csv"/> aj stĺpce, ktoré sú len v CSV.</summary>
    private List<Column> OutputColumns(bool csv = false) =>
        _columns.Where(c => !_hidden.Contains(c.Key) && (csv || !c.CsvOnly)).ToList();

    private void btnColumns_Click(object sender, EventArgs e)
    {
        var menu = new ContextMenuStrip { ShowCheckMargin = true, ShowImageMargin = false };
        menu.Font = Theme.Zoomed(menu.Font); // ponuka nie je súčasťou okna — AppForm ju nezväčší
        foreach (var column in _columns.Where(c => c.Key != NameKey))
        {
            var item = new ToolStripMenuItem(column.CsvOnly ? $"{column.Header} (len v CSV)" : column.Header)
            {
                Checked = !_hidden.Contains(column.Key), CheckOnClick = true,
            };
            item.CheckedChanged += (_, _) => SetColumnVisible(column, item.Checked);
            menu.Items.Add(item);
        }
        // Ponuka ostáva otvorená, aby sa dalo zaškrtnúť viac stĺpcov naraz.
        menu.Closing += (_, args) => args.Cancel = args.CloseReason == ToolStripDropDownCloseReason.ItemClicked;
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(btnColumns, new Point(0, -menu.GetPreferredSize(Size.Empty).Height));
    }

    private void SetColumnVisible(Column column, bool visible)
    {
        if (visible) _hidden.Remove(column.Key);
        else _hidden.Add(column.Key);
        ApplyFormat();

        if (_edition is null) return;
        _edition.HiddenColumns = string.Join(",", _columns.Select(c => c.Key).Where(_hidden.Contains));
        CalculationEditions.SaveHiddenColumns(_edition);
    }

    private void rdFilter_CheckedChanged(object sender, EventArgs e)
    {
        if (((RadioButton)sender).Checked)
            ApplyFilter();
    }

    private void txtSearch_TextChanged(object sender, EventArgs e) => ApplyFilter();

    private void numDecimals_ValueChanged(object sender, EventArgs e) => ApplyFormat();

    private void btnRefresh_Click(object sender, EventArgs e) => RefreshGrid();

    private void btnPreview_Click(object sender, EventArgs e)
    {
        var path = Path.Combine(Path.GetTempPath(), _edition is null ? "kalkulacie_cennik.html" : $"kalkulacie_zostava_{_edition.Id}.html");
        File.WriteAllText(path, GenerateHtml(), Encoding.UTF8);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
    }

    private void btnPrint_Click(object sender, EventArgs e)
    {
        using var doc = new PrintDocument { DocumentName = Title };
        // Veľa stĺpcov = papier na šírku; v dialógu tlače sa to dá zmeniť
        doc.DefaultPageSettings.Landscape = IsLandscape(OutputColumns());
        doc.BeginPrint += (_, _) =>
        {
            _printRowIndex = 0;
            _printPageNumber = 0;
            _printTime = DateTime.Now;
        };
        doc.PrintPage += OnPrintPage;

        using var dlg = new PrintDialog { Document = doc, UseEXDialog = false };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        doc.Print();
    }

    private void btnExport_Click(object sender, EventArgs e)
    {
        if (!ConfirmExport()) return;

        using var dlg = new SaveFileDialog
        {
            Title = "Export cenníka",
            Filter = "CSV pre Excel (*.csv)|*.csv",
            FileName = _edition is null ? $"cennik_{DateTime.Now:yyyy-MM-dd}.csv" : $"zostava_{_edition.Date:yyyy-MM-dd}.csv",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            File.WriteAllLines(dlg.FileName, CsvLines(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Súbor sa nepodarilo uložiť:\n{ex.Message}", "Chyba",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private IEnumerable<string> CsvLines()
    {
        // Bez oddeľovača tisícov, aby Excel hodnoty čítal ako čísla.
        var format = _edition is null ? $"F{(int)numDecimals.Value}" : EditionControls.DecimalFormat;
        var columns = OutputColumns(csv: true);
        yield return string.Join(";", columns.Select(c => CsvField(c.Header)));

        foreach (var entry in _rows)
            yield return string.Join(";", columns.Select(c => CsvField(c.Value(entry, format))));
    }

    private bool ConfirmExport()
    {
        var warnings = _rows.SelectMany(r => r.Warnings).ToArray();
        if (warnings.Length == 0) return true;

        using var dlg = new AppForm
        {
            Text = "Kontrola kalkulácií pred exportom",
            StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false,
            MinimizeBox = false,
            ClientSize = new Size(760, 330),
            MinimumSize = new Size(520, 260),
        };
        var label = new Label
        {
            Text = $"Počet upozornení vo vybranom cenníku: {warnings.Length}",
            Location = new Point(12, 12), AutoSize = true,
        };
        var list = new ListBox
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Location = new Point(12, 38), Size = new Size(736, 236),
            IntegralHeight = false, HorizontalScrollbar = true,
        };
        list.Items.AddRange(warnings);
        var proceed = new Button
        {
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            Text = "Pokračovať v exporte", Location = new Point(474, 286), Size = new Size(150, 32),
            DialogResult = DialogResult.OK,
        };
        var cancel = new Button
        {
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            Text = "Zrušiť export", Location = new Point(632, 286), Size = new Size(116, 32),
            DialogResult = DialogResult.Cancel,
        };
        dlg.AcceptButton = cancel;
        dlg.CancelButton = cancel;
        dlg.Controls.AddRange([label, list, proceed, cancel]);
        dlg.ActiveControl = cancel;
        return dlg.ShowDialog(this) == DialogResult.OK;
    }

    private static string CsvField(string value) =>
        value.IndexOfAny([';', '"', '\r', '\n']) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;

    private static bool IsLandscape(List<Column> columns) => columns.Sum(c => c.Weight) > LandscapeWeight;

    private string FooterText(DateTime time) => $"{OutputContext} — {FilterLabel} — {time:d.M.yyyy H:mm}";

    /// <summary>Rozloženie strany s tlačovou plochou <paramref name="area"/>; <paramref name="g"/> meria v stotinách palca.</summary>
    private PageLayout MeasurePage(Graphics g, SizeF area, List<Column> columns, PrintFonts fonts)
    {
        float totalWeight = columns.Sum(c => c.Weight);
        float[] widths = columns.Select(c => c.Weight / totalWeight * area.Width).ToArray();

        // Nadpis najviac na dva riadky
        float title = Math.Min(g.MeasureString(Title, fonts.Title, (int)area.Width).Height, fonts.Title.GetHeight(g) * 2);

        // Dlhý názov stĺpca sa zalomí, výška hlavičky sa prispôsobí najvyššiemu
        float header = fonts.Header.GetHeight(g) + 4;
        for (int i = 0; i < columns.Count; i++)
            header = Math.Max(header, g.MeasureString(columns[i].Header, fonts.Header, (int)widths[i] - 4).Height + 4);

        float row = fonts.Row.GetHeight(g) + 3;
        float footer = fonts.Row.GetHeight(g) + 6;
        float rowsHeight = area.Height - footer - header;
        // Aspoň jeden riadok na stranu, inak by tlač na maličký papier nikdy neskončila
        int nextRows = Math.Max(1, (int)(rowsHeight / row));
        int firstRows = Math.Max(1, (int)((rowsHeight - title - TitleGap) / row));
        return new PageLayout(widths, title, header, row, footer, firstRows, nextRows);
    }

    /// <summary>
    /// Náhľad rozdelený na strany A4 rovnako ako tlač (rovnaké písmo, okraje a výšky riadkov), orientácia podľa
    /// počtu stĺpcov. Z prehliadača sa dá aj vytlačiť — každý hárok je jedna strana.
    /// </summary>
    private string GenerateHtml()
    {
        var columns = OutputColumns();
        bool landscape = IsLandscape(columns);
        var paper = landscape ? new Size(PreviewPaper.Height, PreviewPaper.Width) : PreviewPaper;
        var area = new SizeF(paper.Width - 2 * PreviewMargin, paper.Height - 2 * PreviewMargin);

        // Bitmapa so 100 bodmi na palec = meranie v stotinách palca, rovnako ako pri tlači
        using var fonts = new PrintFonts();
        using var bitmap = new Bitmap(1, 1);
        bitmap.SetResolution(100, 100);
        using var g = Graphics.FromImage(bitmap);
        var layout = MeasurePage(g, area, columns, fonts);
        int pageCount = layout.PageCount(_rows.Count);
        float rowFontHeight = fonts.Row.GetHeight(g);

        static string In(float hundredths) => (hundredths / 100).ToString("0.####", CultureInfo.InvariantCulture) + "in";

        var sb = new StringBuilder();
        sb.AppendLine($"<!DOCTYPE html><html><head><meta charset='utf-8'><title>{Encode(Title)}</title>");
        sb.AppendLine($$"""
            <style>
            @page{size:A4 {{(landscape ? "landscape" : "portrait")}};margin:0}
            *{box-sizing:border-box}
            body{margin:0;background:#70757d;font:8pt 'Segoe UI',Arial,sans-serif;color:#000}
            .bar{position:sticky;top:0;z-index:1;padding:8px 16px;background:#2b2f36;color:#fff;font-size:10pt}
            .sheet{position:relative;width:{{In(paper.Width)}};height:{{In(paper.Height)}};margin:16px auto;padding:{{In(PreviewMargin)}};background:#fff;box-shadow:0 2px 8px rgba(0,0,0,.45);overflow:hidden;page-break-after:always}
            .sheet:last-child{page-break-after:auto}
            h1{margin:0 0 {{In(TitleGap)}};height:{{In(layout.TitleHeight)}};overflow:hidden;font-size:12pt;line-height:{{In(fonts.Title.GetHeight(g))}};}
            table{width:{{In(area.Width)}};table-layout:fixed;border-collapse:separate;border-spacing:0}
            th,td{padding:0 .02in;overflow:hidden;text-align:left}
            th{height:{{In(layout.HeaderHeight)}};background:#d3d3d3}
            td{height:{{In(layout.RowHeight)}};border-bottom:1px solid #d3d3d3;white-space:nowrap;text-overflow:ellipsis}
            th.r,td.r{text-align:right}
            .foot{position:absolute;left:{{In(PreviewMargin)}};top:{{In(PreviewMargin + area.Height - rowFontHeight)}};width:{{In(area.Width)}};display:flex;justify-content:space-between;gap:.2in;color:#808080;white-space:nowrap;line-height:{{In(rowFontHeight)}};}
            @media print{body{background:none}.bar{display:none}.sheet{margin:0;width:auto;height:{{In(paper.Height - 5)}};box-shadow:none} }
            </style></head><body>
            """);
        sb.AppendLine($"<div class='bar'>Náhľad tlače — {Encode(Title)} · počet strán: {pageCount} · " +
            $"počet výrobkov: {_rows.Count} · A4 na {(landscape ? "šírku" : "výšku")}</div>");

        string tableHead = "<table><colgroup>" +
            string.Concat(layout.ColumnWidths.Select(w => $"<col style='width:{In(w)}'>")) +
            "</colgroup><thead><tr>" +
            string.Concat(columns.Select(c => $"<th{(c.Align == StringAlignment.Far ? " class='r'" : "")}>{Encode(c.Header)}</th>")) +
            "</tr></thead><tbody>";
        string footer = Encode(FooterText(DateTime.Now));
        string numberFormat = NumberFormat;

        int index = 0;
        for (int page = 1; page <= pageCount; page++)
        {
            sb.AppendLine("<div class='sheet'>");
            if (page == 1)
                sb.AppendLine($"<h1>{Encode(Title)}</h1>");
            sb.AppendLine(tableHead);

            int end = Math.Min(_rows.Count, index + layout.RowsOnPage(page));
            for (; index < end; index++)
            {
                sb.Append("<tr>");
                foreach (var c in columns)
                    sb.Append(c.Align == StringAlignment.Far
                        ? $"<td class='r'>{c.Value(_rows[index], numberFormat)}</td>"
                        : $"<td>{Encode(c.Value(_rows[index], numberFormat))}</td>");
                sb.AppendLine("</tr>");
            }

            sb.AppendLine("</tbody></table>");
            sb.AppendLine($"<div class='foot'><span>{footer}</span><span>Strana {page} z {pageCount}</span></div>");
            sb.AppendLine("</div>");
        }

        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    private static string Encode(string s) => System.Net.WebUtility.HtmlEncode(s);

    private void OnPrintPage(object sender, PrintPageEventArgs e)
    {
        var g = e.Graphics!;
        var bounds = e.MarginBounds;
        _printPageNumber++;

        var columns = OutputColumns();
        using var fonts = new PrintFonts();
        var layout = MeasurePage(g, bounds.Size, columns, fonts);
        float[] colWidths = layout.ColumnWidths;
        using var rightAligned = new StringFormat { Alignment = StringAlignment.Far };

        // Päta na každej strane: dátum tlače vľavo, číslo strany vpravo
        float footerY = bounds.Bottom - fonts.Row.GetHeight(g);
        g.DrawString(FooterText(_printTime), fonts.Row, Brushes.Gray, bounds.Left, footerY);
        g.DrawString($"Strana {_printPageNumber} z {layout.PageCount(_rows.Count)}", fonts.Row, Brushes.Gray,
            new RectangleF(bounds.Left, footerY, bounds.Width, layout.FooterHeight), rightAligned);

        float y = bounds.Top;

        // Nadpis len na prvej strane
        if (_printPageNumber == 1)
        {
            using var titleFormat = new StringFormat { Trimming = StringTrimming.EllipsisCharacter };
            g.DrawString(Title, fonts.Title, Brushes.Black,
                new RectangleF(bounds.Left, y, bounds.Width, layout.TitleHeight), titleFormat);
            y += layout.TitleHeight + TitleGap;
        }

        // Hlavička stĺpcov
        float rowH = layout.HeaderHeight;
        float x = bounds.Left;
        for (int i = 0; i < columns.Count; i++)
        {
            using var fmt = new StringFormat { Alignment = columns[i].Align, LineAlignment = StringAlignment.Center };
            g.FillRectangle(Brushes.LightGray, x, y, colWidths[i], rowH);
            g.DrawString(columns[i].Header, fonts.Header, Brushes.Black, new RectangleF(x + 2, y, colWidths[i] - 4, rowH), fmt);
            x += colWidths[i];
        }
        y += rowH;

        // Riadky dát — toľko, koľko sa ich na stranu zmestí
        rowH = layout.RowHeight;
        string numberFormat = NumberFormat;
        int end = Math.Min(_rows.Count, _printRowIndex + layout.RowsOnPage(_printPageNumber));

        for (; _printRowIndex < end; _printRowIndex++)
        {
            var entry = _rows[_printRowIndex];

            x = bounds.Left;
            for (int i = 0; i < columns.Count; i++)
            {
                using var fmt = new StringFormat
                {
                    Alignment = columns[i].Align,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap,
                };
                var rect = new RectangleF(x + 2, y, colWidths[i] - 4, rowH);
                g.DrawString(columns[i].Value(entry, numberFormat), fonts.Row, Brushes.Black, rect, fmt);
                x += colWidths[i];
            }

            // Oddeľovacia čiara
            g.DrawLine(Pens.LightGray, bounds.Left, y + rowH, bounds.Right, y + rowH);
            y += rowH;
        }

        e.HasMorePages = _printRowIndex < _rows.Count;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _db?.Dispose();
        base.OnFormClosed(e);
    }
}
