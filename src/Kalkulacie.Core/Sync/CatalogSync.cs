using Kalkulacie.Core.Entities;
using Kalkulacie.Core.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Kalkulacie.Core.Sync;

public enum CatalogKind
{
    Material,
    Operation,
}

/// <summary>Položka spoločného číselníka. Réžia nemá jednotku a <see cref="Price"/> je pri nej sadzba.</summary>
public sealed record CatalogItem(CatalogKind Kind, string Name, string? Unit, decimal Price)
{
    /// <summary>Rovnaká jednotka aj cena (jednotka bez ohľadu na veľkosť písmen a okrajové medzery).</summary>
    public bool SameValue(CatalogItem other) =>
        Price == other.Price &&
        string.Equals((Unit ?? "").Trim(), (other.Unit ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Zmena položky v jednej databáze, ktorú treba zopakovať v ostatných.
/// Nová položka nemá <see cref="OriginalName"/>, zmazaná nemá <see cref="Item"/>.
/// </summary>
public sealed record CatalogChange(CatalogKind Kind, string? OriginalName, CatalogItem? Item);

/// <summary>Databáza, do ktorej sa nepodarilo zapísať alebo z nej čítať (alebo len čiastočne).</summary>
public sealed record SyncFailure(string DbPath, string Message);

/// <summary>Jedna položka, ktorá nie je vo všetkých databázach rovnaká. Hodnoty sú v poradí databáz, null = chýba.</summary>
public sealed record CatalogDifference(CatalogKind Kind, string Name, IReadOnlyList<CatalogItem?> Values)
{
    public bool MissingSomewhere => Values.Any(v => v is null);

    /// <summary>Databázy, ktoré položku majú, sa nezhodnú na cene alebo jednotke.</summary>
    public bool ValuesDiffer
    {
        get
        {
            var first = Values.First(v => v is not null)!;
            return Values.Any(v => v is not null && !v.SameValue(first));
        }
    }
}

public sealed record CatalogComparison(
    IReadOnlyList<string> DbPaths, IReadOnlyList<CatalogDifference> Differences, IReadOnlyList<SyncFailure> Unreadable)
{
    public bool InSync => Differences.Count == 0;
}

/// <summary>Výrobok, v ktorého zložení je položka použitá; <see cref="Rows"/> = počet riadkov zloženia s ňou.</summary>
public sealed record ProductUsage(string Product, CalculationMode Mode, int Rows);

/// <summary>Výrobky jednej databázy, ktoré položku používajú.</summary>
public sealed record CatalogUsage(string DbPath, IReadOnlyList<ProductUsage> Products);

public sealed record AlignedDatabase(string DbPath, int Added, int Updated);

public sealed record AlignResult(IReadOnlyList<AlignedDatabase> Databases, IReadOnlyList<SyncFailure> Failures);

/// <summary>
/// Materiály a réžie sú spoločné pre všetky databázy v priečinku: každá databáza má vlastnú kópiu
/// a táto trieda ich drží rovnaké. Položky sa medzi databázami párujú podľa názvu (<see cref="Key"/>),
/// preto musí byť názov v rámci databázy jedinečný.
/// Číta a zapisuje len tabuľky, ktoré sa od prvej migrácie nezmenili, takže ostatné databázy
/// nemusia byť zmigrované na aktuálnu schému.
/// </summary>
public static class CatalogSync
{
    /// <summary>Kľúč na párovanie položiek medzi databázami — bez ohľadu na veľkosť písmen a okrajové medzery.</summary>
    public static string Key(string name) => name.Trim().ToUpperInvariant();

    public static CatalogItem ItemOf(Material material) =>
        new(CatalogKind.Material, material.Name, material.Unit, material.Price);

    public static CatalogItem ItemOf(Operation operation) =>
        new(CatalogKind.Operation, operation.Name, null, operation.Rate);

    /// <summary>
    /// Neuložené zmeny materiálov a réžií v kontexte. Volať tesne pred <c>SaveChanges</c> —
    /// po uložení už kontext pôvodné názvy nepozná.
    /// </summary>
    public static List<CatalogChange> CollectChanges(KalkulacieDbContext db)
    {
        db.ChangeTracker.DetectChanges();
        var changes = new List<CatalogChange>();

        foreach (var entry in db.ChangeTracker.Entries<Material>())
            Add(entry.State, entry.Property(m => m.Name).OriginalValue, ItemOf(entry.Entity));
        foreach (var entry in db.ChangeTracker.Entries<Operation>())
            Add(entry.State, entry.Property(o => o.Name).OriginalValue, ItemOf(entry.Entity));

        return changes;

        void Add(EntityState state, string originalName, CatalogItem item)
        {
            switch (state)
            {
                case EntityState.Added:
                    changes.Add(new CatalogChange(item.Kind, null, item));
                    break;
                case EntityState.Modified:
                    changes.Add(new CatalogChange(item.Kind, originalName, item));
                    break;
                case EntityState.Deleted:
                    changes.Add(new CatalogChange(item.Kind, originalName, null));
                    break;
            }
        }
    }

    /// <summary>
    /// Zopakuje zmeny v zadaných databázach. Každá databáza sa zapíše naraz (alebo vôbec);
    /// zlyhanie jednej nezastaví ostatné. Vráti databázy, v ktorých sa zmena nepodarila.
    /// Zmazaná položka sa odstráni aj zo zložení výrobkov, ktoré ju používajú — používateľ ich pred
    /// mazaním videl a potvrdil (<see cref="FindUsage"/>).
    /// </summary>
    public static List<SyncFailure> Apply(IEnumerable<string> dbPaths, IReadOnlyList<CatalogChange> changes)
    {
        var failures = new List<SyncFailure>();
        if (changes.Count == 0) return failures;

        foreach (var path in dbPaths)
        {
            try
            {
                using var db = Open(path);
                var catalog = new DbCatalog(db);
                // Riadky zloženia sa mažú hneď, nie až v SaveChanges — transakcia drží zápis databázy pokope
                using var transaction = db.Database.BeginTransaction();

                // Najprv mazanie, potom zmeny a nakoniec nové položky — aby sa uvoľnený názov dal hneď použiť.
                foreach (var change in changes.Where(c => c.Item is null))
                    catalog.Delete(change.Kind, change.OriginalName!);
                foreach (var change in changes.Where(c => c.Item is not null).OrderBy(c => c.OriginalName is null))
                    catalog.Upsert(change.Item!, change.OriginalName);

                db.SaveChanges();
                transaction.Commit();
            }
            catch (Exception ex)
            {
                failures.Add(new SyncFailure(path, Describe(ex)));
            }
        }

        return failures;
    }

    /// <summary>
    /// Databázy, v ktorých je položka s daným názvom použitá v zložení, s výrobkami, ktoré ju používajú.
    /// Databázy, ktoré sa nepodarilo prečítať, vráti zvlášť — použitie v nich nie je známe.
    /// </summary>
    public static (List<CatalogUsage> Usage, List<SyncFailure> Unreadable) FindUsage(
        IEnumerable<string> dbPaths, CatalogKind kind, string name)
    {
        var usage = new List<CatalogUsage>();
        var unreadable = new List<SyncFailure>();
        foreach (var path in dbPaths)
        {
            try
            {
                using var db = Open(path);
                var products = new DbCatalog(db).UsedIn(kind, name);
                if (products.Count > 0) usage.Add(new CatalogUsage(path, products));
            }
            catch (Exception ex)
            {
                unreadable.Add(new SyncFailure(path, Describe(ex)));
            }
        }
        return (usage, unreadable);
    }

    /// <summary>Výrobky, v ktorých zložení sú položky so zadanými Id, zoradené podľa názvu.</summary>
    public static List<ProductUsage> UsedIn(KalkulacieDbContext db, CatalogKind kind, List<int> ids) =>
        RowsWith(db, kind, ids)
            .Select(r => new { r.ProductId, r.Product.Name, r.Product.Mode })
            .AsEnumerable()
            .GroupBy(r => r.ProductId)
            .Select(g => new ProductUsage(g.First().Name, g.First().Mode, g.Count()))
            .OrderBy(u => u.Product, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>
    /// Riadky zloženia s položkami so zadanými Id. Dotazy nad nimi smú použiť len stĺpce z prvej migrácie
    /// (nie napr. <see cref="CompositionRow.Position"/>) — cudzia databáza nemusí byť zmigrovaná.
    /// </summary>
    private static IQueryable<CompositionRow> RowsWith(KalkulacieDbContext db, CatalogKind kind, List<int> ids) =>
        kind == CatalogKind.Material
            ? db.CompositionRows.Where(r => r.MaterialId != null && ids.Contains(r.MaterialId.Value))
            : db.CompositionRows.Where(r => r.OperationId != null && ids.Contains(r.OperationId.Value));

    /// <summary>Porovná číselníky zadaných databáz. Nečitateľné databázy vynechá a vráti ich zvlášť.</summary>
    public static CatalogComparison Compare(IEnumerable<string> dbPaths)
    {
        var readable = new List<string>();
        var catalogs = new List<Dictionary<(CatalogKind, string), CatalogItem>>();
        var unreadable = new List<SyncFailure>();
        foreach (var path in dbPaths)
        {
            try
            {
                catalogs.Add(ReadItems(path));
                readable.Add(path);
            }
            catch (Exception ex)
            {
                unreadable.Add(new SyncFailure(path, Describe(ex)));
            }
        }

        var differences = new List<CatalogDifference>();
        foreach (var key in catalogs.SelectMany(c => c.Keys).Distinct())
        {
            var values = catalogs.Select(c => c.GetValueOrDefault(key)).ToList();
            var first = values.First(v => v is not null)!;
            if (values.Any(v => v is null || !v.SameValue(first)))
                differences.Add(new CatalogDifference(first.Kind, first.Name, values));
        }

        // Najprv položky s rozdielnou cenou — tie menia ceny výrobkov; chýbajúce sa len doplnia
        differences = differences.OrderByDescending(d => d.ValuesDiffer).ThenBy(d => d.Kind)
            .ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        return new CatalogComparison(readable, differences, unreadable);
    }

    /// <summary>
    /// Zjednotí číselníky zadaných databáz: každá bude mať všetky položky a pri rozdieloch platí
    /// hodnota z prvej databázy v poradí, ktorá položku má. Nič sa nemaže.
    /// </summary>
    public static AlignResult Align(IReadOnlyList<string> dbPathsByPriority)
    {
        var items = new Dictionary<(CatalogKind, string), CatalogItem>();
        foreach (var path in dbPathsByPriority)
        {
            foreach (var (key, item) in ReadItems(path))
                items.TryAdd(key, item);
        }

        var aligned = new List<AlignedDatabase>();
        var failures = new List<SyncFailure>();
        foreach (var path in dbPathsByPriority)
        {
            try
            {
                aligned.Add(WriteItems(path, items.Values));
            }
            catch (Exception ex)
            {
                failures.Add(new SyncFailure(path, Describe(ex)));
            }
        }
        return new AlignResult(aligned, failures);
    }

    /// <summary>Doplní do cieľovej databázy číselníky zo zdrojovej (napr. do práve vytvorenej prázdnej).</summary>
    public static void Copy(string sourceDbPath, string targetDbPath) =>
        WriteItems(targetDbPath, ReadItems(sourceDbPath).Values);

    private static Dictionary<(CatalogKind, string), CatalogItem> ReadItems(string path)
    {
        using var db = Open(path);
        var items = new Dictionary<(CatalogKind, string), CatalogItem>();
        // Pri duplicitnom názve v jednej databáze platí položka s nižším Id
        foreach (var material in db.Materials.AsNoTracking().OrderBy(m => m.Id))
            items.TryAdd((CatalogKind.Material, Key(material.Name)), ItemOf(material));
        foreach (var operation in db.Operations.AsNoTracking().OrderBy(o => o.Id))
            items.TryAdd((CatalogKind.Operation, Key(operation.Name)), ItemOf(operation));
        return items;
    }

    private static AlignedDatabase WriteItems(string path, IEnumerable<CatalogItem> items)
    {
        using var db = Open(path);
        var catalog = new DbCatalog(db);
        foreach (var item in items)
            catalog.Upsert(item, null);

        var entries = db.ChangeTracker.Entries().ToList();
        var result = new AlignedDatabase(path,
            entries.Count(e => e.State == EntityState.Added), entries.Count(e => e.State == EntityState.Modified));
        db.SaveChanges();
        return result;
    }

    /// <summary>Existujúci súbor, bez združovania spojení — aby cudzia databáza neostala po zápise zamknutá.</summary>
    private static KalkulacieDbContext Open(string path)
    {
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false,
        };
        return new KalkulacieDbContext(
            new DbContextOptionsBuilder<KalkulacieDbContext>().UseSqlite(connection.ConnectionString).Options);
    }

    private static string Describe(Exception ex) => (ex.InnerException ?? ex).Message;

    /// <summary>Materiály a réžie jednej databázy, vyhľadateľné podľa názvu.</summary>
    private sealed class DbCatalog
    {
        private readonly KalkulacieDbContext _db;
        private readonly Dictionary<(CatalogKind, string), List<object>> _byKey = [];

        public DbCatalog(KalkulacieDbContext db)
        {
            _db = db;
            foreach (var material in db.Materials.OrderBy(m => m.Id))
                Index(CatalogKind.Material, material.Name, material);
            foreach (var operation in db.Operations.OrderBy(o => o.Id))
                Index(CatalogKind.Operation, operation.Name, operation);
        }

        private void Index(CatalogKind kind, string name, object entity)
        {
            if (!_byKey.TryGetValue((kind, Key(name)), out var entities))
                _byKey[(kind, Key(name))] = entities = [];
            entities.Add(entity);
        }

        /// <summary>
        /// Nastaví položku podľa <paramref name="item"/>. Hľadá ju pod novým názvom, potom pod pôvodným
        /// (premenovanie); ak v databáze nie je, pridá ju.
        /// </summary>
        public void Upsert(CatalogItem item, string? originalName)
        {
            var key = (item.Kind, Key(item.Name));
            if (!_byKey.TryGetValue(key, out var entities) && originalName is not null &&
                _byKey.Remove((item.Kind, Key(originalName)), out entities))
            {
                _byKey[key] = entities;
            }

            if (entities is null)
            {
                object created = item.Kind == CatalogKind.Material ? new Material() : new Operation();
                Write(created, item);
                _db.Add(created);
                _byKey[key] = [created];
                return;
            }

            foreach (var entity in entities)
                Write(entity, item);
        }

        /// <summary>
        /// Zmaže položku aj riadky zloženia, ktoré ju používajú. Riadky sa mažú hneď (bez načítania —
        /// načítanie by čítalo aj stĺpce, ktoré nezmigrovaná databáza nemá), preto volať v transakcii.
        /// </summary>
        public void Delete(CatalogKind kind, string name)
        {
            if (!_byKey.Remove((kind, Key(name)), out var entities)) return;

            RowsWith(_db, kind, Ids(entities)).ExecuteDelete();
            _db.RemoveRange(entities);
        }

        public List<ProductUsage> UsedIn(CatalogKind kind, string name) =>
            _byKey.TryGetValue((kind, Key(name)), out var entities)
                ? CatalogSync.UsedIn(_db, kind, Ids(entities))
                : [];

        private static List<int> Ids(List<object> entities) =>
            entities.Select(e => e is Material material ? material.Id : ((Operation)e).Id).ToList();

        private static void Write(object entity, CatalogItem item)
        {
            switch (entity)
            {
                case Material material:
                    material.Name = item.Name;
                    material.Unit = item.Unit;
                    material.Price = item.Price;
                    break;
                case Operation operation:
                    operation.Name = item.Name;
                    operation.Rate = item.Price;
                    break;
            }
        }
    }
}
