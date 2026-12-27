---
name: spusti-app
description: Spustí aplikáciu Kalkulácie v testovacom profile, prekliká sa na želané okno a odfotí ho do PNG. Použi na spustenie aplikácie, overenie zmeny v skutočnom okne, snímku obrazovky a na obnovu obrázkov v README (docs/*.png).
argument-hint: "[okno alebo tlačidlá, ktoré treba stlačiť]"
---

# Spustenie a snímka aplikácie

`snimka.ps1` zostaví Debug, spustí aplikáciu s `--test-data` (vlastná `data\Test.db` so vzorovými dátami
z `TestData.cs`, ostrých databáz sa nedotkne), stláča tlačidlá podľa textu a uloží snímku aktívneho okna.
Nepotrebuje myš, klávesnicu ani okno v popredí.

```powershell
$s = '.claude\skills\spusti-app\snimka.ps1'
& $s -Vystup <cesta>\menu.png                               # hlavné menu
& $s -Klik 'Materiály' -Vystup <cesta>\materialy.png        # okno z hlavného menu
& $s -Klik 'Výrobky','Otvoriť' -Vystup <cesta>\detail.png   # viac krokov za sebou
& $s -Klik 'Výrobky' -Zoznam                                # vypíše tlačidlá okna, nič neuloží
```

| Prepínač | Význam |
|---|---|
| `-Klik` | texty tlačidiel, postupne, vždy v práve aktívnom okne; stačí začiatok, bez diakritiky |
| `-Vystup` | cieľový PNG |
| `-Zoznam` | vypíše titulok a tlačidlá aktívneho okna |
| `-BezBuildu` | použije existujúci build (rýchlejšie pri viacerých snímkach za sebou) |
| `-CisteData` | zmaže `Test.db`, aplikácia ju naplní nanovo |
| `-Zvacsenie` | zväčšenie rozhrania v percentách (100, 110, 125, 150, 175, 200); po skončení sa vráti pôvodné |
| `-Nechaj` | aplikáciu po skončení nezatvorí |

Snímky na overenie ukladaj do scratchpadu, nie do repozitára. Výslednú snímku si vždy pozri (Read) —
skript hlási úspech aj vtedy, keď okno vyzerá zle.

## Hlavné menu

`Tlačové zostavy` (cenník) · `Uložené zostavy` · `Výrobky` · `Materiály` · `Réžia / Práca` · `Koeficienty` ·
`Zmeniť databázu…`. Tlačidlá ďalších okien zistíš cez `-Zoznam`.

## Obmedzenia

- Ovláda len tlačidlá. Nevie písať do polí, vyberať riadok v tabuľke, rozbaliť zoznam ani potvrdiť
  systémový dialóg (tlač, uloženie súboru). `Otvoriť` teda otvorí prvý riadok. Na iný stav uprav
  `TestData.cs`, alebo aplikáciu spusti s `-Nechaj` a povedz používateľovi, čo má naklikať.
- `MessageBox` je tiež okno: tlačidlo, ktoré ho vyvolá, skončí snímkou hlášky. Jej tlačidlá (`Áno`, `OK`)
  sa dajú stlačiť ďalším krokom v `-Klik`.
- Kroky menia `Test.db` (napr. `Vymazať` + `Áno`). Pred snímkami do dokumentácie použi `-CisteData`.
- Kontrola aktualizácií v Debug builde nebeží, panel „Nová verzia“ sa takto neukáže.
- Snímka má mierku obrazovky. Pri inej než 100 % vyjdú okná väčšie a obrázky do README by sa zmenili;
  vtedy pred spustením nastav `$env:__COMPAT_LAYER = 'DpiUnaware'` — okno sa vykreslí pri 100 % do ľavého
  horného rohu snímky a zvyšok (vrátane čierneho okraja vpravo a dole) treba orezať.

## Zväčšenie rozhrania

Zmenu, ktorá sa týka rozloženia okna alebo vlastného kreslenia, over aj pri zväčšení — aspoň `-Zvacsenie 150`
a pri veľkom okne `-Zvacsenie 200` (vtedy sa okno orezáva na obrazovku). Na snímke hľadaj orezaný text,
prekrývajúce sa prvky a časti, ktoré ostali malé (vlastné kreslenie bez `Theme.Scale` / `Theme.ScaledFont`).
Samotný zoznam „Zväčšenie“ v hlavnom menu skript prepnúť nevie (ovláda len tlačidlá).

## Obrázky v README

Rozmery nechaj také, aké vyjdú — README na ne počíta (`hlavne-menu.png` má pevnú šírku 750). Vždy
s `-Zvacsenie 100`, inak by sa do obrázkov dostalo zväčšenie, ktoré ostalo nastavené z ručného skúšania.

```powershell
& $s -CisteData -Zvacsenie 100 -Vystup docs\hlavne-menu.png
& $s -BezBuildu -Zvacsenie 100 -Klik 'Výrobky','Otvoriť' -Vystup docs\detail-vyrobku.png
& $s -BezBuildu -Zvacsenie 100 -Klik 'Tlačové zostavy' -Vystup docs\tlacove-zostavy.png
& $s -BezBuildu -Zvacsenie 100 -Klik 'Uložené zostavy' -Vystup docs\ulozene-zostavy.png
& $s -BezBuildu -Zvacsenie 100 -Klik 'Koeficienty' -Vystup docs\koeficienty.png
```

Každý obrázok si pred commitom pozri a porovnaj s pôvodným (`git diff --stat docs`): ak sa okno nezmenilo,
súbor nevymieňaj. Pri hlavnom menu skontroluj riadok „Verzia“ v hlavičke — okno sa tesne po štarte ešte
prekresľuje a snímka ho občas zachytí bez neho; vtedy ju zopakuj.

## Bez snímky

Len spustiť a nechať bežať: `dotnet run --project src/Kalkulacie.App --launch-profile Test`.
