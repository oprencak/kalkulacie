using Kalkulacie.Core;
using Kalkulacie.Core.Entities;
using Kalkulacie.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace Kalkulacie.App.Forms;

public partial class ProductsForm : AppForm
{
    private readonly KalkulacieDbContext _db;
    private BindingSource _bindingSource = new();

    public ProductsForm(CalculationMode? initialFilter = null)
    {
        InitializeComponent();
        Theme.Primary(btnAdd);
        _db = AppDb.CreateContext();
        Load += (_, _) =>
        {
            if (initialFilter == CalculationMode.Manual) rdManual.Checked = true;
            else if (initialFilter == CalculationMode.Automatic) rdAutomatic.Checked = true;
            OnLoad(null, EventArgs.Empty);
        };
    }

    private void OnLoad(object? sender, EventArgs e)
    {
        RefreshList();
        if (grid.DataSource == null) grid.DataSource = _bindingSource;

        grid.Columns["Id"]!.Visible = false;
        grid.Columns["CompositionRows"]!.Visible = false;
        grid.Columns["Name"]!.HeaderText = "Názov";
        grid.Columns["Mode"]!.HeaderText = "Typ";
    }

    /// <summary>Znovu načíta výrobky podľa filtra typu a hľadania; ponechá (alebo nastaví) vybraný výrobok.</summary>
    private void RefreshList(int? selectId = null)
    {
        selectId ??= (_bindingSource.Current as Product)?.Id;

        _db.ChangeTracker.Clear();
        _db.Products.Load();

        var term = txtSearch.Text.Trim();
        var filtered = _db.Products.Local
            .Where(p => !rdManual.Checked || p.Mode == CalculationMode.Manual)
            .Where(p => !rdAutomatic.Checked || p.Mode == CalculationMode.Automatic)
            .Where(p => TextSearch.Matches(p.Name, term))
            .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        _bindingSource.DataSource = filtered;

        var index = filtered.FindIndex(p => p.Id == selectId);
        if (index >= 0) _bindingSource.Position = index;
    }

    private void txtSearch_TextChanged(object sender, EventArgs e) => RefreshList();

    private void rdFilter_CheckedChanged(object sender, EventArgs e)
    {
        if (((RadioButton)sender).Checked)
            RefreshList();
    }

    private void btnAdd_Click(object sender, EventArgs e)
    {
        // Typ sa po vytvorení už zmeniť nedá: berie sa z filtra, pri „Všetky“ sa naň okno opýta
        var mode = rdManual.Checked ? CalculationMode.Manual
            : rdAutomatic.Checked ? CalculationMode.Automatic
            : AskMode();
        if (mode is null) return;

        var product = new Product { Name = "Nový výrobok", Mode = mode.Value };
        _db.Products.Add(product);
        _db.SaveChanges();
        OpenDetail(product.Id);
    }

    /// <summary>Otázka na typ nového výrobku; null = zrušené.</summary>
    private CalculationMode? AskMode()
    {
        using var dlg = new AppForm
        {
            Text = "Nový výrobok",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ShowInTaskbar = false,
            MinimizeBox = false,
            MaximizeBox = false,
            ClientSize = new Size(392, 104),
        };
        var label = new Label
        {
            Text = "Typ výroby nového výrobku (neskôr sa už nedá zmeniť):",
            Location = new Point(12, 16), AutoSize = true,
        };
        var manual = new Button
        {
            Text = "Ručná výroba", Location = new Point(12, 56), Size = new Size(124, 32), DialogResult = DialogResult.Yes,
        };
        var automatic = new Button
        {
            Text = "Strojová výroba", Location = new Point(142, 56), Size = new Size(124, 32), DialogResult = DialogResult.No,
        };
        var cancel = new Button
        {
            Text = "Zrušiť", Location = new Point(284, 56), Size = new Size(96, 32), DialogResult = DialogResult.Cancel,
        };
        dlg.CancelButton = cancel;
        dlg.Controls.AddRange([label, manual, automatic, cancel]);
        return dlg.ShowDialog(this) switch
        {
            DialogResult.Yes => CalculationMode.Manual,
            DialogResult.No => CalculationMode.Automatic,
            _ => null,
        };
    }

    private void btnDetail_Click(object sender, EventArgs e)
    {
        if (_bindingSource.Current is not Product product) return;
        OpenDetail(product.Id);
    }

    private void btnDelete_Click(object sender, EventArgs e)
    {
        if (_bindingSource.Current is not Product product) return;
        if (MessageBox.Show($"Vymazať výrobok '{product.Name}'?", "Potvrdiť vymazanie",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        _db.Products.Remove(product);
        _db.SaveChanges();
        RefreshList();
    }

    private void btnClone_Click(object sender, EventArgs e)
    {
        if (_bindingSource.Current is not Product source) return;

        using var dlg = new CloneProductForm(source.Name);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var newName = dlg.NewName.Trim();
        if (string.IsNullOrWhiteSpace(newName)) return;

        _db.ChangeTracker.Clear();
        var original = _db.Products
            .Include(p => p.CompositionRows)
            .First(p => p.Id == source.Id);

        var clone = new Product { Name = newName, Mode = original.Mode };
        foreach (var row in original.CompositionRows)
        {
            clone.CompositionRows.Add(new Core.Entities.CompositionRow
            {
                RowType    = row.RowType,
                Position   = row.Position,
                MaterialId = row.MaterialId,
                OperationId = row.OperationId,
                DimensionA = row.DimensionA,
                DimensionB = row.DimensionB,
                Quantity   = row.Quantity
            });
        }

        _db.Products.Add(clone);
        _db.SaveChanges();
        OpenDetail(clone.Id);
    }

    private void grid_DoubleClick(object sender, EventArgs e)
    {
        if (_bindingSource.Current is Product product)
            OpenDetail(product.Id);
    }

    private void OpenDetail(int productId)
    {
        using var form = new ProductDetailForm(productId);
        form.ShowDialog(this);
        RefreshList(productId);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _db.Dispose();
        base.OnFormClosed(e);
    }
}
