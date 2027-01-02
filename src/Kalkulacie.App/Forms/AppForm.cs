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
        bool resized = ApplyZoom();
        resized |= FitToScreen();

        // Okno mimo dialógu (hlavné menu, úvodná obrazovka) po zmene veľkosti znova vycentrovať —
        // dialógy centruje až base.OnLoad.
        if (resized && !Modal && StartPosition == FormStartPosition.CenterScreen)
            CenterToScreen();

        Theme.Apply(this);
        base.OnLoad(e);
    }

    /// <summary>
    /// Zväčší okno podľa <see cref="UiZoom"/>: písmo aj rozloženie (súradnice, veľkosti, okraje) rovnakým pomerom.
    /// Formuláre sa preto stavajú vždy pre 100 % a o zväčšení nevedia; výnimkou je vlastné kreslenie, ktoré si
    /// mierku berie z <see cref="Theme.Scale"/> a písmo z <see cref="Theme.ScaledFont"/>.
    /// </summary>
    /// <returns>Či sa okno zväčšovalo.</returns>
    private bool ApplyZoom()
    {
        float factor = UiZoom.Factor;
        if (factor == 1f) return false;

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
        return true;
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
    /// Škálovanie okna — podľa mierky Windows pri jeho zostavení (<c>InitializeComponent</c>) aj podľa zväčšenia
    /// rozhrania (<see cref="ApplyZoom"/>). Okno, ktoré by ním prerástlo obrazovku, sa najprv zmenší.
    /// </summary>
    protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
    {
        MakeRoomForScaling(factor, specified);
        base.ScaleControl(factor, specified);
    }

    /// <summary>
    /// Okno nemôže byť väčšie než obrazovka (<see cref="SystemInformation.MaxWindowTrackSize"/>): WinForms ho pri
    /// škálovaní oreže, no prvky v ňom zväčší celé, takže by s oknom nesedeli. Spodok by ostal mimo okna a pri
    /// mierke Windows nad 100 % by sa prvky ukotvené dole alebo vpravo nasunuli na tie pred nimi (WinForms im
    /// vtedy ponechá pôvodnú vzdialenosť od okraja, hoci samy narástli).
    /// Okno sa preto zmenší ešte pred škálovaním presne o toľko, aby sa po ňom zmestilo. Rozloženie je počas
    /// škálovania pozastavené, takže prvky sa podľa ukotvenia posunú a zmenšia tu — rovnako, ako by to pri
    /// bežnej zmene veľkosti okna spravil WinForms.
    /// </summary>
    private void MakeRoomForScaling(SizeF factor, BoundsSpecified specified)
    {
        Size excess = GetScaledBounds(Bounds, factor, specified).Size - SystemInformation.MaxWindowTrackSize;
        int dx = excess.Width > 0 ? (int)Math.Ceiling(excess.Width / factor.Width) : 0;
        int dy = excess.Height > 0 ? (int)Math.Ceiling(excess.Height / factor.Height) : 0;
        if (dx == 0 && dy == 0) return;

        var size = new Size(Width - dx, Height - dy);
        MinimumSize = new Size(Math.Min(MinimumSize.Width, size.Width), Math.Min(MinimumSize.Height, size.Height));
        Size = size;

        foreach (Control control in Controls)
        {
            if (control.Dock != DockStyle.None) continue; // ukotvené k celému okraju sa prepočítajú samy

            var anchor = control.Anchor;
            var bounds = control.Bounds;
            var (x, width) = Anchored(bounds.X, bounds.Width, dx, (anchor & AnchorStyles.Left) != 0, (anchor & AnchorStyles.Right) != 0);
            var (y, height) = Anchored(bounds.Y, bounds.Height, dy, (anchor & AnchorStyles.Top) != 0, (anchor & AnchorStyles.Bottom) != 0);
            control.Bounds = new Rectangle(x, y, width, height);
        }
    }

    /// <summary>
    /// Poloha a rozmer prvku v jednom smere po zmenšení okna o <paramref name="shrink"/>: prvok ukotvený
    /// k obom okrajom sa zmenší, len k vzdialenejšiemu (pravému, spodnému) sa posunie, k žiadnemu ostáva v strede.
    /// </summary>
    private static (int Position, int Size) Anchored(int position, int size, int shrink, bool near, bool far) =>
        (near, far) switch
        {
            (true, true) => (position, Math.Max(0, size - shrink)),
            (false, true) => (position - shrink, size),
            (false, false) => (position - shrink / 2, size),
            _ => (position, size),
        };

    /// <summary>
    /// Okno s meniteľnou veľkosťou, ktoré sa nezmestí na pracovnú plochu obrazovky (po zväčšení rozhrania alebo
    /// pri veľkej mierke Windows), sa na ňu zmenší.
    /// </summary>
    /// <returns>Či sa veľkosť okna zmenila.</returns>
    private bool FitToScreen()
    {
        if (FormBorderStyle is not (FormBorderStyle.Sizable or FormBorderStyle.SizableToolWindow)) return false;

        var area = Screen.FromControl(Owner ?? this).WorkingArea;
        var fitted = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        if (fitted == Size) return false;

        MinimumSize = new Size(Math.Min(MinimumSize.Width, fitted.Width), Math.Min(MinimumSize.Height, fitted.Height));
        Size = fitted;
        return true;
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
