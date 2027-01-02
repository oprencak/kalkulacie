using Kalkulacie.Core.Enums;
using Kalkulacie.Core.Sync;

namespace Kalkulacie.App.Forms;

/// <summary>
/// Potvrdenie vymazania materiálu alebo réžie, ktorá sa používa: vypíše databázy a výrobky, z ktorých zloženia
/// sa vymazaním odstráni. Nepoužitú položku potvrdzuje obyčajná otázka (<see cref="Confirm"/>).
/// </summary>
public class DeleteItemForm : AppForm
{
    /// <summary>
    /// Opýta sa, či položku vymazať. Ak sa používa, ukáže, kde všade — vymazanie ju odstráni aj odtiaľ.
    /// </summary>
    internal static bool Confirm(IWin32Window owner, CatalogKind kind, string name, ItemUsage usage)
    {
        bool material = kind == CatalogKind.Material;
        if (usage.Databases.Count > 0)
        {
            using var form = new DeleteItemForm(material, name, usage);
            return form.ShowDialog(owner) == DialogResult.OK;
        }

        var question = $"Vymazať {(material ? "materiál" : "réžiu")} '{name}'?";
        if (usage.Unreadable.Count > 0)
            question += "\n\n" + UnreadableNote(usage);
        return MessageBox.Show(owner, question, "Potvrdiť vymazanie",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    private DeleteItemForm(bool material, string name, ItemUsage usage)
    {
        Text = $"Vymazanie — {name}";
        ClientSize = new Size(760, 440);
        MinimumSize = new Size(560, 340);
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var title = Paragraph((material ? "Materiál" : "Réžia") + $" '{name}' sa používa vo výrobkoch", bottom: 8);
        title.Font = new Font("Segoe UI Semibold", 11F);

        // Jediná databáza (alebo testovacia, ktorá nič nezdieľa) — stĺpec by opakoval to isté
        bool showDatabase = usage.Databases.Count > 1 || SharedCatalog.Others().Count > 0;

        var info = Paragraph(
            (material ? "Ak ho vymažete, odstráni" : "Ak ju vymažete, odstráni") +
            " sa aj zo zloženia výrobkov v tabuľke" + (showDatabase ? " — vo všetkých uvedených databázach. " : ". ") +
            "Ceny týchto výrobkov sa potom počítajú bez " + (material ? "neho." : "nej."), bottom: 10);

        var grid = EditionControls.Grid(
            ("", "Databáza", 90, null), ("", "Výrobok", 240, null), ("", "Typ", 50, null),
            ("", "Riadkov", 40, "0"));
        grid.Margin = new Padding(3, 3, 3, 8);
        grid.Columns[0].Visible = showDatabase;

        var summary = Paragraph(Summary(usage), bottom: 4);

        var note = Paragraph("Vrátiť späť sa to dá len obnovou databázy zo zálohy. Uložené zostavy sa nemenia.", bottom: 10);
        note.ForeColor = Theme.TextMuted;

        // Zámerne nie AcceptButton — mazanie zo zloženia výrobkov sa nemá spustiť náhodným Enterom
        var delete = Theme.Primary(EditionControls.Button("Vymazať aj zo zloženia výrobkov", () =>
        {
            DialogResult = DialogResult.OK;
            Close();
        }));
        var cancel = new Button { Text = "Zrušiť", AutoSize = true, DialogResult = DialogResult.Cancel };
        CancelButton = cancel;
        var buttons = EditionControls.Bar(cancel, delete);
        buttons.FlowDirection = FlowDirection.RightToLeft;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(10) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int row = 0; row < layout.RowCount; row++)
            layout.RowStyles.Add(row == 2 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(info, 0, 1);
        layout.Controls.Add(grid, 0, 2);
        layout.Controls.Add(summary, 0, 3);
        layout.Controls.Add(note, 0, 4);
        layout.Controls.Add(buttons, 0, 5);
        Controls.Add(layout);

        Load += (_, _) =>
        {
            foreach (var database in usage.Databases)
            {
                var databaseName = SharedCatalog.NameOf(database.DbPath);
                if (string.Equals(database.DbPath, AppDb.DbPath, StringComparison.OrdinalIgnoreCase))
                    databaseName += " (otvorená)";

                foreach (var product in database.Products)
                {
                    grid.Rows.Add(databaseName, product.Product,
                        product.Mode == CalculationMode.Manual ? "Ručné" : "Automat", product.Rows);
                }
            }
            ActiveControl = cancel;
        };
    }

    /// <summary>Text na celú šírku okna, ktorý sa pri zmene šírky sám zalomí.</summary>
    private static Label Paragraph(string text, int bottom) =>
        new() { Text = text, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, bottom) };

    private static string Summary(ItemUsage usage)
    {
        var text = $"Počet výrobkov: {usage.Databases.Sum(d => d.Products.Count)}";
        if (usage.Databases.Count > 1)
            text += $"   Počet databáz: {usage.Databases.Count}";
        if (usage.Unreadable.Count > 0)
            text += "\n" + UnreadableNote(usage);
        return text;
    }

    private static string UnreadableNote(ItemUsage usage) =>
        "Nepodarilo sa prečítať: " + string.Join(", ", usage.Unreadable.Select(f => SharedCatalog.NameOf(f.DbPath))) +
        " — či sa položka používa aj tam, nie je známe. Ak áno, odstráni sa aj z tamojších výrobkov.";
}
