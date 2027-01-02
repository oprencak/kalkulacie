<p align="center">
  <img src="docs/ikona.png" width="96" alt="Ikona programu Kalkulácie">
</p>

<h1 align="center">Kalkulácie</h1>

<p align="center">
  <a href="https://github.com/oprencak/kalkulacie/releases/latest"><img src="https://img.shields.io/github/v/release/oprencak/kalkulacie?label=verzia" alt="Najnovšia verzia"></a>
  <img src="https://img.shields.io/badge/platforma-Windows%20x64-blue" alt="Platforma: Windows x64">
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
</p>

Kalkulačný a cenníkový program pre výrobnú firmu. Z ceny materiálov, sadzieb práce a zloženia výrobku
vypočíta jeho nákladovú a predajnú cenu.

Je to prepis pôvodnej FoxPro aplikácie, ktorá bola v prevádzke od roku 1997, do .NET (WinForms + SQLite).
Cenové vzorce sú prevzaté z originálu.

<p align="center">
  <img src="docs/hlavne-menu.png" width="750" alt="Hlavné menu">
</p>

## Obsah

- [Čo program vie](#čo-program-vie)
- [Inštalácia](#inštalácia)
- [Návod na používanie](#návod-na-používanie)
- [Ako sa počíta cena](#ako-sa-počíta-cena)
- [Dáta a zálohy](#dáta-a-zálohy)
- [Aktualizácia](#aktualizácia)
- [Pre vývojárov](#pre-vývojárov)

## Čo program vie

- **Materiály** — vstupy a suroviny s jednotkou a jednotkovou cenou
- **Réžia / práca** — operácie so sadzbami
- **Výrobky** — ručná alebo strojová (automatická) výroba; každý výrobok má zloženie z materiálov a réžií
- **Dve ceny výrobku** — Cena (náklady s prirážkou) a Cena II (práca násobená koeficientom, plus doprava
  a platba v hotovosti ako percentá z UVN II)
- **Tlačové zostavy** — aktuálny cenník ručnej alebo strojovej výroby: hľadanie, tlač, náhľad, export do CSV,
  výber stĺpcov
- **Uložené zostavy** — cenník uchovaný k určitému dátumu, ktorý sa nezmení, keď sa neskôr zmenia ceny
- **Koeficienty** — prirážky, percentá Ceny II a zaokrúhľovanie cenových vzorcov, nastaviteľné bez zásahu do programu
- **Viac databáz** — každá s vlastnými výrobkami, zostavami a koeficientmi; výber pri štarte.
  Materiály a réžie sú spoločné pre všetky
- **Zväčšenie** — písmo aj okná celého programu sa dajú zväčšiť až na 200 %
- **Automatické zálohy** a **aktualizácia** jedným kliknutím

## Inštalácia

Program sa neinštaluje a nepotrebuje .NET ani nič ďalšie.

1. Z [poslednej verzie](https://github.com/oprencak/kalkulacie/releases/latest) stiahnite `Kalkulacie.App.exe`.
2. Uložte ho do vlastného priečinka, kam máte právo zápisu (napr. `C:\Kalkulacie`) — nie do `Program Files`.
3. Spustite ho. Pri prvom štarte si vytvoríte databázu; uloží sa do priečinka `data\` vedľa exe.

Požiadavky: Windows 10 alebo 11, 64-bit.

> Windows môže pri prvom spustení zobraziť upozornenie SmartScreen, pretože exe nie je digitálne podpísané.
> Zvoľte **Ďalšie informácie → Spustiť aj tak**.

Existujúce dáta z FoxPro verzie sa prenášajú samostatným nástrojom — pozri [Import z FoxPro](#import-z-foxpro).

## Návod na používanie

Odporúčané poradie pri prázdnej databáze:

### 1. Materiály a réžie

V hlavnom menu otvorte **Materiály** a zadajte suroviny s jednotkou a cenou za jednotku. Potom v
**Réžia / Práca** zadajte operácie so sadzbami.

Cenu a sadzbu možno napísať s čiarkou aj s bodkou (`12,5` aj `12.5`). **Ctrl + C** skopíruje len bunku, na
ktorej stojíte — napríklad samotnú cenu; pri viacerých označených riadkoch celé riadky.

Ak mažete materiál alebo réžiu, ktorá je použitá v niektorom výrobku, program najprv ukáže zoznam databáz
a výrobkov, v ktorých sa používa. Po potvrdení ju vymaže a odstráni aj zo zloženia týchto výrobkov — ich ceny
sa potom počítajú bez nej. Uložené zostavy sa nemenia. Kde sa položka používa v otvorenej databáze, ukáže
kedykoľvek okno „Kde sa používa“.

**Materiály a réžie sú spoločné pre všetky databázy.** Zmena ceny, premenovanie, pridanie aj zmazanie sa po
uložení zapíše do všetkých databáz v priečinku `data\` — a s novou cenou sa hneď počítajú výrobky v každej
z nich. Do ktorých databáz sa zmena zapíše, vidíte hore v okne vedľa hľadania. Názvy sa nesmú opakovať.
Zmazaná položka sa odstráni aj zo zloženia výrobkov vo všetkých databázach; ktorých sa to týka, vidíte pred
potvrdením.

Ak sa materiály alebo réžie medzi databázami líšia (pri prvom spustení tejto verzie, alebo keď do priečinka
pribudne staršia databáza), po otvorení databázy sa ukáže okno **Zosúladenie materiálov a réžií**. Je v ňom
zoznam rozdielov; vyberiete databázu, ktorej ceny platia, a stlačíte „Zosúladiť“. Chýbajúce položky sa
doplnia do všetkých databáz, nič sa nemaže a každá databáza sa predtým zálohuje. Je to jednorazový krok —
potom sa okno už neukáže. „Teraz nie“ ho odloží do ďalšieho otvorenia.

### 2. Výrobky a zloženie

V **Výrobky** vytvorte výrobok a zvoľte typ výroby (ručná / automat). Typ sa volí len pri vytvorení —
berie sa z filtra zoznamu, pri filtri „Všetky“ sa naň program opýta — a neskôr sa už nedá zmeniť. V detaile výrobku pridávajte riadky zloženia:

| Riadok | Čo sa zadáva |
|---|---|
| Materiál plošný | materiál, rozmery A a B, množstvo |
| Materiál kusový | materiál a množstvo (rozmery ostanú prázdne) |
| Réžia | operácia a **počet kusov**, ktorým sa sadzba delí |

Poradie riadkov meníte tlačidlami Hore / Dole. Zmeny v zložení sa ukladajú hneď, cena sa prepočíta okamžite.
Podobný výrobok najrýchlejšie vytvoríte kopírovaním existujúceho.

Pod zložením sú dve karty s rozpisom výpočtu: vľavo **Cena** (materiál, práca, UVN a cena s prirážkou),
vpravo **Cena II** (materiál, práca vynásobená koeficientom, UVN II, doprava a platba v hotovosti
ako percentá z UVN II).

Tlačidlom **Tlačiť…** vytlačíte list výrobku so všetkým, čo o ňom program vie: názov a typ výroby, celé
zloženie, rozpis oboch cien, koeficienty, s ktorými sa počítalo, a prípadné upozornenia (napr. materiál
s nulovou cenou). Najprv sa ukáže náhľad strany; dlhé zloženie pokračuje na ďalšej strane.

![Detail výrobku so zložením a dvoma cenami](docs/detail-vyrobku.png)

### 3. Tlačové zostavy

**Tlačové zostavy** zobrazia aktuálne ceny výrobkov jedného typu výroby — ručnej alebo strojovej (prepínač
hore, predvolene ručná). V zozname možno hľadať, tlačiť, zobraziť náhľad a exportovať do CSV (napr. pre Excel). Okrem ceny je v zostave aj celý
rozpis Ceny II: Práca II (práca vynásobená koeficientom), UVN II, Doprava, Platba v hotovosti a Cena II.
Tlačidlom **Stĺpce…** vyberiete, ktoré stĺpce pôjdu do tlače a exportu — napríklad len výrobok a Cena II.
Zostava s veľa stĺpcami sa tlačí na šírku papiera; orientáciu možno zmeniť v dialógu tlače.
**Náhľad** sa otvorí v prehliadači rozdelený na strany A4 tak, ako ich rozdelí tlač — s hlavičkou stĺpcov
a pätou „Strana 1 z 3“ na každej strane.

![Tlačová zostava — cenník všetkých výrobkov](docs/tlacove-zostavy.png)

Pred exportom program upozorní na podozrivé kalkulácie: výrobok bez zloženia, materiál s nulovou cenou,
chýbajúci rozmer plošného materiálu.

### 4. Uložené zostavy

Ceny sa v bežnom cenníku neukladajú — vždy sa počítajú z aktuálnych cien materiálov a koeficientov. Ak
potrebujete cenník zachovať v stave k určitému dňu (napr. ponuka pre zákazníka), uložte ho ako
**uloženú zostavu**. Tú možno neskôr prepočítať na aktuálne ceny; program najprv ukáže porovnanie
starých a nových cien.

![Zoznam uložených zostáv](docs/ulozene-zostavy.png)

Zostavy uložené staršou verziou programu Cenu II nemajú — jej stĺpce ostanú prázdne (a v tlači vypnuté),
kým zostavu neprepočítate.

### 5. Koeficienty

V **Koeficienty** sa nastavujú prirážky, koeficient práce Ceny II, jej doprava a platba v hotovosti
(všetko v percentách) a počet desatinných miest zaokrúhľovania. Zmena sa hneď prejaví vo všetkých výrobkoch. Ku každej položke je
nápoveda (ikona ⓘ alebo F1).

![Nastavenie koeficientov](docs/koeficienty.png)

### Zväčšenie

Ak je písmo malé, v hlavnom menu vpravo dole nastavte **Zväčšenie** (100 až 200 %). Zväčší sa písmo aj
okná celého programu; hlavné menu sa prestaví hneď, ostatné okná sa otvoria už zväčšené. V hlavnom menu
fungujú aj klávesy **Ctrl +** a **Ctrl −** (o stupeň viac alebo menej) a **Ctrl 0** (späť na 100 %).

Nastavenie sa pamätá v súbore `data\zvacsenie.txt`. Okno, ktoré by sa nezmestilo na obrazovku (pri zväčšení
alebo pri väčšej mierke nastavenej vo Windows), sa zmenší na jej veľkosť; ak sa nezmestí ani hlavné menu,
program zväčšenie sám zníži. Systémové hlášky (otázky, upozornenia) a dialógy tlače kreslí Windows, tie sa
nezväčšujú.

Pri zväčšení 150 % a viac je okno výrobku nižšie — tabuľka zloženia v ňom ukazuje asi o tretinu menej
riadkov naraz (ostatné sú dostupné posúvaním, okno sa dá aj roztiahnuť).

### Hľadanie a klávesnica

Hľadanie vo všetkých zoznamoch nerozlišuje veľké a malé písmená ani diakritiku — `ziarovka` nájde `Žiarovka`.

Každé okno okrem hlavného menu zatvoríte klávesom **Esc**. Rozpísanú bunku tabuľky alebo rozpísaný názov
výrobku Esc najprv vráti do pôvodného stavu; okno zatvorí až ďalšie stlačenie. V materiáloch a réžiách sa
program pri neuložených zmenách opýta, či ich uložiť.

## Ako sa počíta cena

`R(x)` je zaokrúhlenie na nastavený počet desatinných miest (predvolene 3).

| Položka | Vzorec | Predvolený koeficient |
|---|---|---|
| Materiál plošný, ručná výroba | `R(A × B × koef × cena × množstvo)` | 1,15 |
| Materiál plošný, automat | `R(A × B × koef × cena × množstvo)` | 1,05 |
| Materiál kusový | `R(cena × množstvo × koef)` | 1,03 |
| Réžia / práca | `R(sadzba / počet kusov)` | — |

Súčet všetkých riadkov je **UVN** (úplné vlastné náklady). Predajná cena:

| Typ výroby | Vzorec | Predvolená prirážka |
|---|---|---|
| Ručná | `R(UVN × prirážka)` | 1,15 |
| Automat | `R(UVN × prirážka)` | 1,08 |

**Cena II** je druhý spôsob výpočtu — pre ručnú aj strojovú výrobu rovnaký, prirážka k UVN sa do nej nepočíta:

| Položka | Vzorec | Predvolená hodnota |
|---|---|---|
| Práca v Cene II | `R(súčet práce × koeficient)` | 1 |
| UVN II | `R(súčet materiálu + práca v Cene II)` | — |
| Doprava | `R(UVN II × percento dopravy)` | 0 % |
| Platba v hotovosti | `R(UVN II × percento platby v hotovosti)` | 0 % |
| Cena II | `R(UVN II + doprava + platba v hotovosti)` | — |

Koeficient práce sa zadáva v percentách ako prirážka k práci (20 % = koeficient 1,2).
Doprava a platba v hotovosti sú percentá z UVN II. Každé sa počíta z UVN II samostatne, nie jedno z druhého
(pri 5 % a 2 % je z UVN II 100,00 Cena II 107,00). Záporné percento cenu zníži.

Koeficienty sú uložené v databáze, každá databáza má vlastné.

## Dáta a zálohy

```
Kalkulacie.App.exe
data\
  Cennik.db              ← databáza (jeden súbor SQLite)
  zalohy\
    Cennik_20261120_143201.db
```

- Všetky dáta sú v priečinku `data\` vedľa exe. Preniesť program na iný počítač znamená skopírovať exe a `data\`.
  Popri databázach sú v ňom dva malé súbory s nastavením: `posledna-db.txt` (naposledy otvorená databáza)
  a `zvacsenie.txt` (zväčšenie rozhrania).
- Pri každom otvorení databázy sa vytvorí záloha do `data\zalohy\` — len ak sa databáza od poslednej zálohy
  zmenila. Uchováva sa posledných 10 záloh na databázu.
- **Obnova zo zálohy:** zatvorte program, súbor zo `zalohy\` skopírujte do `data\` a premenujte ho na
  pôvodný názov databázy. Obnovená databáza má materiály a réžie z času zálohy — ak sa odvtedy zmenili,
  program po jej otvorení ponúkne zosúladenie s ostatnými databázami.
- Zálohy sú na tom istom disku ako dáta. Priečinok `data\` si občas skopírujte aj inam.

## Aktualizácia

Program pri štarte skontroluje, či na GitHube nie je novšia verzia. Ak áno, v hlavičke hlavného menu sa zobrazí
panel s tlačidlom **Aktualizovať** — program si novú verziu stiahne, overí jej kontrolný súčet (SHA-256)
a reštartuje sa. Bez internetu sa nič nestane, program funguje ďalej.

Nová verzia môže pri otvorení upraviť štruktúru databázy; staršia verzia ju potom nemusí otvoriť.
Návrat k predošlej verzii:

1. Starý exe ostáva vedľa nového ako `Kalkulacie.App.exe.old` (do ďalšieho úspešného štartu), prípadne
   ho stiahnite z [Releases](https://github.com/oprencak/kalkulacie/releases).
2. Databázu obnovte zo zálohy v `data\zalohy\` — záloha vzniká ešte pred úpravou štruktúry.

## Pre vývojárov

### Požiadavky

- Windows
- [.NET SDK 10](https://dotnet.microsoft.com/download) (verzia je v `global.json`)

### Zostavenie a spustenie

```powershell
git clone https://github.com/oprencak/kalkulacie.git
cd kalkulacie
dotnet run --project src/Kalkulacie.App
```

Testovací profil otvorí `data\Test.db` a prázdnu ju naplní vzorovými dátami:

```powershell
dotnet run --project src/Kalkulacie.App --launch-profile Test
```

### Štruktúra

| Projekt | Obsah |
|---|---|
| `src/Kalkulacie.Core` | entity, `DbContext`, migrácie, cenové vzorce (`Calculations/PriceCalculator.cs`), spoločné materiály a réžie (`Sync/CatalogSync.cs`) |
| `src/Kalkulacie.App` | WinForms aplikácia (`Forms/`), aktualizácia (`Update/`) |
| `src/Kalkulacie.Import` | konzolový import z FoxPro DBF |

Technológie: WinForms, EF Core 10 (code-first), SQLite.

### Zmena databázovej schémy

Schéma sa mení výhradne migráciami; používateľské databázy sa migrujú pri otvorení.

```powershell
dotnet tool restore
dotnet ef migrations add NazovMigracie --project src/Kalkulacie.Core --startup-project src/Kalkulacie.App
```

### Import z FoxPro

Vytvorí novú databázu z DBF tabuliek pôvodnej aplikácie. Existujúci cieľový súbor **prepíše**.

```powershell
dotnet run --project src/Kalkulacie.Import -- --source <priečinok s DBF> --db <cesta>\data\Cennik.db
```

### Publish

Výsledkom je jeden samostatný `publish\Kalkulacie.App.exe` (~50 MB, vrátane .NET runtime).

```powershell
dotnet publish src/Kalkulacie.App -c Release -o publish
```

### Vydanie novej verzie

1. Zvýšte `<Version>` v `src/Kalkulacie.App/Kalkulacie.App.csproj` a commitnite.
2. Spustite `.\release.ps1 -Notes "- čo je nové"` (`-DryRun` = len skúška, nič sa nezverejní).

Skript spraví publish, vytvorí tag `vX.Y.Z` a GitHub Release s exe a kontrolným súčtom. Vyžaduje
[GitHub CLI](https://cli.github.com/) (`gh auth login`).

Podrobnejšia technická dokumentácia je v [CLAUDE.md](CLAUDE.md).
