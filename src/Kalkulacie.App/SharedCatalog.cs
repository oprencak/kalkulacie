using Kalkulacie.App.Forms;
using Kalkulacie.Core;
using Kalkulacie.Core.Sync;

namespace Kalkulacie.App;

/// <summary>
/// Kde všade sa materiál alebo réžia používa: výrobky otvorenej databázy (prvá v zozname) a ostatných databáz.
/// <see cref="Unreadable"/> sú databázy, ktoré sa nepodarilo prečítať — použitie v nich nie je známe.
/// </summary>
internal sealed record ItemUsage(IReadOnlyList<CatalogUsage> Databases, IReadOnlyList<SyncFailure> Unreadable)
{
    public static readonly ItemUsage None = new([], []);
}

/// <summary>
/// Materiály a réžie sú spoločné pre všetky databázy v priečinku <c>data</c>: zmena v otvorenej databáze
/// sa hneď zapíše aj do ostatných a pri otvorení databázy sa skontroluje, či sa nelíšia.
/// Samotnú prácu robí <see cref="CatalogSync"/>.
/// </summary>
internal static class SharedCatalog
{
    private const string Title = "Spoločné materiály a réžie";

    /// <summary>Databázy, do ktorých sa v tomto behu aplikácie už zapisovalo — zálohujú sa len pred prvým zápisom.</summary>
    private static readonly HashSet<string> BackedUp = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Ostatné databázy, s ktorými otvorená databáza zdieľa materiály a réžie.</summary>
    public static List<string> Others()
    {
        if (AppDb.DbPath is null || IsTestDb(AppDb.DbPath)) return [];
        return AppDb.ListDatabases().Where(p => !IsCurrent(p) && !IsTestDb(p)).ToList();
    }

    public static string NameOf(string dbPath) => Path.GetFileNameWithoutExtension(dbPath);

    /// <summary>Text pre okná materiálov a réžií: kam všade sa zmena zapíše. Prázdny, ak je databáza jediná.</summary>
    public static string Hint()
    {
        var others = Others();
        return others.Count == 0
            ? ""
            : $"Spoločné pre všetky databázy — zmena sa zapíše aj do: {string.Join(", ", others.Select(NameOf))}";
    }

    /// <summary>Zopakuje uložené zmeny v ostatných databázach; ozve sa len vtedy, keď sa to niekde nepodarilo.</summary>
    public static void Sync(IWin32Window owner, IReadOnlyList<CatalogChange> changes)
    {
        if (changes.Count == 0) return;
        var others = Others();
        if (others.Count == 0) return;

        foreach (var path in others.Where(BackedUp.Add))
            AppDb.TryBackup(path); // zlyhanie zálohy zápis neblokuje, rovnako ako pri otvorení databázy

        var failures = CatalogSync.Apply(others, changes);
        if (failures.Count == 0) return;

        MessageBox.Show(owner,
            "Zmenu sa nepodarilo zapísať do všetkých databáz:\n\n" +
            string.Join("\n", failures.Select(f => $"• {NameOf(f.DbPath)}: {f.Message}")) +
            "\n\nV otvorenej databáze je zmena uložená. Rozdiel sa ukáže pri najbližšom otvorení databázy " +
            "a vtedy sa dá zosúladiť.",
            Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    /// <summary>
    /// Výrobky, v ktorých zložení je položka použitá — v otvorenej databáze aj v ostatných. V otvorenej sa
    /// hľadá podľa Id, v ostatných podľa <paramref name="savedName"/>: názvu, pod akým je položka uložená
    /// (nie pod rozpísanou zmenou).
    /// </summary>
    public static ItemUsage FindUsage(KalkulacieDbContext db, CatalogKind kind, int id, string savedName)
    {
        var databases = new List<CatalogUsage>();
        var here = CatalogSync.UsedIn(db, kind, [id]);
        if (here.Count > 0) databases.Add(new CatalogUsage(AppDb.DbPath!, here));

        var (elsewhere, unreadable) = CatalogSync.FindUsage(Others(), kind, savedName);
        databases.AddRange(elsewhere);
        return new ItemUsage(databases, unreadable);
    }

    /// <summary>Rozdiely medzi otvorenou databázou a ostatnými; null, ak sú číselníky rovnaké.</summary>
    public static CatalogComparison? FindDifferences()
    {
        var others = Others();
        if (others.Count == 0) return null;

        var comparison = CatalogSync.Compare([AppDb.DbPath!, .. others]);
        return comparison.InSync ? null : comparison;
    }

    /// <summary>Po otvorení databázy: ak sa materiály a réžie líšia od ostatných databáz, ponúkne zosúladenie.</summary>
    public static void CheckAfterOpen(IWin32Window owner)
    {
        if (FindDifferences() is not { } comparison) return;
        using var form = new CatalogAlignForm(comparison);
        form.ShowDialog(owner);
    }

    /// <summary>
    /// Zjednotí číselníky všetkých porovnávaných databáz; pri rozdieloch platia údaje z <paramref name="winnerPath"/>.
    /// Každá databáza sa najprv zálohuje — bez zálohy sa nezapíše nič.
    /// </summary>
    public static AlignResult Align(CatalogComparison comparison, string winnerPath)
    {
        foreach (var path in comparison.DbPaths)
        {
            if (AppDb.TryBackup(path) is { } error)
                throw new InvalidOperationException($"Databázu „{NameOf(path)}“ sa nepodarilo zálohovať: {error}");
            BackedUp.Add(path);
        }

        // Po vybranej databáze majú prednosť tie, ktoré sa menili neskôr
        var byPriority = comparison.DbPaths
            .OrderByDescending(p => string.Equals(p, winnerPath, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(AppDb.ChangedAt)
            .ToList();
        return CatalogSync.Align(byPriority);
    }

    /// <summary>Databáza, z ktorej nová prázdna databáza prevezme materiály a réžie; null, ak žiadna nie je.</summary>
    public static string? SourceForNewDatabase()
    {
        if (AppDb.DbPath is not null)
            return IsTestDb(AppDb.DbPath) ? null : AppDb.DbPath;

        // Pri štarte ešte nie je otvorená žiadna databáza — vezme sa naposledy zmenená
        return AppDb.ListDatabases().Where(p => !IsTestDb(p)).OrderByDescending(AppDb.ChangedAt).FirstOrDefault();
    }

    private static bool IsCurrent(string path) =>
        string.Equals(Path.GetFullPath(path), AppDb.DbPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>Testovacia databáza (len Debug) je vždy samostatná — vzorové dáta sa nemajú miešať s ostrými.</summary>
    private static bool IsTestDb(string path) =>
#if DEBUG
        string.Equals(Path.GetFullPath(path), Path.GetFullPath(TestData.DbPath), StringComparison.OrdinalIgnoreCase);
#else
        false;
#endif
}
