using System.Globalization;
using System.Media;
using System.Runtime.InteropServices;

namespace Kalkulacie.App.Forms;

/// <summary>
/// Správanie tabuliek, v ktorých sa píše priamo do buniek (materiály, réžie): číslo možno zadať s čiarkou
/// aj s bodkou, neplatnú hodnotu ohlási zrozumiteľná hláška namiesto systémového okna s výnimkou
/// a Ctrl+C skopíruje len aktuálnu bunku, nie celý riadok.
/// </summary>
internal static class GridInput
{
    public static void Attach(DataGridView grid)
    {
        bool warning = false;

        // Hláška sa ukáže až po dokončení zápisu bunky, nie uprostred neho (spúšťa ho aj kliknutie na iný riadok),
        // a len raz: jeden neúspešný zápis tabuľka ohlási aj viackrát po sebe.
        void Warn(string message)
        {
            if (warning || !grid.IsHandleCreated) return;
            warning = true;
            grid.BeginInvoke(() =>
            {
                try
                {
                    MessageBox.Show(grid.FindForm(), message, "Neplatná hodnota",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                finally
                {
                    warning = false;
                }
            });
        }

        void WarnInvalidNumber(int columnIndex, string text)
        {
            var column = grid.Columns[columnIndex].HeaderText;
            Warn(string.IsNullOrWhiteSpace(text)
                ? $"Stĺpec „{column}“ nemôže ostať prázdny — zadajte číslo.\n\nPôvodnú hodnotu vráti kláves Esc."
                : $"„{text.Trim()}“ nie je platné číslo.\n\n" +
                  "Zadajte číslo, napríklad 12,5 alebo 12.5. Pôvodnú hodnotu vráti kláves Esc.");
        }

        // Odchod z bunky (iný riadok, tlačidlo, hľadanie): neplatné číslo sa zastaví ešte pred zápisom.
        // Bunka ostane rozpísaná, kým sa hodnota neopraví alebo nevráti (Esc).
        grid.CellValidating += (_, e) =>
        {
            if (!grid.IsCurrentCellDirty || !IsDecimal(grid.Columns[e.ColumnIndex].ValueType)) return;

            var text = Convert.ToString(e.FormattedValue) ?? "";
            if (TryParseDecimal(text, out decimal _)) return;

            e.Cancel = true;
            WarnInvalidNumber(e.ColumnIndex, text);
        };

        grid.CellParsing += (_, e) =>
        {
            if (!IsDecimal(e.DesiredType) || !TryParseDecimal(Convert.ToString(e.Value), out var number)) return;
            e.Value = number;
            e.ParsingApplied = true;
        };

        // Zápis bez odchodu z bunky (EndEdit pri ukladaní a zatváraní okna) overenie vynecháva — neplatná
        // hodnota skončí až tu. Bez obsluhy by tabuľka ukázala systémové okno s textom výnimky.
        // Hlási sa len chyba pri zápise hodnoty; chyba pri kreslení by hlášku otvárala dookola.
        grid.DataError += (_, e) =>
        {
            e.ThrowException = false;
            if ((e.Context & DataGridViewDataErrorContexts.Commit) == 0) return;

            // Bunka ostane rozpísaná aj pri chybe, po ktorej by ju tabuľka bez slova vrátila na pôvodnú hodnotu
            // a pokračovala ďalej (prázdna bunka v číselnom stĺpci) — inak by sa po hláške napríklad uložilo.
            e.Cancel = true;

            if (e.ColumnIndex >= 0 && IsDecimal(grid.Columns[e.ColumnIndex].ValueType))
                WarnInvalidNumber(e.ColumnIndex, grid.EditingControl?.Text ?? "");
            else
                Warn("Hodnotu sa nepodarilo zapísať.\n\nOpravte ju, alebo klávesom Esc vráťte pôvodnú.");
        };

        // Tabuľka označuje celé riadky, takže by Ctrl+C skopírovalo všetky stĺpce riadku. Pri jednom označenom
        // riadku sa kopíruje len bunka, na ktorej sa stojí; viac označených riadkov sa kopíruje ako doteraz.
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyData != (Keys.Control | Keys.C) && e.KeyData != (Keys.Control | Keys.Insert)) return;
            if (grid.SelectedRows.Count > 1 || grid.CurrentCell is not { } cell) return;

            e.Handled = true;
            Copy(Convert.ToString(cell.FormattedValue) ?? "");
        };
    }

    /// <summary>
    /// Číslo zapísané používateľom: čiarka aj bodka sú vždy oddeľovač desatinných miest, medzery (aj nedeliteľné,
    /// ktorými sa oddeľujú tisícky) sa ignorujú. Viac oddeľovačov v jednom čísle je chyba.
    /// </summary>
    public static bool TryParseDecimal(string? text, out decimal value)
    {
        var cleaned = string.Concat((text ?? "").Where(c => !char.IsWhiteSpace(c))).Replace(',', '.');
        return decimal.TryParse(cleaned, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out value);
    }

    private static bool IsDecimal(Type? type) =>
        type is not null && (Nullable.GetUnderlyingType(type) ?? type) == typeof(decimal);

    private static void Copy(string text)
    {
        try
        {
            if (text.Length == 0) Clipboard.Clear();
            else Clipboard.SetText(text);
        }
        catch (ExternalException)
        {
            // Schránku práve drží iný program — nič sa neskopírovalo
            SystemSounds.Beep.Play();
        }
    }
}
