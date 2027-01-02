---
name: novy-formular
description: Konvencie pre WinForms okná v projekte Kalkulácie — predok AppForm, vzhľad z Theme, hľadanie, práca s databázou, hlášky. Použi pri vytváraní nového okna alebo dialógu a pri väčšej úprave existujúceho.
argument-hint: "[názov a účel okna]"
---

# Nový formulár

Vzor okna písaného celé v kóde: `Forms/UsageForm.cs` (jednoduchý zoznam) a `Forms/CalculationEditionsForm.cs`
(zoznam s hľadaním a tlačidlami). Vzor zoznamu s úpravou priamo v tabuľke: `Forms/MaterialsForm.cs`.
Pred písaním si prečítaj ten, ktorý je novému oknu najbližší.

## Kostra

- Trieda je v `src/Kalkulacie.App/Forms`, namespace `Kalkulacie.App.Forms`, dedí z `AppForm` — ten nastaví
  ikonu a v `OnLoad` aplikuje `Theme` na všetky ovládacie prvky.
- Nové okná píš v kóde, bez `.Designer.cs` (tak sú písané všetky novšie okná). Existujúce okná s Designerom
  ponechaj v Designeri.
- Dialóg: `StartPosition = FormStartPosition.CenterParent`, otvára sa `using var form = new …; form.ShowDialog(this);`.
- Okno s meniteľnou veľkosťou má `MinimumSize` a rozloženie cez `Dock` / `TableLayoutPanel`, nie pevné súradnice.
- Okno navrhuj na šírku (širšie než vyššie, približne 16:10 a viac). Keď je obsahu veľa, rozdeľ ho do
  stĺpcov vedľa seba — vzor: `PricingSettingsForm` (dve polovice jednej tabuľky), `MaterialRowForm`
  (zoznam vľavo, hodnoty vpravo).
- Texty sú po slovensky s diakritikou; titulok s podrobnosťou má tvar `Čo — názov` (dlhá pomlčka).
- Esc okno zatvorí sám (`AppForm.ProcessDialogKey`) — rovnako ako krížik, cez `OnFormClosing`. Okno, ktoré
  drží neuložené zmeny, sa preto v `OnFormClosing` musí opýtať (vzor `MaterialsForm`). Dialóg s tlačidlom
  Zrušiť ho nastaví ako `CancelButton`.

## Vzhľad

- Farby, štýl tlačidiel, tabuliek a zoznamov **nenastavuj** — robí to `Theme`. Ak treba farbu (vlastné
  kreslenie, zvýraznenie), vezmi ju z `Theme.*`, nikdy nie `Color.FromArgb` priamo vo formulári.
- Hlavné tlačidlo okna (plná farba) je `AcceptButton`, alebo ho označ `Theme.Primary(button)`. V okne je
  najviac jedno.
- Písmo ostáva Segoe UI 9. Väčšie písmo nenastavuj — okná s pevnými súradnicami sú počítané naň.
- Okno stavaj pre 100 %: súradnice, veľkosti aj `new Font(...)` píš bez ohľadu na zväčšenie rozhrania.
  Zväčší ho `AppForm.OnLoad` (rozloženie aj písma, podľa `UiZoom`). Čo nastavuješ až po načítaní okna
  v bodoch obrazovky, prepočítaj cez `UiZoom.Px(...)`.
- Ovládací prvok, ktorý sa kreslí celý sám, implementuje `ICustomPainted` (pozri `NavButton`), aby ho
  `Theme` preskočil. Rozmery pri vlastnom kreslení násob `Theme.Scale(this)` (DPI × zväčšenie) a písmo ber
  z `Theme.ScaledFont(...)` pri každom kreslení — nie do `static readonly` poľa, zväčšenie sa mení za behu.
- `ToolTip` vytvor cez `Theme.Zoomed(new ToolTip…)`, ponuke (`ContextMenuStrip`) nastav
  `Font = Theme.Zoomed(menu.Font)` — nie sú súčasťou okna, `AppForm` ich nezväčší.
- Tabuľku plň až v `Load` (alebo neskôr) — `Theme` nastavuje výšku riadkov tesne pred ním.

## Dáta

- Kontext: `AppDb.CreateContext()`. Okno, ktoré upravuje, si drží jeden kontext a uvoľní ho v `OnFormClosed`;
  okno, ktoré len číta, použije `using`.
- Ceny sa neukladajú — počítaj ich cez `PriceCalculator.RowCost` / `Calculate` s `db.GetPricingSettings()`.
  Výrobok musí mať načítané zloženie vrátane materiálov a réžií (`Include(...).ThenInclude(...)`).
- Hľadanie vždy cez `TextSearch.Matches(text, term)` (bez ohľadu na veľkosť písmen a diakritiku), filtruje
  sa pri každej zmene textu.
- Triedenie názvov: `StringComparer.CurrentCultureIgnoreCase`.
- Materiál alebo réžiu použitú v zložení možno zmazať len po potvrdení, ktoré vypíše, kde sa používa
  (`DeleteItemForm.Confirm`, vzor `MaterialsForm.btnDelete_Click`); cudzí kľúč je `Restrict`, takže riadky
  zloženia sa mažú pred položkou.
- Mazanie potvrdzuj cez `MessageBox` s `YesNo`; chyby a upozornenia `MessageBoxIcon.Warning`.
- Čísla v tabuľke zarovnaj vpravo; množstvá `0.####`, ceny `N4`.
- Tabuľku, do ktorej sa píše priamo, napoj cez `GridInput.Attach(grid)` (čísla s čiarkou aj bodkou, hláška pri
  neplatnej hodnote, Ctrl+C kopíruje jednu bunku) a pred uložením či zatvorením okna over `grid.EndEdit()` —
  `false` znamená rozpísanú neplatnú hodnotu (vzor `MaterialsForm.Save` a `OnFormClosing`).

## Zapojenie

- Položka hlavného menu je `NavButton` v `MainForm.Designer.cs` (`Text`, `Description`, `Glyph` zo Segoe
  MDL2 Assets) a obsluha `btn…_Click` v `MainForm.cs`. Pridanie karty posunie ostatné — skontroluj výšku okna.
- Pridaj riadok do tabuľky „WinForms formuláre“ v `CLAUDE.md`.

## Overenie

Spusti aplikáciu v testovacom profile a okno odfoť (skill `spusti-app`), raz bez zväčšenia a raz
s `-Zvacsenie 150`. Na snímke skontroluj: nič nie je
orezané, hlavné tlačidlo je jediné vyfarbené, tabuľka má slovenské hlavičky a skryté technické stĺpce (`Id`,
navigačné vlastnosti), okno sa dá zmenšiť na `MinimumSize` bez prekrytia prvkov.
