namespace Kalkulacie.App.Forms;

partial class MaterialRowForm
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
        this.txtSearch = new TextBox();
        this.lstMaterial = new ListBox();
        this.rdArea = new RadioButton();
        this.rdPiece = new RadioButton();
        this.lblA = new Label();
        this.numA = new NumericUpDown();
        this.lblB = new Label();
        this.numB = new NumericUpDown();
        this.lblQty = new Label();
        this.numQty = new NumericUpDown();
        this.btnOk = new Button();
        this.btnCancel = new Button();
        this.lblMaterial = new Label();
        this.lblKind = new Label();
        ((System.ComponentModel.ISupportInitialize)(this.numA)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.numB)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.numQty)).BeginInit();
        this.SuspendLayout();

        // Okno je na šírku: vľavo hľadanie a zoznam materiálov, vpravo spôsob zadania a hodnoty
        int left = 12, listWidth = 330, right = left + listWidth + 24, labelWidth = 84, inputWidth = 150;
        int row = 12, step = 34, listHeight = 204;

        // lblMaterial
        this.lblMaterial.Location = new Point(left, row);
        this.lblMaterial.Size = new Size(listWidth, 20);
        this.lblMaterial.Text = "Materiál:";
        this.lblMaterial.TextAlign = ContentAlignment.MiddleLeft;

        // txtSearch — filtruje zoznam pod sebou
        this.txtSearch.Location = new Point(left, row + 24);
        this.txtSearch.Size = new Size(listWidth, 23);
        this.txtSearch.PlaceholderText = "Hľadať...";
        this.txtSearch.TextChanged += new EventHandler(this.txtSearch_TextChanged);
        this.txtSearch.KeyDown += new KeyEventHandler(this.txtSearch_KeyDown);

        this.lstMaterial.Location = new Point(left, row + 52);
        this.lstMaterial.Size = new Size(listWidth, listHeight);
        this.lstMaterial.IntegralHeight = false;
        this.lstMaterial.DoubleClick += new EventHandler(this.btnOk_Click);

        // lblKind + rdPiece / rdArea
        this.lblKind.Location = new Point(right, row);
        this.lblKind.Size = new Size(labelWidth + inputWidth, 20);
        this.lblKind.Text = "Spôsob zadania:";
        this.lblKind.TextAlign = ContentAlignment.MiddleLeft;
        row += 24;

        this.rdPiece.Location = new Point(right, row);
        this.rdPiece.Size = new Size(80, 23);
        this.rdPiece.Text = "Kusy";
        this.rdPiece.CheckedChanged += new EventHandler(this.rdArea_CheckedChanged);

        this.rdArea.Location = new Point(right + labelWidth, row);
        this.rdArea.Size = new Size(90, 23);
        this.rdArea.Text = "Plocha";
        this.rdArea.CheckedChanged += new EventHandler(this.rdArea_CheckedChanged);
        row += step + 4;

        // lblQty / numQty
        this.lblQty.Location = new Point(right, row);
        this.lblQty.Size = new Size(labelWidth, 23);
        this.lblQty.Text = "Množstvo:";
        this.lblQty.TextAlign = ContentAlignment.MiddleLeft;

        this.numQty.Location = new Point(right + labelWidth, row);
        this.numQty.Size = new Size(inputWidth, 23);
        this.numQty.DecimalPlaces = 4;
        this.numQty.Maximum = 999999;
        this.numQty.Minimum = 0;
        this.numQty.Value = 1;
        row += step;

        // lblA / numA — rozmery sú viditeľné len pri zadaní plochou
        this.lblA.Location = new Point(right, row);
        this.lblA.Size = new Size(labelWidth, 23);
        this.lblA.Text = "Rozmer A:";
        this.lblA.TextAlign = ContentAlignment.MiddleLeft;

        this.numA.Location = new Point(right + labelWidth, row);
        this.numA.Size = new Size(inputWidth, 23);
        this.numA.DecimalPlaces = 4;
        this.numA.Maximum = 999999;
        row += step;

        // lblB / numB
        this.lblB.Location = new Point(right, row);
        this.lblB.Size = new Size(labelWidth, 23);
        this.lblB.Text = "Rozmer B:";
        this.lblB.TextAlign = ContentAlignment.MiddleLeft;

        this.numB.Location = new Point(right + labelWidth, row);
        this.numB.Size = new Size(inputWidth, 23);
        this.numB.DecimalPlaces = 4;
        this.numB.Maximum = 999999;

        // btnOk / btnCancel — vpravo dole, v úrovni spodku zoznamu
        int width = right + labelWidth + inputWidth + 12, bottom = 12 + 52 + listHeight;
        this.btnOk.Location = new Point(width - 12 - 90 - 8 - 90, bottom - 30);
        this.btnOk.Size = new Size(90, 30);
        this.btnOk.Text = "OK";
        this.btnOk.Click += new EventHandler(this.btnOk_Click);

        this.btnCancel.Location = new Point(width - 12 - 90, bottom - 30);
        this.btnCancel.Size = new Size(90, 30);
        this.btnCancel.Text = "Zrušiť";
        this.btnCancel.DialogResult = DialogResult.Cancel;

        // Form
        this.AcceptButton = this.btnOk;
        this.CancelButton = this.btnCancel;
        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.ClientSize = new Size(width, bottom + 12);
        this.Controls.AddRange(new Control[] {
            lblMaterial, txtSearch, lstMaterial, lblKind, rdPiece, rdArea,
            lblQty, numQty, lblA, numA, lblB, numB,
            btnOk, btnCancel
        });
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "MaterialRowForm";
        this.StartPosition = FormStartPosition.CenterParent;
        this.Text = "Pridať materiál";
        ((System.ComponentModel.ISupportInitialize)(this.numA)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.numB)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.numQty)).EndInit();
        this.ResumeLayout(false);
    }

    private TextBox txtSearch;
    private ListBox lstMaterial;
    private RadioButton rdArea;
    private RadioButton rdPiece;
    private Label lblA, lblB, lblQty, lblMaterial, lblKind;
    private NumericUpDown numA, numB, numQty;
    private Button btnOk, btnCancel;
}
