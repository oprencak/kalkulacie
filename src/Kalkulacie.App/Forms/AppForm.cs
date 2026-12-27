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
        // Pred Load udalosťami formulárov: tie plnia tabuľky a výška riadkov sa musí nastaviť skôr.
        // Zväčšenie ešte pred vzhľadom (ten berie rozmery z písma) a pred vycentrovaním okna v base.OnLoad.
        ApplyZoom();
        Theme.Apply(this);
        base.OnLoad(e);
    }

    /// <summary>
    /// Zväčší okno podľa <see cref="UiZoom"/>: písmo aj rozloženie (súradnice, veľkosti, okraje) rovnakým pomerom.
    /// Formuláre sa preto stavajú vždy pre 100 % a o zväčšení nevedia; výnimkou je vlastné kreslenie, ktoré si
    /// mierku berie z <see cref="Theme.Scale"/> a písmo z <see cref="Theme.ScaledFont"/>.
    /// </summary>
    private void ApplyZoom()
    {
        float factor = UiZoom.Factor;
        if (factor == 1f) return;

        // Škálovanie podľa písma (DPI obrazovky) už prebehlo pri zostavení okna. Ďalej sa vypína — zmenu písma
        // by započítalo druhýkrát, navyše iným pomerom na šírku a na výšku.
        AutoScaleMode = AutoScaleMode.None;

        SuspendLayout();
        // Prvky s vlastným písmom (nadpisy, ikony) ho od okna nezdedia — zväčšiť ich treba zvlášť. Nájsť ich
        // treba skôr, než sa zmení písmo okna: potom by sa už nedali rozoznať od zdedených.
        var ownFonts = WithOwnFont(this).ToList();

        // Najprv rozloženie, až potom písmo. Naopak by tlačidlá s automatickou veľkosťou narástli dvakrát:
        // raz podľa väčšieho písma a potom ešte škálovaním (pod škálovanú veľkosť sa už nezmenšia).
        Scale(new SizeF(factor, factor));
        foreach (var control in ownFonts)
            control.Font = Theme.Zoomed(control.Font);
        Font = Theme.Zoomed(Font);
        ResumeLayout(true);

        FitToScreen();
    }

    private static IEnumerable<Control> WithOwnFont(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (!ReferenceEquals(control.Font, parent.Font))
                yield return control;
            foreach (var inner in WithOwnFont(control))
                yield return inner;
        }
    }

    /// <summary>
    /// Zväčšené okno sa nemusí zmestiť na obrazovku: okno s meniteľnou veľkosťou sa zmenší na pracovnú plochu.
    /// Okno mimo dialógu (hlavné menu, úvodná obrazovka) sa po zmene veľkosti znova vycentruje — dialógy
    /// centruje až <see cref="Form.OnLoad"/>.
    /// </summary>
    private void FitToScreen()
    {
        if (FormBorderStyle is FormBorderStyle.Sizable or FormBorderStyle.SizableToolWindow)
        {
            var area = Screen.FromControl(Owner ?? this).WorkingArea;
            var fitted = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            if (fitted != Size)
            {
                MinimumSize = new Size(Math.Min(MinimumSize.Width, fitted.Width), Math.Min(MinimumSize.Height, fitted.Height));
                Size = fitted;
            }
        }

        if (!Modal && StartPosition == FormStartPosition.CenterScreen)
            CenterToScreen();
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
