namespace Kalkulacie.App.Forms;

partial class OperationRowForm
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
        this.lstOperation = new ListBox();
        this.numQty = new NumericUpDown();
        this.btnOk = new Button();
        this.btnCancel = new Button();
        this.lblOperation = new Label();
        this.lblQty = new Label();
        this.lblCost = new Label();
        ((System.ComponentModel.ISupportInitialize)(this.numQty)).BeginInit();
        this.SuspendLayout();

        // Okno je na šírku: vľavo hľadanie a zoznam réžií, vpravo počet kusov a výpočet nákladu
        int left = 12, listWidth = 330, right = left + listWidth + 24, labelWidth = 84, inputWidth = 150;
        int row = 12, listHeight = 204;

        this.lblOperation.Location = new Point(left, row);
        this.lblOperation.Size = new Size(listWidth, 20);
        this.lblOperation.Text = "Réžia / práca:";
        this.lblOperation.TextAlign = ContentAlignment.MiddleLeft;

        // txtSearch — filtruje zoznam pod sebou
        this.txtSearch.Location = new Point(left, row + 24);
        this.txtSearch.Size = new Size(listWidth, 23);
        this.txtSearch.PlaceholderText = "Hľadať...";
        this.txtSearch.TextChanged += new EventHandler(this.txtSearch_TextChanged);
        this.txtSearch.KeyDown += new KeyEventHandler(this.txtSearch_KeyDown);

        this.lstOperation.Location = new Point(left, row + 52);
        this.lstOperation.Size = new Size(listWidth, listHeight);
        this.lstOperation.IntegralHeight = false;
        this.lstOperation.DoubleClick += new EventHandler(this.btnOk_Click);
        row += 24;

        this.lblQty.Location = new Point(right, row);
        this.lblQty.Size = new Size(labelWidth, 23);
        this.lblQty.Text = "Počet kusov:";
        this.lblQty.TextAlign = ContentAlignment.MiddleLeft;

        this.numQty.Location = new Point(right + labelWidth, row);
        this.numQty.Size = new Size(inputWidth, 23);
        this.numQty.DecimalPlaces = 4;
        this.numQty.Maximum = 999999;
        this.numQty.Minimum = 0;
        this.numQty.Value = 1;
        row += 36;

        // lblCost — vysvetlenie výpočtu: sadzba sa delí počtom kusov
        this.lblCost.Location = new Point(right, row);
        this.lblCost.Size = new Size(labelWidth + inputWidth, 54);
        this.lblCost.ForeColor = SystemColors.GrayText;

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

        this.AcceptButton = this.btnOk;
        this.CancelButton = this.btnCancel;
        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.ClientSize = new Size(width, bottom + 12);
        this.Controls.AddRange(new Control[] {
            lblOperation, txtSearch, lstOperation, lblQty, numQty, lblCost, btnOk, btnCancel
        });
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "OperationRowForm";
        this.StartPosition = FormStartPosition.CenterParent;
        this.Text = "Pridať réžiu / prácu";
        ((System.ComponentModel.ISupportInitialize)(this.numQty)).EndInit();
        this.ResumeLayout(false);
    }

    private TextBox txtSearch;
    private ListBox lstOperation;
    private NumericUpDown numQty;
    private Button btnOk, btnCancel;
    private Label lblOperation, lblQty, lblCost;
}
