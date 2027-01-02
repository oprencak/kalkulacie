# Kalkulacie

Prepis starej FoxPro aplikácie (C:\dev\duri) do .NET WinForms.
Pôvodná aplikácia: cenník/kalkulačný systém pre výrobnú firmu, v prevádzke od roku 1997.

## Čo aplikácia robí

Kalkulácia nákladovej ceny výrobku zo zloženia (BOM — bill of materials):
- Evidencia **materiálov** (vstupy, suroviny) s jednotkovými cenami
- Evidencia **réžií / práce** (operácie) so sadzbami
- Evidencia **výrobkov** v dvoch módoch: `Manual` (ručná výroba) a `Automatic` (strojová výroba)
- Každý výrobok má **zloženie** — zoznam riadkov (materiál alebo réžia)
- Automatický výpočet ceny podľa vzorcov z pôvodného FoxPro; popri nej **Cena II** (druhý spôsob výpočtu)
- **Tlačové zostavy** — aktuálny cenník (tlač, náhľad, export) a **uložené zostavy** (cenník uchovaný k dátumu)

## Technický stack

| | |
|---|---|
| UI | WinForms (.NET 10, `net10.0-windows`; SDK v `global.json`) |
| Databáza | SQLite — `*.db` v priečinku `data\` vedľa `Kalkulacie.App.exe` (viac DB → výber pri štarte, zmena v hlavnom menu; `AppDb.cs`) |
| ORM | EF Core 10 (code-first, inkrementálne migrácie; verzie balíkov pevné, nie `*`) |
| Distribúcia | jeden samostatný exe (self-contained, bez inštalácie), aktualizácia z GitHub Releases |

Projekty:
- `src/Kalkulacie.Core` — entity, DbContext, cenové vzorce
- `src/Kalkulacie.App` — WinForms formuláre
- `src/Kalkulacie.Import` — konzolový import z FoxPro DBF do novej SQLite DB (vlastný DBF reader v `Dbf/`)

Nastavenia mimo databázy sú v malých textových súboroch v `data\`: `posledna-db.txt` (naposledy otvorená DB,
`AppDb`) a `zvacsenie.txt` (zväčšenie rozhrania, `UiZoom`).

Zálohy: pri každom otvorení DB sa pred migráciou uloží kópia do `data\zalohy\<db>_<yyyyMMdd_HHmmss>.db`
(len ak sa DB od poslednej zálohy zmenila; drží sa posledných 10 na databázu) — `AppDb.Backup`.
`Migrate()` sa volá len pri čakajúcich migráciách — od EF Core 9 totiž vždy zapíše do DB (zámok migrácií),
čím by sa zmenil čas súboru a pri každom štarte by vznikla nová záloha.

## Spoločné materiály a réžie

Materiály a réžie majú byť vo všetkých databázach v `data\` rovnaké — zoznam aj ceny (požiadavka klienta).
Výrobky, uložené zostavy a koeficienty ostávajú v každej databáze vlastné. Každá databáza má naďalej svoju
kópiu tabuliek `Materials` a `Operations`; rovnaké ich drží aplikácia, nie schéma (zámerne — jeden spoločný
súbor by znamenal zlúčenie databáz a koniec záloh, obnovy a mazania po jednej).

- Logika: `src/Kalkulacie.Core/Sync/CatalogSync.cs`; napojenie na aplikáciu `src/Kalkulacie.App/SharedCatalog.cs`.
- Položky sa medzi databázami párujú **podľa názvu** (`CatalogSync.Key` — bez ohľadu na veľkosť písmen
  a okrajové medzery), nie podľa Id. Názov preto musí byť v databáze jedinečný — kontroluje sa pri uložení.
- **Pri uložení** (`MaterialsForm`, `OperationsForm`): zmeny sa zozbierajú pred `SaveChanges`
  (`CatalogSync.CollectChanges` — potom už kontext nepozná pôvodné názvy) a zopakujú sa v ostatných
  databázach: zmena, premenovanie, pridanie aj zmazanie. Hláška je len pri zlyhaní.
- **Mazanie**: položka sa zmaže vo všetkých databázach. Ak je použitá v zložení, `DeleteItemForm` najprv
  vypíše, v ktorých databázach a výrobkoch (`SharedCatalog.FindUsage`); po potvrdení sa zmaže aj s riadkami
  zloženia, ktoré ju používajú — v otvorenej databáze vo formulári, v ostatných v `CatalogSync.Apply`
  (tam `ExecuteDelete` v transakcii: načítanie riadkov by čítalo `Position`, ktorý nezmigrovaná databáza nemá).
- **Pri otvorení databázy** (štart aj „Zmeniť databázu“) sa číselníky porovnajú s ostatnými; pri rozdieloch
  sa ukáže `CatalogAlignForm`. Používateľ vyberie databázu, ktorej údaje platia (predvolená je naposledy
  zmenená — `AppDb.ChangedAt`); ostatné sa prepíšu, chýbajúce položky sa doplnia všade, nič sa nemaže.
  Pred zosúladením sa každá databáza zálohuje, bez zálohy sa nezapíše nič.
- **Nová databáza** dostane číselníky hneď pri vytvorení (`AppDb.Create`). Databáza obnovená zo zálohy má
  čas zálohy, aby sa pri zosúladení neponúkla ako najnovšia.
- Ostatné databázy sa pri zápise **nemigrujú**: číta a zapisuje sa len do `Materials`, `Operations`,
  `CompositionRows` (použitie, mazanie riadkov) a číta sa `Products` (názov a typ pri použití); stĺpce
  použité v `CatalogSync` sú od prvej migrácie rovnaké.
  Zmena týchto tabuliek = prehodnotiť `CatalogSync`.
- Pred prvým zápisom do inej databázy v danom behu programu sa spraví jej záloha (`AppDb.TryBackup`).
- Testovacia `Test.db` (Debug) je vždy samostatná — nezdieľa nič a ostatné databázy ju ignorujú.

## Databázové entity (čisté, bez legacy polí)

```
Material    Id, Name, Unit?, Price
Operation   Id, Name, Rate
Product     Id, Name, Mode (Manual/Automatic)
CompositionRow  Id, ProductId, RowType, Position, MaterialId?, DimensionA?, DimensionB?,
                OperationId?, Quantity
PricingSettings Id (=1), AreaMaterialManual, AreaMaterialAutomatic, PieceMaterial,
                MarginManual, MarginAutomatic, RoundingDecimals?,
                PriceIILaborCoefficient, PriceIITransport, PriceIICashPayment
CalculationEdition         Id, Name, Date, Note, Revision, HiddenColumns
CalculationEditionProduct  CalculationEditionId, ProductId, ProductName, Calculation
```

- `Position` — poradie riadku v zložení výrobku (1..n); mení sa tlačidlami Hore/Dole v detaile výrobku.
- `Quantity` pri réžii znamená **počet kusov**, ktorým sa delí sadzba (vo FoxPro `POCET_KS`, „Počet kusov“).
- `CalculationEdition` je **uložená zostava** (v rozhraní „Uložené zostavy“): cenník zmrazený k dátumu.
  `Calculation` je JSON so `SavedCalculation` (súhrn, riadky a koeficienty v čase výpočtu) — nové polia v ňom
  musia byť nepovinné (`null` = staršia zostava ich nemá, napr. `PriceSummary.PriceII`).
  `HiddenColumns` = kľúče stĺpcov vypnutých v tlači a exporte (`PriceListForm`, kľúče nemeniť).

Migrácie: `src/Kalkulacie.Core/Migrations/`

## Cenové vzorce (z FoxPro KALK.PRG)

```
R(x) = zaokrúhlenie na RoundingDecimals miest, polovice od nuly (null = bez zaokrúhlenia)

Materiál — plošný (DimensionA != 0 && DimensionB != 0):
  Manual:     cost = R(A × B × AreaMaterialManual    × Price × Qty)     [1.15]
  Automatic:  cost = R(A × B × AreaMaterialAutomatic × Price × Qty)     [1.05]

Materiál — kusový:
  cost = R(Price × Qty × PieceMaterial)                                 [1.03]

Réžia/práca:
  cost = R(Rate / Qty)

Súhrn:
  UVN = R(sum(material_costs) + sum(operation_costs))
  Manual:     BasePrice = R(UVN × MarginManual)                         [1.15]
  Automatic:  BasePrice = R(UVN × MarginAutomatic)                      [1.08]

Cena II (nie je z FoxPro; rovnaká pre oba typy výroby, prirážka k UVN sa do nej nepočíta):
  LaborII = R(sum(operation_costs) × PriceIILaborCoefficient)           [1]
  UvnII   = R(sum(material_costs) + LaborII)
  Transport   = R(UvnII × PriceIITransport)                             [0]
  CashPayment = R(UvnII × PriceIICashPayment)                           [0]
  PriceII = R(UvnII + Transport + CashPayment)
```

Koeficienty a zaokrúhľovanie nie sú v kóde natvrdo — sú v tabuľke `PricingSettings` (jediný riadok, Id = 1,
v každej databáze zvlášť). V hranatých zátvorkách sú predvolené hodnoty z FoxPro; zaokrúhľuje sa predvolene
na 3 miesta, rovnako ako `ROUND(...,3)` v origináli. Načítanie: `db.GetPricingSettings()`.
Doprava a platba v hotovosti sú percentá z UVN II, každé počítané samostatne (nie jedno z druhého); môžu byť
záporné. V DB sú ako podiel (0.05 = 5 %), nie ako násobok 1.05 ako ostatné prirážky — 0 = nepripočíta sa nič.
Predvolené hodnoty Ceny II sú neutrálne — bez nastavenia sa rovná súčtu materiálu a práce.

Implementácia: `src/Kalkulacie.Core/Calculations/PriceCalculator.cs`
(`RowCost` = náklad jedného riadku, `Calculate` = súhrn výrobku vrátane `PriceII`, `CalculatePriceII` = samotná
Cena II; všetky berú `PricingSettings`)

Ceny sa neukladajú, vždy sa počítajú — zmena koeficientu sa hneď prejaví vo všetkých výrobkoch.
Výrobok má dve ceny: `BasePrice` (vzorec z FoxPro, v rozhraní „Cena“) a `PriceII` („Cena II“).
Pôvodné FoxPro ceny „+8 %“ a „+16 %“ boli zámerne zrušené — inú prirážku si používateľ nastaví v koeficientoch.

## WinForms formuláre

| Formulár | Súbor |
|---|---|
| Úvodná obrazovka pri štarte | `Forms/SplashForm` |
| Hlavné menu — na šírku: hlavička (vpravo v nej ponuka novej verzie), dva stĺpce kariet, pätka s databázou a zväčšením | `Forms/MainForm` |
| Výber / vytvorenie / mazanie databázy | `Forms/DatabasePickerForm` |
| Jednorazové zosúladenie materiálov a réžií medzi databázami (po otvorení databázy, ak sa líšia) | `Forms/CatalogAlignForm` |
| Zoznam materiálov (CRUD, hľadanie; zmeny sa zapisujú do všetkých databáz) | `Forms/MaterialsForm` |
| Zoznam réžií (CRUD, hľadanie; zmeny sa zapisujú do všetkých databáz) | `Forms/OperationsForm` |
| Kde sa materiál / réžia používa | `Forms/UsageForm` |
| Potvrdenie vymazania použitého materiálu / réžie — zoznam databáz a výrobkov, z ktorých zloženia sa odstráni | `Forms/DeleteItemForm` |
| Zoznam výrobkov (filter typu, hľadanie) | `Forms/ProductsForm` |
| Kopírovanie výrobku | `Forms/CloneProductForm` |
| Detail výrobku + zloženie + dve karty s rozpisom ceny (Cena, Cena II — `Forms/PriceBreakdownPanel`), tlačidlo Tlačiť… | `Forms/ProductDetailForm` |
| Tlač výrobku — náhľad tlačového listu (strany A4 pod sebou na šírku okna) a tlač | `Forms/ProductPrintForm` |
| Riadok zloženia — materiál (vľavo hľadanie + zoznam, vpravo hodnoty) | `Forms/MaterialRowForm` |
| Riadok zloženia — réžia (vľavo hľadanie + zoznam, vpravo počet kusov) | `Forms/OperationRowForm` |
| Tlačové zostavy — aktuálny cenník alebo uložená zostava, vždy jeden typ výroby (prepínač Ručné / Automat, bez „Všetky“): hľadanie, tlač (veľa stĺpcov = predvolene na šírku), HTML náhľad stránkovaný rovnako ako tlač (`MeasurePage`), export CSV, výber stĺpcov vrátane rozpisu Ceny II | `Forms/PriceListForm` |
| Zoznam uložených zostáv (hľadanie, kópia, mazanie) | `Forms/CalculationEditionsForm` |
| Uložená zostava: výrobky, prepočet s porovnaním cien, rozpis a koeficienty výrobku (`Forms/CoefficientsPanel`) | `Forms/CalculationEditionForm` |
| Výber výrobkov do uloženej zostavy | `Forms/EditionProductPickerForm` |
| Koeficienty cenových vzorcov — skupiny v dvoch stĺpcoch jednej tabuľky (všetko v percentách: prirážky, koeficient práce Ceny II, jej doprava a platba v hotovosti; nápoveda: texty pod nadpismi, ikona ⓘ / F1 / „?“ v titulku) | `Forms/PricingSettingsForm` |
| Ponuka novej verzie (poznámky, sťahovanie) | `Forms/UpdateForm` |

Verzia a ikona:
- Verzia je `<Version>` v `Kalkulacie.App.csproj`; zobrazuje sa dole v hlavnom menu (`AppInfo.Version`).
  Pri každom vydaní (publish) ju treba zvýšiť.
- Ikona `src/Kalkulacie.App/palma.ico` je ikona exe aj všetkých okien — každý formulár dedí z `Forms/AppForm`.

Vzhľad:
- Jednotný vzhľad je v `Forms/Theme.cs` (farby, zaoblené tlačidlá, tabuľky, zoznamy). `AppForm.OnLoad` ho aplikuje
  na všetky ovládacie prvky okna — formuláre samy farby ani štýl tlačidiel nenastavujú, berú ich z `Theme`.
- Hlavné tlačidlo okna (plná farba) je `AcceptButton`, alebo sa označí cez `Theme.Primary(button)`.
- Veľkosť písma ostáva Segoe UI 9 — rozloženie okien (pevné súradnice) je na ňu počítané.
- Okná sú orientované na šírku (širšie než vyššie, približne 16:10 a viac) — monitory sú širokouhlé.
  Veľa obsahu sa preto delí do stĺpcov vedľa seba, nie pod seba (hlavné menu, Koeficienty, riadky zloženia).
- Položky hlavného menu sú `Forms/NavButton` (karta s ikonou zo Segoe MDL2 Assets, názvom a popisom).

Zväčšenie rozhrania (`UiZoom`, 100–200 %, nastavuje sa v pätke hlavného menu alebo Ctrl + / Ctrl − / Ctrl 0):
- Formuláre sa stavajú vždy pre 100 % a o zväčšení nevedia. `AppForm.OnLoad` okno zväčší celé naraz:
  `Scale` rovnakým pomerom na šírku aj výšku a potom písmo okna aj prvkov s vlastným písmom (`Theme.Zoomed`).
  Poradie je dôležité — pri opačnom tlačidlá s `AutoSize` narastú dvakrát.
- Vlastné kreslenie (`ICustomPainted`, hlavička menu, úvodná obrazovka) si berie mierku z `Theme.Scale(control)`
  (DPI × zväčšenie) a písmo z `Theme.ScaledFont(...)` — pri každom kreslení, nie do `static readonly`.
  Rozmery, ktoré sa nastavujú až po načítaní okna (výšky riadkov, okraje v `Theme`), idú cez `UiZoom.Px`.
- Zmena zväčšenia otvorí hlavné menu nanovo (`Program.OpenMainForm`, `ApplicationContext`); ostatné okná sú
  dialógy nad ním, takže sa otvoria už zväčšené.
- Okno s meniteľnou veľkosťou, ktoré sa nezmestí na pracovnú plochu obrazovky, sa na ňu pri otvorení zmenší
  (`AppForm.FitToScreen` — po zväčšení aj pri veľkej mierke Windows); hlavné menu, ktoré sa nezmestí,
  zväčšenie samo zníži o stupeň.
- Okno nemôže byť väčšie než obrazovka: WinForms ho pri škálovaní (mierka Windows v `InitializeComponent`
  aj zväčšenie rozhrania) oreže, ale prvky v ňom zväčší celé — prvky ukotvené dole by sa nasunuli na tie nad
  nimi. `AppForm.ScaleControl` preto okno pred škálovaním zmenší a prvky posunie podľa ukotvenia
  (`MakeRoomForScaling`). Rozloženie závislé od mierky Windows sa bez zmeny nastavenia Windows dá skúšať len
  na okne, ktoré škálovaním prerastie obrazovku.
- Výnimka z „o zväčšení nevedia“: detail výrobku pri zväčšení 150 % a viac ukazuje v tabuľke zloženia
  o tretinu menej riadkov, takže okno je nižšie (`ProductDetailForm.ShowFewerRowsWhenZoomed` — skracuje
  okno ešte pred zväčšením, pomerom k výške tabuľky, aby to sedelo aj pri mierke Windows nad 100 %).
- Nezväčšuje sa, čo kreslí Windows: `MessageBox`, dialógy tlače a ukladania súboru, značky zaškrtávacích polí.
  Bubliny `ToolTip` treba obaliť `Theme.Zoomed(new ToolTip…)` — pri zväčšení sa kreslia vlastným písmom.

Tlačový list výrobku (`Forms/ProductSheet`, otvára sa z detailu výrobku cez `ProductPrintForm`):
- Obsah: hlavička (názov, typ výroby, databáza, dátum), celé zloženie, karty Cena a Cena II, koeficienty
  výpočtu a upozornenia (`PriceWarnings`). Vstupom je `SavedCalculation.Capture` — rovnaký záznam ako
  v uloženej zostave. Rozpis cien a dlaždice koeficientov sú spoločné s oknami
  (`PriceBreakdownPanel.Price` / `PriceII`, `CoefficientsPanel.Tiles`).
- Náhľad aj tlač kreslí ten istý kód (`ProductSheet.Draw`), preto sa delia na strany rovnako. Rozmery sú
  v stotinách palca a písma v jednotkách plochy (`GraphicsUnit.World`), nie v bodoch — veľkosť textu určuje
  len transformácia plochy. Text sa kreslí formátom bez okraja GDI+ (`GenericTypographic`).
- Náhľad ráta s A4 na výšku a tlačiareň nepotrebuje; okraj tlače je 0,7 palca (`PageMargin`).

Konvencie UI:
- Názvy: v rozhraní sú „Tlačové zostavy“ a „Uložené zostavy“ (predtým „Kalkulácie“ / „Uložené kalkulácie“);
  v kóde ostali `PriceListForm` a `CalculationEdition*`. „Kalkulácia“ je už len výpočet jedného výrobku
  a názov programu.
- Esc zatvára každé okno okrem hlavného menu a úvodnej obrazovky (`AppForm.ProcessDialogKey`, vypína sa cez
  `CloseOnEscape`) — rovnako ako krížik, teda vrátane otázok a ukladania pri zatváraní. Rozpísanú bunku
  tabuľky a rozpísaný názov výrobku Esc najprv vráti, okno zatvorí až ďalší.
- Detail výrobku ukladá všetko hneď (riadky, poradie); názov tlačidlom alebo pri zatvorení okna.
- Typ výrobku sa určuje len pri vytvorení (filter v `ProductsForm`, pri „Všetky“ otázka) — v detaile je zoznam
  typu neaktívny, zmena by potichu prepočítala náklady aj cenu.
- Materiály a réžie sa ukladajú tlačidlom Uložiť; zatvorenie okna s neuloženými zmenami sa najprv opýta.
- Tabuľka, do ktorej sa píše priamo (materiály, réžie), sa napojí cez `GridInput.Attach(grid)` (`Forms/GridInput`):
  v čísle je čiarka aj bodka vždy oddeľovač desatinných miest (`GridInput.TryParseDecimal`), neplatné alebo
  prázdne číslo ohlási hláška a bunka ostane rozpísaná (Esc vráti pôvodnú hodnotu), Ctrl+C kopíruje len
  aktuálnu bunku (pri viacerých označených riadkoch celé riadky). `grid.EndEdit()` vtedy vráti `false` —
  ukladanie ani zatvorenie okna po ňom nepokračuje.
- Hľadanie ide cez `TextSearch.Matches` — bez ohľadu na veľkosť písmen a diakritiku.
- Materiál/réžiu použitú v zložení možno zmazať až po potvrdení v `DeleteItemForm`, ktorý ukáže, kde všade
  sa používa (aj v iných databázach); zmaže sa spolu s riadkami zloženia. FK ostáva `Restrict` — riadky
  treba zmazať pred položkou (pozri „Spoločné materiály a réžie“).

## Predchodcovia

- FoxPro originál: dáta v `C:\dev\duri\Cennik\DATA` (DBF tabuľky: VSTUPY, VYROBKY, A_VYR, ZLOZENIE, A_ZLOZ, REZIA);
  zdrojáky (`KALK.PRG`, `SCREENS\*.SPR`) sú v `vstupy\Cennik` — priečinok `vstupy\` je v `.gitignore`
- Prvý prepis pokus (Avalonia, s importnou infraštruktúrou): `C:\dev\duri-modern`

## Čo TU NECHCEME

- Migračné/importné polia: `source_table`, `legacy_*`, `created_at`, `updated_at`
- Destructive schema reset (schéma sa mení len migráciami; používateľské DB sa migrujú pri otvorení)
- Import priamo v aplikácii — import je samostatný projekt `Kalkulacie.Import`

## Spustenie

```
dotnet run --project src/Kalkulacie.App
```

Testovací profil (len Debug, do publikovaného exe sa nedostane): otvorí `data\Test.db` bez výberu DB a prázdnu
ju naplní vzorovými dátami (`src/Kalkulacie.App/TestData.cs`). Čistý stav = zmazať `Test.db`.

```
dotnet run --project src/Kalkulacie.App --launch-profile Test
```

## Import z FoxPro

Vždy vytvára DB od nuly (existujúci cieľový súbor zmaže).

```
dotnet run --project src/Kalkulacie.Import -- --source C:\dev\duri\Cennik\DATA --db <cesta>\data\Cennik.db
```

## Publish

Všetky nastavenia publishu sú v `Kalkulacie.App.csproj` (win-x64, self-contained, single-file, kompresia,
natívne dll a symboly vnútri exe) — príkaz nepotrebuje parametre. Výsledok: v `publish\` je len
`Kalkulacie.App.exe` (~50 MB) a `data\`. Na cieľovom PC sa nič neinštaluje (žiadny .NET runtime).
Natívna `e_sqlite3.dll` sa pri prvom štarte rozbalí do `%TEMP%\.net\Kalkulacie.App\`.

```
dotnet publish src/Kalkulacie.App -c Release -o publish
```

`publish\` je v gite ignorovaný; `publish\data` obsahuje ostré DB — nemazať.

Čo do exe nejde: balík `Microsoft.EntityFrameworkCore.Design` (`Publish="false"` — priťahuje kompilátor Roslyn,
treba ho len pre `dotnet ef`), preklady hlášok knižníc (`SatelliteResourceLanguages=en`).
Trimming sa nepoužíva (WinForms ho nepodporuje).

## Vydanie novej verzie

1. Zvýšiť `<Version>` v `Kalkulacie.App.csproj` a commitnúť.
2. `.\release.ps1 -Notes "- čo je nové"` (bez `-Notes` = správy commitov od minulého tagu;
   `-DryRun` = len publish a súhrn, nič sa nepushne).

Skript overí gh CLI a prihlásenie, čistý strom, vetvu master a že tag neexistuje; vyčistí `publish\`
(okrem `data\`), spraví publish, po potvrdení pushne master, vytvorí tag `vX.Y.Z` a GitHub Release
s `Kalkulacie.App.exe` a `Kalkulacie.App.exe.sha256`. Potrebuje gh CLI (`winget install --id GitHub.cli`,
potom `gh auth login`); token musí mať právo zápisu do Contents repa.

## Aktualizácia v aplikácii

`src/Kalkulacie.App/Update/Updater.cs`, UI v `Forms/MainForm` (panel) a `Forms/UpdateForm`. Vlastný kód, bez knižníc.

- Repo je natvrdo `oprencak/kalkulacie` (verejné — aplikácia nepotrebuje token).
- Po zobrazení hlavného okna sa na pozadí zavolá `GET /repos/oprencak/kalkulacie/releases/latest`
  (drafty a pre-release sa ignorujú). Tag `vX.Y.Z` > `AppInfo.Version` → v hlavnom menu sa ukáže panel
  „Nová verzia … je dostupná“ s tlačidlom Aktualizovať. Bez internetu / pri chybe sa nestane nič.
- Kontrola beží len v publikovanom jednosúborovom exe (nie pri `dotnet run` / z Visual Studia).
- Sťahuje sa len `https://github.com/oprencak/kalkulacie/releases/download/<tag>/Kalkulacie.App.exe`
  (adresa sa skladá z pevného repa a overeného tagu). SHA-256 sa overí voči poľu `digest` z GitHub API,
  prípadne voči súboru `.sha256` z release; nezhoda = súbor sa zmaže, nič sa nemení.
- Výmena: stiahnuť do `Kalkulacie.App.exe.new` → bežiaci exe premenovať na `.old` → `.new` na jeho miesto →
  spustiť ho s `--po-aktualizacii <pid>` (počká na skončenie starého procesu, ktorý drží DB) → starý sa ukončí.
- `.old` ostáva počas prvého behu novej verzie (dá sa vrátiť), zmaže sa pri ďalšom úspešnom štarte.
- Dialóg upozorňuje, že DB sa pri otvorení zmigruje a staršia verzia ju nemusí otvoriť. Návrat späť = starý exe
  (`.old` alebo z GitHub Releases) + obnova DB z `data\zalohy` (záloha vzniká pred migráciou).

## Migrácie (pri zmene entít)

Nástroj `dotnet-ef` je lokálny (`dotnet-tools.json`, verzia zhodná s EF Core); prvýkrát `dotnet tool restore`.

```
dotnet ef migrations add NazovMigracie --project src/Kalkulacie.Core --startup-project src/Kalkulacie.App
```
