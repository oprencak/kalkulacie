namespace Kalkulacie.App.Forms;

partial class ProductDetailForm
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
        this.txtName = new TextBox();
        this.cmbMode = new ComboBox();
        this.lblNameLabel = new Label();
        this.lblModeLabel = new Label();
        this.gridRows = new DataGridView();
        this.btnSave = new Button();
        this.btnPrint = new Button();
        this.btnAddMaterial = new Button();
        this.btnAddOperation = new Button();
        this.btnEditRow = new Button();
        this.btnDeleteRow = new Button();
        this.btnMoveUp = new Button();
        this.btnMoveDown = new Button();
        this.summaryLayout = new TableLayoutPanel();
        this.pricePanel = new PriceBreakdownPanel();
        this.priceIIPanel = new PriceBreakdownPanel();
        ((System.ComponentModel.ISupportInitialize)(this.gridRows)).BeginInit();
        this.summaryLayout.SuspendLayout();
        this.SuspendLayout();

        // lblNameLabel
        this.lblNameLabel.Location = new Point(12, 15);
        this.lblNameLabel.Size = new Size(60, 23);
        this.lblNameLabel.Text = "Názov:";

        // txtName
        this.txtName.Location = new Point(76, 12);
        this.txtName.Size = new Size(380, 23);

        // lblModeLabel
        this.lblModeLabel.Location = new Point(470, 15);
        this.lblModeLabel.Size = new Size(40, 23);
        this.lblModeLabel.Text = "Typ:";

        // cmbMode
        this.cmbMode.Location = new Point(514, 12);
        this.cmbMode.Size = new Size(130, 23);
        this.cmbMode.DropDownStyle = ComboBoxStyle.DropDownList;

        // btnSave
        this.btnSave.Location = new Point(660, 11);
        this.btnSave.Size = new Size(110, 25);
        this.btnSave.Text = "Uložiť názov";
        this.btnSave.Click += new EventHandler(this.btnSave_Click);

        // btnPrint
        this.btnPrint.Location = new Point(778, 11);
        this.btnPrint.Size = new Size(90, 25);
        this.btnPrint.Text = "Tlačiť…";
        this.btnPrint.Click += new EventHandler(this.btnPrint_Click);

        // gridRows
        this.gridRows.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        this.gridRows.Location = new Point(12, 50);
        this.gridRows.Size = new Size(1036, 384);
        this.gridRows.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        this.gridRows.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        this.gridRows.ReadOnly = true;
        this.gridRows.AllowUserToAddRows = false;
        this.gridRows.DoubleClick += new EventHandler(this.gridRows_DoubleClick);

        // btnAddMaterial
        this.btnAddMaterial.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        this.btnAddMaterial.Location = new Point(12, 446);
        this.btnAddMaterial.Size = new Size(110, 28);
        this.btnAddMaterial.Text = "+ Materiál";
        this.btnAddMaterial.Click += new EventHandler(this.btnAddMaterial_Click);

        // btnAddOperation
        this.btnAddOperation.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        this.btnAddOperation.Location = new Point(130, 446);
        this.btnAddOperation.Size = new Size(100, 28);
        this.btnAddOperation.Text = "+ Práca";
        this.btnAddOperation.Click += new EventHandler(this.btnAddOperation_Click);

        // btnEditRow
        this.btnEditRow.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        this.btnEditRow.Location = new Point(238, 446);
        this.btnEditRow.Size = new Size(90, 28);
        this.btnEditRow.Text = "Upraviť";
        this.btnEditRow.Click += new EventHandler(this.btnEditRow_Click);

        // btnDeleteRow
        this.btnDeleteRow.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        this.btnDeleteRow.Location = new Point(336, 446);
        this.btnDeleteRow.Size = new Size(90, 28);
        this.btnDeleteRow.Text = "Vymazať";
        this.btnDeleteRow.Click += new EventHandler(this.btnDeleteRow_Click);

        // btnMoveUp
        this.btnMoveUp.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        this.btnMoveUp.Location = new Point(446, 446);
        this.btnMoveUp.Size = new Size(80, 28);
        this.btnMoveUp.Text = "▲ Hore";
        this.btnMoveUp.Click += new EventHandler(this.btnMoveUp_Click);

        // btnMoveDown
        this.btnMoveDown.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        this.btnMoveDown.Location = new Point(534, 446);
        this.btnMoveDown.Size = new Size(80, 28);
        this.btnMoveDown.Text = "▼ Dole";
        this.btnMoveDown.Click += new EventHandler(this.btnMoveDown_Click);

        // summaryLayout — dve karty vedľa seba, každá na polovicu šírky: rozpis Ceny a rozpis Ceny II
        this.summaryLayout.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        this.summaryLayout.Location = new Point(12, 484);
        this.summaryLayout.Size = new Size(1036, 154);
        this.summaryLayout.ColumnCount = 2;
        this.summaryLayout.RowCount = 1;
        this.summaryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        this.summaryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        this.summaryLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        this.summaryLayout.Controls.Add(this.pricePanel, 0, 0);
        this.summaryLayout.Controls.Add(this.priceIIPanel, 1, 0);

        // pricePanel
        this.pricePanel.Dock = DockStyle.Fill;
        this.pricePanel.Margin = new Padding(0, 0, 6, 0);

        // priceIIPanel
        this.priceIIPanel.Dock = DockStyle.Fill;
        this.priceIIPanel.Margin = new Padding(6, 0, 0, 0);

        // ProductDetailForm
        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.ClientSize = new Size(1060, 650);
        this.Controls.Add(this.lblNameLabel);
        this.Controls.Add(this.txtName);
        this.Controls.Add(this.lblModeLabel);
        this.Controls.Add(this.cmbMode);
        this.Controls.Add(this.btnSave);
        this.Controls.Add(this.btnPrint);
        this.Controls.Add(this.gridRows);
        this.Controls.Add(this.btnAddMaterial);
        this.Controls.Add(this.btnAddOperation);
        this.Controls.Add(this.btnEditRow);
        this.Controls.Add(this.btnDeleteRow);
        this.Controls.Add(this.btnMoveUp);
        this.Controls.Add(this.btnMoveDown);
        this.Controls.Add(this.summaryLayout);
        this.MinimumSize = new Size(600, 500);
        this.Name = "ProductDetailForm";
        this.StartPosition = FormStartPosition.CenterParent;
        this.Text = "Výrobok";
        ((System.ComponentModel.ISupportInitialize)(this.gridRows)).EndInit();
        this.summaryLayout.ResumeLayout(false);
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    private TextBox txtName;
    private ComboBox cmbMode;
    private Label lblNameLabel;
    private Label lblModeLabel;
    private DataGridView gridRows;
    private Button btnSave;
    private Button btnPrint;
    private Button btnAddMaterial;
    private Button btnAddOperation;
    private Button btnEditRow;
    private Button btnDeleteRow;
    private Button btnMoveUp;
    private Button btnMoveDown;
    private TableLayoutPanel summaryLayout;
    private PriceBreakdownPanel pricePanel;
    private PriceBreakdownPanel priceIIPanel;
}
