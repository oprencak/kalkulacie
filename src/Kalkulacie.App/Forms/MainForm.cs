using Kalkulacie.App.Update;

namespace Kalkulacie.App.Forms;

public partial class MainForm : AppForm
{
    private readonly Point? _center;

    /// <param name="replaced">
    /// Hlavné menu, ktoré toto okno nahrádza po zmene zväčšenia — nové sa otvorí na jeho mieste.
    /// </param>
    public MainForm(MainForm? replaced = null)
    {
        InitializeComponent();
        Theme.Primary(btnUpdate);
        Theme.Zoomed(toolTip);

        foreach (int level in UiZoom.Levels)
            cmbZoom.Items.Add($"{level} %");
        cmbZoom.SelectedIndex = UiZoom.Levels.ToList().IndexOf(UiZoom.Percent);
        // Koliesko myši nad zoznamom by zväčšenie menilo nechtiac (zoznam po zmene ostáva vybraný)
        cmbZoom.MouseWheel += (_, e) => ((HandledMouseEventArgs)e).Handled = true;
        const string zoomHelp = "Veľkosť písma a okien celého programu.\nKlávesy: Ctrl + a Ctrl − menia stupeň, Ctrl 0 vráti 100 %.";
        toolTip.SetToolTip(lblZoom, zoomHelp);
        toolTip.SetToolTip(cmbZoom, zoomHelp);

        if (replaced is not null)
        {
            var bounds = replaced.Bounds;
            _center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
            ActiveControl = cmbZoom; // používateľ práve menil zväčšenie — ostať pri ňom
        }

        UpdateDbInfo();
        Shown += async (_, _) => await CheckForUpdateAsync();
    }

    /// <summary>Zväčšenie sa zmenilo: hlavné menu treba otvoriť nanovo (robí to <see cref="Program"/>).</summary>
    public event EventHandler? ZoomChanged;

    private ReleaseInfo? _release;

    // Jedna kontrola na beh programu — hlavné menu sa po zmene zväčšenia otvára znova
    private static Task<ReleaseInfo?>? _updateCheck;

    // Hlavné menu sa klávesom Esc nezatvára — ukončil by sa celý program
    protected override bool CloseOnEscape => false;

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e); // zväčší okno
        LayoutFooter();

        if (_center is { } center)
        {
            var target = Screen.FromPoint(center).WorkingArea;
            Location = new Point(
                Math.Clamp(center.X - Width / 2, target.Left, Math.Max(target.Left, target.Right - Width)),
                Math.Clamp(center.Y - Height / 2, target.Top, Math.Max(target.Top, target.Bottom - Height)));
        }

        // Hlavné menu má pevnú veľkosť. Ak sa pri uloženom zväčšení na obrazovku nezmestí (menší monitor,
        // iné rozlíšenie), zníži sa zväčšenie o stupeň — okno sa otvorí znova a kontrola sa zopakuje.
        var area = Screen.FromControl(this).WorkingArea;
        int index = UiZoom.Levels.ToList().IndexOf(UiZoom.Percent);
        if (index > 0 && (Width > area.Width || Height > area.Height))
            ChangeZoom(UiZoom.Levels[index - 1]);
    }

    // ── Zväčšenie ────────────────────────────────────────────────────────────

    private void cmbZoom_SelectionChangeCommitted(object? sender, EventArgs e) =>
        ChangeZoom(UiZoom.Levels[cmbZoom.SelectedIndex]);

    /// <summary>Ctrl + / Ctrl − posunú zväčšenie o stupeň, Ctrl 0 ho vráti na 100 %.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if ((keyData & Keys.Modifiers) == Keys.Control && ZoomTarget(keyData & Keys.KeyCode) is { } percent)
        {
            ChangeZoom(percent);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Zväčšenie, na ktoré vedie kláves stlačený s Ctrl; null = kláves so zväčšením nesúvisí.</summary>
    private static int? ZoomTarget(Keys key)
    {
        if (key is Keys.D0 or Keys.NumPad0) return 100;

        // Znak klávesu podľa rozloženia klávesnice — na slovenskej je „+“ na klávese 1, nie na Keys.Oemplus
        const uint VkToChar = 2;
        char symbol = (char)(MapVirtualKey((uint)key, VkToChar) & 0x7FFF);

        int index = UiZoom.Levels.ToList().IndexOf(UiZoom.Percent);
        if (key == Keys.Add || symbol is '+' or '=')
            return UiZoom.Levels[Math.Min(index + 1, UiZoom.Levels.Count - 1)];
        if (key == Keys.Subtract || symbol == '-')
            return UiZoom.Levels[Math.Max(index - 1, 0)];
        return null;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mapType);

    private void ChangeZoom(int percent)
    {
        if (percent == UiZoom.Percent) return;
        UiZoom.Set(percent);
        // Až po dokončení práve spracúvanej udalosti — toto okno sa pri zmene zatvára
        BeginInvoke(() => ZoomChanged?.Invoke(this, EventArgs.Empty));
    }

    // ── Nová verzia ──────────────────────────────────────────────────────────

    /// <summary>
    /// Na pozadí zistí, či je na GitHube novšia verzia. Štart nezdržuje; bez internetu alebo pri chybe
    /// sa nestane nič.
    /// </summary>
    private async Task CheckForUpdateAsync()
    {
        var release = await (_updateCheck ??= Task.Run(() => Updater.CheckAsync()));
        if (release is null || IsDisposed) return;

        _release = release;
        lblUpdate.Text = $"Nová verzia {release.Version.ToString(3)} je dostupná";
        pnlUpdate.Visible = true;
    }

    private void btnUpdate_Click(object sender, EventArgs e)
    {
        if (_release is null) return;
        using var form = new UpdateForm(_release);
        if (form.ShowDialog(this) == DialogResult.OK)
            Application.Exit(); // nová verzia sa už spúšťa a čaká na skončenie tejto
    }

    private void UpdateDbInfo()
    {
        Text = $"Kalkulácie — {AppDb.DbName}";
        lblDb.Text = $"Databáza: {AppDb.DbName}";
        toolTip.SetToolTip(lblDb, AppDb.DbPath);

        if (AppDb.BackupError is not null)
        {
            lblDb.Text += " — záloha zlyhala!";
            toolTip.SetToolTip(lblDb, $"{AppDb.DbPath}\nAutomatická záloha zlyhala: {AppDb.BackupError}");
        }
        LayoutFooter();
    }

    /// <summary>
    /// Tlačidlo na zmenu databázy stojí hneď za jej názvom; dlhý názov sa skráti, aby nezasiahol do zväčšenia.
    /// </summary>
    private void LayoutFooter()
    {
        int gap = btnChangeDb.Height / 3;
        int available = lblZoom.Left - 2 * gap - btnChangeDb.Width - lblDb.Left;
        int needed = TextRenderer.MeasureText(lblDb.Text, lblDb.Font).Width + 2;
        lblDb.Width = Math.Max(0, Math.Min(needed, available));
        btnChangeDb.Left = lblDb.Right + gap;
    }

    private readonly Bitmap _logo = new Icon(AppInfo.Icon, UiZoom.Px(52), UiZoom.Px(52)).ToBitmap();
    private readonly Font _titleFont = Theme.ScaledFont("Segoe UI Semibold", 16F);
    private readonly Font _versionFont = Theme.ScaledFont("Segoe UI", 9F);

    private void PaintHeader(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;

        int height = pnlHeader.Height;
        int logo = height * 52 / 84, margin = (height - logo) / 2;
        g.DrawImage(_logo, btnPriceList.Left, margin, logo, logo);

        int textX = btnPriceList.Left + logo + margin;
        int y = (height - _titleFont.Height - _versionFont.Height) / 2 - 1;
        using var light = new SolidBrush(Color.FromArgb(200, 232, 226));
        g.DrawString("Kalkulácie", _titleFont, Brushes.White, textX - UiZoom.Px(3), y);
        g.DrawString($"Verzia {AppInfo.Version}", _versionFont, light, textX, y + _titleFont.Height);
    }

    /// <summary>Ponuka novej verzie: zaoblená karta na farebnom pozadí hlavičky.</summary>
    private void PaintUpdatePanel(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(pnlHeader.BackColor);

        var rect = new RectangleF(0.5f, 0.5f, pnlUpdate.Width - 1, pnlUpdate.Height - 1);
        using var path = Theme.RoundedRect(rect, 7f * Theme.Scale(pnlUpdate));
        using var fill = new SolidBrush(pnlUpdate.BackColor);
        using var border = new Pen(Theme.WarningBorder);
        g.FillPath(fill, path);
        g.DrawPath(border, path);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _logo.Dispose(); // písma sú zdieľané (Theme.ScaledFont), tie sa neuvoľňujú
        base.OnFormClosed(e);
    }

    private void btnChangeDb_Click(object sender, EventArgs e)
    {
        using var picker = new DatabasePickerForm();
        if (picker.ShowDialog(this) != DialogResult.OK || picker.SelectedPath is null) return;
        if (string.Equals(picker.SelectedPath, AppDb.DbPath, StringComparison.OrdinalIgnoreCase)) return;

        var previous = AppDb.DbPath!;
        try
        {
            AppDb.Open(picker.SelectedPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Databázu sa nepodarilo otvoriť:\n{ex.Message}", "Chyba",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            AppDb.Open(previous);
            UpdateDbInfo();
            return;
        }
        UpdateDbInfo();
        SharedCatalog.CheckAfterOpen(this);
    }

    private void btnPriceList_Click(object sender, EventArgs e)
    {
        using var form = new PriceListForm();
        form.ShowDialog(this);
    }

    private void btnEditions_Click(object sender, EventArgs e)
    {
        using var form = new CalculationEditionsForm();
        form.ShowDialog(this);
    }

    private void btnProducts_Click(object sender, EventArgs e)
    {
        using var form = new ProductsForm();
        form.ShowDialog(this);
    }

    private void btnMaterials_Click(object sender, EventArgs e)
    {
        using var form = new MaterialsForm();
        form.ShowDialog(this);
    }

    private void btnSettings_Click(object sender, EventArgs e)
    {
        using var form = new PricingSettingsForm();
        form.ShowDialog(this);
    }

    private void btnOperations_Click(object sender, EventArgs e)
    {
        using var form = new OperationsForm();
        form.ShowDialog(this);
    }
}
