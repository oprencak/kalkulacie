#:project ../../../src/Kalkulacie.Core/Kalkulacie.Core.csproj
#:project ../../../src/Kalkulacie.Import/Kalkulacie.Import.csproj
#:property Nullable=enable

// Overenie cenových vzorcov voči pôvodnému FoxPro.
//
// FoxPro si pri každom riadku zloženia uložil vypočítaný náklad (CENA_MAT / CENA_PR) spolu so vstupmi,
// z ktorých ho rátal (C_MAT, REZIA, POCET_KS, ROZMER_A, ROZMER_B). Skript tie isté vstupy pošle do
// ostrého PriceCalculator-a s predvolenými koeficientmi a porovná výsledok s uloženou hodnotou.
//
// Použitie:  dotnet run .claude/skills/over-vzorce/OverVzorce.cs -- [--source <priečinok s DBF>] [--max <počet>]
// Návratový kód: 0 = všetko sedí, 1 = sú rozdiely, 2 = chyba vstupu.

using System.Globalization;
using System.Text;
using Kalkulacie.Core.Calculations;
using Kalkulacie.Core.Entities;
using Kalkulacie.Core.Enums;
using Kalkulacie.Import.Dbf;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
Console.OutputEncoding = Encoding.UTF8;

var sourceDir = @"C:\dev\duri\Cennik\DATA";
var maxShown = 30;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] is "--source" or "-s" && i + 1 < args.Length) sourceDir = args[++i];
    else if (args[i] == "--max" && i + 1 < args.Length) maxShown = int.Parse(args[++i], CultureInfo.InvariantCulture);
}

if (!Directory.Exists(sourceDir))
{
    Console.Error.WriteLine($"Zdrojový priečinok neexistuje: {sourceDir}");
    return 2;
}

// Predvolené hodnoty = koeficienty natvrdo zapísané v KALK.PRG
var settings = new PricingSettings();
var reader = new DbfReader(Encoding.GetEncoding("windows-1250"));
const decimal Tolerance = 0.0005m;

var currentPrices = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
foreach (var r in Read("VSTUPY.DBF"))
    currentPrices.TryAdd(Text(r, "NAZOV_MAT"), Number(r, "CENA_MAT"));
var currentRates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
foreach (var r in Read("REZIA.DBF"))
    currentRates.TryAdd(Text(r, "NAZOV_PR"), Number(r, "PRACA"));

var differences = new List<string>();
int checkedRows = 0, stalePrices = 0, emptyRows = 0;

Check("ZLOZENIE.DBF", CalculationMode.Manual);
Check("A_ZLOZ.DBF", CalculationMode.Automatic);

Console.WriteLine($"Zdroj: {sourceDir}");
Console.WriteLine($"Skontrolované riadky zloženia: {checkedRows} (bez položky: {emptyRows})");
Console.WriteLine($"Riadky, kde sa cena v číselníku odvtedy zmenila: {stalePrices} " +
                  "(len informácia — FoxPro si pri riadku drží cenu z času zápisu, nová aplikácia počíta z aktuálnej)");
Console.WriteLine();

if (differences.Count == 0)
{
    Console.WriteLine("OK — PriceCalculator dáva pre všetky riadky rovnaký náklad ako FoxPro.");
    return 0;
}

Console.WriteLine($"ROZDIELY: {differences.Count}");
foreach (var line in differences.Take(maxShown)) Console.WriteLine("  " + line);
if (differences.Count > maxShown) Console.WriteLine($"  … a ďalších {differences.Count - maxShown} (--max <počet>)");
return 1;

void Check(string fileName, CalculationMode mode)
{
    var product = new Product { Mode = mode };
    foreach (var r in Read(fileName))
    {
        var productName = Text(r, "NAZOV_VYR");
        var materialName = Text(r, "NAZOV_MAT");
        var operationName = Text(r, "NAZOV_PR");
        var quantity = Number(r, "POCET_KS");
        decimal expected, actual;
        string what;

        if (materialName.Length > 0)
        {
            var unitPrice = Number(r, "C_MAT");
            var a = Number(r, "ROZMER_A");
            var b = Number(r, "ROZMER_B");
            var row = new CompositionRow
            {
                Product = product, RowType = RowType.Material, Quantity = quantity,
                DimensionA = a == 0 ? null : a, DimensionB = b == 0 ? null : b,   // rovnako ako Kalkulacie.Import
            };
            expected = Number(r, "CENA_MAT");
            actual = PriceCalculator.MaterialCost(row, unitPrice, settings);
            what = $"materiál '{materialName}' (A={Show(a)}, B={Show(b)}, cena={Show(unitPrice)}, ks={Show(quantity)})";
            if (currentPrices.TryGetValue(materialName, out var now) && now != unitPrice) stalePrices++;
        }
        else if (operationName.Length > 0)
        {
            var rate = Number(r, "REZIA");
            expected = Number(r, "CENA_PR");
            actual = PriceCalculator.OperationCost(rate, quantity, settings);
            what = $"réžia '{operationName}' (sadzba={Show(rate)}, ks={Show(quantity)})";
            if (currentRates.TryGetValue(operationName, out var now) && now != rate) stalePrices++;
        }
        else
        {
            emptyRows++;
            continue;
        }

        checkedRows++;
        if (Math.Abs(expected - actual) > Tolerance)
            differences.Add($"[{(mode == CalculationMode.Manual ? "ručné" : "automat")}] {productName}: {what} — " +
                            $"FoxPro {Show(expected)}, nové {Show(actual)}");
    }
}

IEnumerable<DbfRecord> Read(string fileName)
{
    var path = Path.Combine(sourceDir, fileName);
    if (!File.Exists(path))
    {
        Console.Error.WriteLine($"Chýba {path}");
        return [];
    }
    return reader.ReadRecords(path).Where(r => !r.IsDeleted);
}

static string Text(DbfRecord r, string field) => (r.GetValue(field) ?? "").Trim();

static decimal Number(DbfRecord r, string field) =>
    decimal.TryParse(r.GetValue(field), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;

static string Show(decimal value) => value.ToString("0.#####", CultureInfo.InvariantCulture);
