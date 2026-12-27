namespace Kalkulacie.App.Forms;

/// <summary>
/// Spoločný predok všetkých okien aplikácie — nastavuje ikonu a jednotný vzhľad (<see cref="Theme"/>)
/// a zatvára okno klávesom Esc.
/// </summary>
public class AppForm : Form
{
    public AppForm()
    {
        Icon = AppInfo.Icon;
    }

    /// <summary>Či Esc zatvorí okno. Hlavné menu ho vypína — Esc by ukončil celý program.</summary>
    protected virtual bool CloseOnEscape => true;

    protected override void OnLoad(EventArgs e)
    {
        // Pred Load udalosťami formulárov: tie plnia tabuľky a výška riadkov sa musí nastaviť skôr
        Theme.Apply(this);
        base.OnLoad(e);
    }

    /// <summary>
    /// Esc zatvorí okno rovnako ako krížik (vrátane otázok a ukladania pri zatváraní). Sem sa kláves dostane
    /// až vtedy, keď ho nespotreboval prvok so zameraním (napr. rozbalený zoznam). Okná
    /// s <see cref="Form.CancelButton"/> rieši základná trieda.
    /// </summary>
    protected override bool ProcessDialogKey(Keys keyData)
    {
        // Rozpísaná bunka tabuľky posiela Esc najprv sem a úpravu ruší až potom — nechať ho tabuľke,
        // inak by sa okno zatvorilo aj s rozpísanou hodnotou.
        if (keyData == Keys.Escape && IsEditingGridCell()) return false;

        if (base.ProcessDialogKey(keyData)) return true;
        if (keyData != Keys.Escape || !CloseOnEscape) return false;

        Close();
        return true;
    }

    private bool IsEditingGridCell()
    {
        Control? focused = this;
        while (focused is ContainerControl { ActiveControl: { } inner })
            focused = inner;

        for (var control = focused; control is not null; control = control.Parent)
        {
            if (control is DataGridView grid)
                return grid.IsCurrentCellInEditMode || grid.IsCurrentRowDirty;
        }
        return false;
    }
}
