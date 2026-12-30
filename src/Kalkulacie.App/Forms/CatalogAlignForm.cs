using Kalkulacie.Core.Sync;

namespace Kalkulacie.App.Forms;

/// <summary>
/// Jednorazové zosúladenie materiálov a réžií medzi databázami. Zobrazí sa po otvorení databázy,
/// keď sa jej číselníky líšia od ostatných — typicky pri prvom spustení verzie so spoločnými číselníkmi,
/// neskôr len keď do priečinka pribudne databáza s inými údajmi.
/// </summary>
public class CatalogAlignForm : AppForm
{
    private const string Missing = "chýba";

    /// <summary>Stĺpce pred stĺpcami databáz: typ a názov položky.</summary>
    private const int FixedColumns = 2;

    private readonly CatalogComparison _comparison;
    private readonly DataGridView _grid;
    private readonly ComboBox _winner = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 440 };

    private sealed record Choice(string Path, string Text)
    {
        public override string ToString() => Text;
    }

    public CatalogAlignForm(CatalogComparison comparison)
    {
        _comparison = comparison;

        Text = "Zosúladenie materiálov a réžií";
        ClientSize = new Size(980, 600);
        MinimumSize = new Size(760, 520);
        MinimizeBox = false;
        // Pri štarte ešte nie je hlavné okno: nemá sa podľa čoho centrovať ani ho nič nezastúpi na paneli úloh
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;

        var title = Paragraph("Materiály a réžie sú odteraz spoločné pre všetky databázy", bottom: 8);
        title.Font = new Font("Segoe UI Semibold", 11F);

        var info = Paragraph(
            "Vo všetkých databázach majú mať materiály a réžie rovnaký zoznam aj rovnaké ceny. Vaše databázy " +
            "doteraz vznikali a menili sa oddelene, preto sa v nich zatiaľ líšia — rozdiely sú v tabuľke nižšie.\n\n" +
            "Toto zosúladenie je jednorazové. Po ňom sa každá zmena materiálu alebo réžie zapíše do všetkých " +
            "databáz naraz a toto okno sa už nezobrazí. Znova sa ukáže len vtedy, keď do priečinka pribudne " +
            "databáza s inými údajmi (napríklad obnovená zo zálohy).", bottom: 12);

        var columns = new List<(string, string, int, string?)> { ("", "Typ", 45, null), ("", "Názov", 200, null) };
        columns.AddRange(comparison.DbPaths.Select(path => ("", SharedCatalog.NameOf(path), 70, (string?)null)));
        _grid = EditionControls.Grid(columns.ToArray());
        _grid.Margin = new Padding(3, 3, 3, 10);
        for (int i = FixedColumns; i < _grid.Columns.Count; i++)
            _grid.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

        foreach (var path in comparison.DbPaths)
        {
            var text = $"{SharedCatalog.NameOf(path)}   (naposledy zmenená {AppDb.ChangedAt(path):dd.MM.yyyy HH:mm})";
            if (string.Equals(path, AppDb.DbPath, StringComparison.OrdinalIgnoreCase))
                text += " — otvorená";
            _winner.Items.Add(new Choice(path, text));
        }
        // Predvolená je databáza, ktorá sa menila naposledy — jej ceny sú najskôr tie aktuálne
        _winner.SelectedIndex = comparison.DbPaths
            .Select((path, index) => (index, changed: AppDb.ChangedAt(path)))
            .MaxBy(x => x.changed).index;
        _winner.SelectedIndexChanged += (_, _) => HighlightWinner();

        var effect = Paragraph(
            "Kde sa ceny líšia, použijú sa všade ceny z vybranej databázy (v tabuľke zvýraznená). Položky, ktoré " +
            "v niektorej databáze chýbajú, sa do nej doplnia — nič sa nemaže. Ceny výrobkov v ostatných databázach " +
            "sa prepočítajú podľa nových cien; uložené zostavy sa nemenia. Pred zmenou sa každá databáza zálohuje. " +
            "Jednotlivé ceny potom upravíte v zozname materiálov a réžií ako doteraz.", bottom: 10);
        effect.ForeColor = Theme.TextMuted;

        // Zámerne nie AcceptButton — hromadná zmena cien sa nemá spustiť náhodným Enterom
        var align = Theme.Primary(EditionControls.Button("Zosúladiť", Align));
        var later = new Button { Text = "Teraz nie", AutoSize = true, DialogResult = DialogResult.Cancel };
        CancelButton = later;
        var buttons = EditionControls.Bar(later, align);
        buttons.FlowDirection = FlowDirection.RightToLeft;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(10) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int row = 0; row < layout.RowCount; row++)
            layout.RowStyles.Add(row == 3 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(info, 0, 1);
        layout.Controls.Add(Paragraph(Summary(), bottom: 4), 0, 2);
        layout.Controls.Add(_grid, 0, 3);
        layout.Controls.Add(EditionControls.Bar(
            new Label { Text = "Platia údaje z databázy:", AutoSize = true, Margin = new Padding(3, 7, 8, 0) }, _winner), 0, 4);
        layout.Controls.Add(effect, 0, 5);
        layout.Controls.Add(buttons, 0, 6);
        Controls.Add(layout);

        Load += (_, _) =>
        {
            FillGrid();
            HighlightWinner();
        };
    }

    /// <summary>Text na celú šírku okna, ktorý sa pri zmene šírky sám zalomí.</summary>
    private static Label Paragraph(string text, int bottom) =>
        new() { Text = text, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, bottom) };

    private string Summary()
    {
        int different = _comparison.Differences.Count(d => d.ValuesDiffer);
        int missing = _comparison.Differences.Count(d => d.MissingSomewhere);

        var text = $"Položky s rozdielnou cenou: {different}.   Položky, ktoré v niektorej databáze chýbajú: {missing}.";
        if (_comparison.Unreadable.Count > 0)
        {
            text += "   Nepodarilo sa prečítať: " +
                    string.Join(", ", _comparison.Unreadable.Select(f => SharedCatalog.NameOf(f.DbPath))) + ".";
        }
        return text;
    }

    private void FillGrid()
    {
        foreach (var difference in _comparison.Differences)
        {
            // Jednotku ukazuje len tam, kde sa medzi databázami líši — inak by len zavadzala
            var units = difference.Values.Where(v => v is not null)
                .Select(v => (v!.Unit ?? "").Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count();

            var cells = new List<object>
            {
                difference.Kind == CatalogKind.Material ? "Materiál" : "Réžia",
                difference.Name,
            };
            cells.AddRange(difference.Values.Select(v =>
                v is null ? Missing : units > 1 ? $"{v.Price:0.####} {v.Unit}".TrimEnd() : v.Price.ToString("0.####")));

            var row = _grid.Rows[_grid.Rows.Add(cells.ToArray())];
            for (int i = 0; i < difference.Values.Count; i++)
            {
                if (difference.Values[i] is null)
                    row.Cells[i + FixedColumns].Style.ForeColor = Theme.TextMuted;
            }
        }
    }

    private void HighlightWinner()
    {
        // Písmo buniek okno pri zväčšení samo neprepočíta — berie sa už zväčšené z Theme
        var winnerFont = Theme.ScaledFont("Segoe UI Semibold", 9F);
        for (int i = 0; i < _comparison.DbPaths.Count; i++)
            _grid.Columns[i + FixedColumns].DefaultCellStyle.Font = i == _winner.SelectedIndex ? winnerFont : null;
    }

    private void Align()
    {
        if (_winner.SelectedItem is not Choice winner) return;

        AlignResult result;
        Cursor = Cursors.WaitCursor;
        try
        {
            result = SharedCatalog.Align(_comparison, winner.Path);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Zosúladenie sa nepodarilo, nič sa nezmenilo:\n{ex.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        finally
        {
            Cursor = Cursors.Default;
        }

        var lines = result.Databases
            .Select(d => $"• {SharedCatalog.NameOf(d.DbPath)}: doplnené {d.Added}, zmenené {d.Updated}")
            .Concat(result.Failures.Select(f => $"• {SharedCatalog.NameOf(f.DbPath)}: nepodarilo sa — {f.Message}"));
        var summary = string.Join("\n", lines);

        if (result.Failures.Count == 0)
        {
            MessageBox.Show(this,
                $"Materiály a réžie sú zosúladené podľa databázy „{SharedCatalog.NameOf(winner.Path)}“.\n\n{summary}",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show(this,
                $"Zosúladenie sa nepodarilo vo všetkých databázach:\n\n{summary}\n\n" +
                "Rozdiely sa znova ponúknu pri najbližšom otvorení databázy.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
