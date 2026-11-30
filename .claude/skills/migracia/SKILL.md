---
name: migracia
description: Zmena databázovej schémy v projekte Kalkulácie — úprava entity, vytvorenie EF Core migrácie, kontrola vygenerovaného kódu a skúška na kópii skutočnej databázy. Použi pri každej zmene entít, DbContextu alebo pri práci s migráciami.
argument-hint: "[NazovMigracie]"
---

# Zmena schémy a migrácia

Používateľské databázy sa migrujú samy pri otvorení (`AppDb.Open`). Chybná migrácia teda poškodí ostré dáta
na cudzom počítači, kde ju už nik neopraví ručne. Záchranou je len záloha v `data\zalohy`, ktorá vzniká tesne
pred migráciou.

## Pravidlá

- Schéma sa mení **len migráciami**. Žiadny `EnsureDeleted`, `EnsureCreated`, ani reset databázy.
- Vydanú migráciu už nemeň ani nemaž — oprav ju ďalšou migráciou. Vydaná je, ak je v niektorom tagu:
  `git tag --contains $(git log -1 --format=%H -- src/Kalkulacie.Core/Migrations/<súbor>.cs)`.
- Do entít nepatria `source_table`, `legacy_*`, `created_at`, `updated_at`.
- `decimal` stĺpce majú `HasColumnType("TEXT")`, enumy `HasConversion<string>()` — pozri `KalkulacieDbContext`.
  SQLite preto nevie `decimal` v SQL triediť ani sčitovať; také výpočty rob v pamäti.
- Nový povinný stĺpec potrebuje v migrácii `defaultValue`, inak migrácia na neprázdnej tabuľke zlyhá.

## Postup

1. Uprav entitu v `src/Kalkulacie.Core/Entities` a mapovanie v `KalkulacieDbContext.OnModelCreating`.

2. Vytvor migráciu (názov v PascalCase, sloveso + čo: `AddEditionHiddenColumns`):

   ```powershell
   dotnet tool restore
   dotnet ef migrations add NazovMigracie --project src/Kalkulacie.Core --startup-project src/Kalkulacie.App
   ```

   Vedľa vznikne `design-time.db` — je v `.gitignore`, netreba ho riešiť.

3. Prečítaj vygenerované `Up()` a `Down()`. Hľadaj:
   - `DropColumn`, `DropTable` — stratia sa dáta? Ak sa majú preniesť inam, dopíš `migrationBuilder.Sql(...)`
     **pred** zmazaním.
   - premenovanie, ktoré EF pochopil ako zmazanie + pridanie — prepíš na `RenameColumn` / `RenameTable`.
   - zmeny, ktoré SQLite robí prestavbou celej tabuľky (zmena typu, zmazanie stĺpca) — over, že v novej
     tabuľke ostali indexy a cudzie kľúče.
   - `InsertData` / `UpdateData` nad `PricingSettings` — nesmie používateľovi prepísať jeho koeficienty.

   SQL, ktoré sa naozaj vykoná, ukáže:

   ```powershell
   dotnet ef migrations script <PredoslaMigracia> NazovMigracie --project src/Kalkulacie.Core --startup-project src/Kalkulacie.App
   ```

4. Vyskúšaj na **kópii** skutočnej databázy — nikdy nie na origináli. Zdroj: `publish\data\*.db` alebo
   `data\zalohy\*.db` v hlavnom checkoute; kópiu daj mimo repozitára (scratchpad).

   ```powershell
   Copy-Item <cesta>\Cennik.db $kopia
   dotnet ef database update --project src/Kalkulacie.Core --startup-project src/Kalkulacie.App --connection "Data Source=$kopia"
   ```

   Potom na kópii over počty riadkov v dotknutých tabuľkách pred a po a to, že sa hodnoty zachovali.
   Ak skutočná databáza nie je po ruke, povedz to — skúška na `Test.db` so vzorovými dátami ju nenahrádza.

5. Over, že model a migrácie sedia:

   ```powershell
   dotnet ef migrations has-pending-model-changes --project src/Kalkulacie.Core --startup-project src/Kalkulacie.App
   ```

6. Dotiahni zvyšok:
   - `src/Kalkulacie.App/TestData.cs` — vzorové dáta pre nové polia alebo entitu.
   - `src/Kalkulacie.Import/Program.cs` — import vytvára databázu od nuly, nové povinné polia musí naplniť.
   - `CLAUDE.md`, časť „Databázové entity“.
   - Spusti aplikáciu v testovacom profile (skill `spusti-app`) a prejdi dotknuté okná.

## Vrátenie nevydanej migrácie

```powershell
dotnet ef migrations remove --project src/Kalkulacie.Core --startup-project src/Kalkulacie.App
```

Len pre poslednú a ešte nevydanú migráciu. `Test.db`, na ktorú sa už aplikovala, potom zmaž — aplikácia ju
vytvorí nanovo.

## Čo povedať používateľovi

Po migrácii staršia verzia programu databázu nemusí otvoriť. Patrí to do poznámok k vydaniu (skill `vydanie`).
