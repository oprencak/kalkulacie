---
name: aktualizuj-docs
description: Porovná CLAUDE.md a README.md so skutočným stavom kódu projektu Kalkulácie a doplní, čo chýba alebo už neplatí. Použi po pridaní funkcie, okna, entity alebo zmene vzorcov, pred vydaním, a keď používateľ chce aktualizovať dokumentáciu.
---

# Aktualizácia dokumentácie

`CLAUDE.md` je technický opis pre vývoj (a pre Claude), `README.md` je pre používateľa programu a nového
vývojára. Oba sú po slovensky. Kód je pravda — dokumentácia sa prispôsobuje jemu, nie naopak.

## Čo porovnať

| V dokumentácii | So skutočnosťou |
|---|---|
| `CLAUDE.md` → Databázové entity | `src/Kalkulacie.Core/Entities/*.cs`, `DbSet`-y v `KalkulacieDbContext` |
| `CLAUDE.md` → Cenové vzorce, predvolené koeficienty | `Calculations/PriceCalculator.cs`, `Entities/PricingSettings.cs` |
| `CLAUDE.md` → tabuľka WinForms formulárov | `src/Kalkulacie.App/Forms/*Form.cs` (každé okno má riadok, žiadny riadok bez súboru) |
| `CLAUDE.md` → Technický stack, Publish | `global.json`, `*.csproj` (verzie .NET a EF Core, nastavenia publishu) |
| `CLAUDE.md` → Zálohy, Aktualizácia v aplikácii | `AppDb.cs`, `Update/Updater.cs` |
| `CLAUDE.md` → Vydanie novej verzie | `release.ps1` (parametre, kroky) |
| `README.md` → Čo program vie, Návod na používanie | položky hlavného menu v `MainForm.Designer.cs`, tlačidlá okien |
| `README.md` → Ako sa počíta cena | rovnaké vzorce a čísla ako v `CLAUDE.md` |
| `README.md` → obrázky `docs/*.png` | aktuálny vzhľad okien (skill `spusti-app`) |
| príkazy v oboch súboroch | naozaj fungujú (cesty k projektom, názvy profilov, prepínače) |

Rýchly zoznam okien a entít na porovnanie:

```powershell
Get-ChildItem src\Kalkulacie.App\Forms\*.cs -Exclude *.Designer.cs | ForEach-Object BaseName
Get-ChildItem src\Kalkulacie.Core\Entities\*.cs | ForEach-Object BaseName
git log --no-merges --format='%s' -15
```

## Ako písať

- Dopĺňaj do existujúcich častí a tabuliek v rovnakom štýle; nové nadpisy len pre naozaj novú oblasť.
- `CLAUDE.md` opisuje, čo z kódu nie je hneď vidno: prečo je to tak, čo sa nesmie, kde čo je. Neprepisuj
  doň kód ani históriu zmien — tá je v gite.
- `README.md` hovorí jazykom používateľa: čo stlačiť a čo sa stane. Žiadne názvy tried v návode.
- Časť „Čo TU NECHCEME“ v `CLAUDE.md` je rozhodnutie používateľa — nemeň ju bez jeho pokynu.
- Vzorce a predvolené koeficienty musia byť v oboch súboroch rovnaké a zhodné s `PricingSettings`.

## Výsledok

Uprav súbory a používateľovi vypíš, čo si doplnil, čo si opravil a čo si nevedel rozhodnúť (rozpor, kde
nie je jasné, či je chyba v kóde alebo v dokumentácii — ten nechaj na neho).
