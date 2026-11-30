---
name: over-vzorce
description: Overí cenové vzorce (PriceCalculator) voči nákladom, ktoré si pôvodná FoxPro aplikácia uložila v DBF tabuľkách. Použi po každej zmene PriceCalculator, PricingSettings, zaokrúhľovania alebo importu, a keď používateľ spochybní vypočítanú cenu.
argument-hint: "[--source <priečinok s DBF>]"
---

# Overenie vzorcov voči FoxPro

FoxPro si pri každom riadku zloženia (`ZLOZENIE.DBF`, `A_ZLOZ.DBF`) uložil vypočítaný náklad (`CENA_MAT`,
`CENA_PR`) aj vstupy, z ktorých ho rátal (`C_MAT`, `REZIA`, `POCET_KS`, `ROZMER_A`, `ROZMER_B`).
`OverVzorce.cs` pošle tie isté vstupy do ostrého `PriceCalculator.MaterialCost` / `OperationCost`
s predvolenými koeficientmi (`new PricingSettings()` = hodnoty z `KALK.PRG`) a porovná výsledky.

## Spustenie

Z koreňa repozitára:

```powershell
dotnet run .claude/skills/over-vzorce/OverVzorce.cs
dotnet run .claude/skills/over-vzorce/OverVzorce.cs -- --source <priečinok s DBF> --max 100
```

Predvolený zdroj je `C:\dev\duri\Cennik\DATA`. Návratový kód: `0` všetko sedí, `1` sú rozdiely, `2` chýba zdroj.
Varovanie `NU1903` pri zostavení sa týka nástroja, nie výsledku.

## Čítanie výsledku

Východiskový stav (27. 11. 2026, dáta z `C:\dev\duri\Cennik\DATA`): **1480 riadkov, 39 rozdielov**, všetky
do 0,02. Zvyšných 1441 riadkov sedí presne.

Tých 39 rozdielov nevyzerá na chybu vzorca. Je to však výklad, nie overený fakt — nik to s pôvodným
autorom nepreberal:

- hodnoty zaokrúhlené na 2 miesta (FoxPro `0.02`, nové `0.019`) — staršia verzia obrazovky rátala
  `ROUND(...,2)` (pozri `SCREENS\FOLIE.SPR`) a riadok sa odvtedy neprepočítal;
- celé skupiny riadkov jedného materiálu (napr. `PVC fólia 903-0,10-Š`) posunuté rovnakým smerom —
  náklad ostal z času, keď mal materiál inú cenu.

Po zmene kódu preto porovnávaj **s východiskovým stavom**, nie s nulou:

- stále 39 rovnakých rozdielov → zmena výpočet nerozbila;
- pribudli rozdiely, alebo sa zmenili hodnoty v stĺpci „nové“ → zmena mení ceny. Zisti, ktorý vzorec a prečo,
  a povedz to používateľovi skôr, než budeš pokračovať;
- rozdielov ubudlo → over, že to nie je náhoda (napr. zmenené zaokrúhľovanie), a aktualizuj čísla v tomto súbore.

## Čo skript neoveruje

- **Súhrn výrobku** (UVN, cena s prirážkou) — FoxPro ho neukladal, rátal ho pri zobrazení. Vzorec je
  v `KALK.PRG`, procedúra `vypissumu`; porovnáva sa čítaním kódu.
- **Rozdiel „cena vtedy“ a „cena teraz“** — nová aplikácia ráta z aktuálnej ceny v číselníku, FoxPro si ju
  drží pri riadku. Skript vypíše, koľkých riadkov sa to týka.
- **Okrajové prípady, ktoré sa v dátach nevyskytujú.** Jeden známy: materiál s práve jedným nulovým rozmerom
  dáva vo FoxPro `0`, v `PriceCalculator` sa ráta ako kusový.

Zdrojáky FoxPro (`KALK.PRG`, `SCREENS\*.SPR`) sú v `vstupy\Cennik` hlavného checkoutu; priečinok je
v `.gitignore`, vo worktree chýba.
