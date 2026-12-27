namespace Kalkulacie.App.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.pnlHeader = new Panel();
        this.lblSection1 = new Label();
        this.btnPriceList = new NavButton();
        this.btnEditions = new NavButton();
        this.btnProducts = new NavButton();
        this.lblSection2 = new Label();
        this.btnMaterials = new NavButton();
        this.btnOperations = new NavButton();
        this.btnSettings = new NavButton();
        this.pnlFooterLine = new Panel();
        this.lblDb = new Label();
        this.btnChangeDb = new Button();
        this.lblZoom = new Label();
        this.cmbZoom = new ComboBox();
        this.pnlUpdate = new Panel();
        this.lblUpdate = new Label();
        this.btnUpdate = new Button();
        this.toolTip = new ToolTip(this.components);
        this.pnlHeader.SuspendLayout();
        this.SuspendLayout();

        // Okno je na šírku: hlavička cez celú šírku, pod ňou dva stĺpce kariet (každý jedna skupina)
        // a dole riadok s databázou a zväčšením. Súradnice sú pre 100 % — okno zväčšuje AppForm.
        int x = 24, w = 340, columnGap = 20, x2 = x + w + columnGap, width = x2 + w + x;
        int h = 56, gap = 64, headerHeight = 84;

        // Hlavička s logom, názvom a verziou — kreslí ju MainForm.PaintHeader
        this.pnlHeader.Location = new Point(0, 0);
        this.pnlHeader.Size = new Size(width, headerHeight);
        this.pnlHeader.BackColor = Theme.Accent;
        this.pnlHeader.Paint += new PaintEventHandler(this.PaintHeader);
        this.pnlHeader.Controls.Add(this.pnlUpdate);

        // Ponuka novej verzie vpravo v hlavičke — skrytá, zobrazí ju MainForm.CheckForUpdateAsync
        this.pnlUpdate.Location = new Point(width - x - 344, (headerHeight - 48) / 2);
        this.pnlUpdate.Size = new Size(344, 48);
        this.pnlUpdate.BackColor = Theme.WarningBack;
        this.pnlUpdate.Visible = false;
        this.pnlUpdate.Paint += new PaintEventHandler(this.PaintUpdatePanel);
        this.pnlUpdate.Controls.Add(this.lblUpdate);
        this.pnlUpdate.Controls.Add(this.btnUpdate);

        this.lblUpdate.Location = new Point(12, 4);
        this.lblUpdate.Size = new Size(200, 40);
        this.lblUpdate.TextAlign = ContentAlignment.MiddleLeft;
        this.lblUpdate.Font = new Font("Segoe UI Semibold", 9F);

        this.btnUpdate.Location = new Point(218, 9);
        this.btnUpdate.Size = new Size(116, 30);
        this.btnUpdate.Text = "Aktualizovať…";
        this.btnUpdate.Click += new EventHandler(this.btnUpdate_Click);

        int row = headerHeight + 18;

        this.lblSection1.Location = new Point(x, row);
        this.lblSection1.Size = new Size(w, 18);
        this.lblSection1.Text = "ZOSTAVY A VÝROBKY";
        this.lblSection1.Font = new Font("Segoe UI Semibold", 8F);
        this.lblSection1.ForeColor = Theme.TextMuted;

        this.lblSection2.Location = new Point(x2, row);
        this.lblSection2.Size = new Size(w, 18);
        this.lblSection2.Text = "ČÍSELNÍKY A NASTAVENIA";
        this.lblSection2.Font = new Font("Segoe UI Semibold", 8F);
        this.lblSection2.ForeColor = Theme.TextMuted;
        row += 24;

        // Ľavý stĺpec
        this.btnPriceList.Location = new Point(x, row);
        this.btnPriceList.Size = new Size(w, h);
        this.btnPriceList.Text = "Tlačové zostavy";
        this.btnPriceList.Description = "Aktuálny cenník — tlač, náhľad, export";
        this.btnPriceList.Glyph = "\uE749";
        this.btnPriceList.Click += new EventHandler(this.btnPriceList_Click);

        this.btnEditions.Location = new Point(x, row + gap);
        this.btnEditions.Size = new Size(w, h);
        this.btnEditions.Text = "Uložené zostavy";
        this.btnEditions.Description = "Cenníky uchované k určitému dátumu";
        this.btnEditions.Glyph = "\uE74E";
        this.btnEditions.Click += new EventHandler(this.btnEditions_Click);

        this.btnProducts.Location = new Point(x, row + 2 * gap);
        this.btnProducts.Size = new Size(w, h);
        this.btnProducts.Text = "Výrobky";
        this.btnProducts.Description = "Zoznam výrobkov a ich zloženie";
        this.btnProducts.Glyph = "\uE7B8";
        this.btnProducts.Click += new EventHandler(this.btnProducts_Click);

        // Pravý stĺpec
        this.btnMaterials.Location = new Point(x2, row);
        this.btnMaterials.Size = new Size(w, h);
        this.btnMaterials.Text = "Materiály";
        this.btnMaterials.Description = "Vstupy a suroviny s jednotkovými cenami";
        this.btnMaterials.Glyph = "\uE81E";
        this.btnMaterials.Click += new EventHandler(this.btnMaterials_Click);

        this.btnOperations.Location = new Point(x2, row + gap);
        this.btnOperations.Size = new Size(w, h);
        this.btnOperations.Text = "Réžia / Práca";
        this.btnOperations.Description = "Operácie a ich sadzby";
        this.btnOperations.Glyph = "\uE916";
        this.btnOperations.Click += new EventHandler(this.btnOperations_Click);

        this.btnSettings.Location = new Point(x2, row + 2 * gap);
        this.btnSettings.Size = new Size(w, h);
        this.btnSettings.Text = "Koeficienty";
        this.btnSettings.Description = "Prirážky a zaokrúhľovanie cenových vzorcov";
        this.btnSettings.Glyph = "\uE713";
        this.btnSettings.Click += new EventHandler(this.btnSettings_Click);
        row += 2 * gap + h + 18;

        // Pätka: vľavo aktívna databáza a jej zmena, vpravo zväčšenie rozhrania
        this.pnlFooterLine.Location = new Point(x, row);
        this.pnlFooterLine.Size = new Size(width - 2 * x, 1);
        this.pnlFooterLine.BackColor = Theme.Border;
        row += 13;

        // Šírku popisu a polohu tlačidla dopočíta MainForm.LayoutFooter podľa názvu databázy
        this.lblDb.Location = new Point(x, row);
        this.lblDb.Size = new Size(200, 30);
        this.lblDb.AutoEllipsis = true;
        this.lblDb.TextAlign = ContentAlignment.MiddleLeft;
        this.lblDb.ForeColor = Theme.TextMuted;

        this.btnChangeDb.Location = new Point(x + 210, row);
        this.btnChangeDb.Size = new Size(136, 30);
        this.btnChangeDb.Text = "Zmeniť databázu…";
        this.btnChangeDb.Click += new EventHandler(this.btnChangeDb_Click);

        this.lblZoom.Location = new Point(width - x - 86 - 8 - 90, row);
        this.lblZoom.Size = new Size(90, 30);
        this.lblZoom.Text = "Zväčšenie:";
        this.lblZoom.TextAlign = ContentAlignment.MiddleRight;
        this.lblZoom.ForeColor = Theme.TextMuted;

        this.cmbZoom.Location = new Point(width - x - 86, row + 3);
        this.cmbZoom.Size = new Size(86, 23);
        this.cmbZoom.DropDownStyle = ComboBoxStyle.DropDownList;
        this.cmbZoom.SelectionChangeCommitted += new EventHandler(this.cmbZoom_SelectionChangeCommitted);
        row += 30;

        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.ClientSize = new Size(width, row + 14);
        // Poradie = poradie pri prechode klávesom Tab: ľavý stĺpec, pravý stĺpec, pätka, ponuka novej verzie
        this.Controls.Add(this.btnPriceList);
        this.Controls.Add(this.btnEditions);
        this.Controls.Add(this.btnProducts);
        this.Controls.Add(this.btnMaterials);
        this.Controls.Add(this.btnOperations);
        this.Controls.Add(this.btnSettings);
        this.Controls.Add(this.btnChangeDb);
        this.Controls.Add(this.cmbZoom);
        this.Controls.Add(this.pnlHeader);
        this.Controls.Add(this.lblSection1);
        this.Controls.Add(this.lblSection2);
        this.Controls.Add(this.pnlFooterLine);
        this.Controls.Add(this.lblDb);
        this.Controls.Add(this.lblZoom);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.Name = "MainForm";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Text = "Kalkulácie";
        this.pnlHeader.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private Panel pnlHeader;
    private Label lblSection1;
    private NavButton btnPriceList;
    private NavButton btnEditions;
    private NavButton btnProducts;
    private Label lblSection2;
    private NavButton btnMaterials;
    private NavButton btnOperations;
    private NavButton btnSettings;
    private Panel pnlUpdate;
    private Label lblUpdate;
    private Button btnUpdate;
    private Panel pnlFooterLine;
    private Label lblDb;
    private Button btnChangeDb;
    private Label lblZoom;
    private ComboBox cmbZoom;
    private ToolTip toolTip;
}
