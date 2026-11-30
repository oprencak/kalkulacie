---
name: vydanie
description: Vydanie novej verzie aplikácie Kalkulácie — zvýšenie <Version>, poznámky k vydaniu, skúšobný publish a GitHub Release cez release.ps1. Použi, keď používateľ chce vydať, releasnúť alebo publikovať novú verziu.
argument-hint: "[verzia X.Y.Z] [poznámky]"
disable-model-invocation: true
---

# Vydanie novej verzie

Vydanie je viditeľné navonok: bežiace inštalácie si release nájdu samy a ponúknu aktualizáciu. Ostrý krok
(bod 6) preto spusti až po výslovnom súhlase používateľa s verziou aj s poznámkami.

Argumenty od používateľa: `$ARGUMENTS` (môžu byť prázdne — verziu a poznámky potom navrhni).

## 1. Kde a z čoho sa vydáva

`release.ps1` vydáva len z vetvy `master` s čistým pracovným stromom. Ak si vo worktree na inej vetve,
najprv treba prácu zlúčiť do `master` a vydávať z checkoutu, kde je `master` vybratý (`git worktree list`).
V tom checkoute je aj `publish\data` s ostrými databázami — skript ho necháva na pokoji, nič v ňom nemaž.

Zisti stav:

```powershell
git status --short
git fetch --tags origin --quiet
git tag --list 'v*' --sort=-v:refname | Select-Object -First 1     # posledná vydaná verzia
git log <posledný tag>..HEAD --no-merges --format='- %s'
```

## 2. Verzia

`<Version>` je v `src/Kalkulacie.App/Kalkulacie.App.csproj`, formát `X.Y.Z`, musí byť vyššia než posledný tag.
Doterajší zvyk: nová funkcia → zvýš `Y` a vynuluj `Z`; len opravy → zvýš `Z`.

## 3. Poznámky k vydaniu

Zobrazia sa používateľovi v okne s ponukou aktualizácie (`Forms/UpdateForm`), takže ich píš pre človeka,
ktorý program používa: po slovensky, odrážky `- …`, čo je nové alebo opravené z jeho pohľadu. Nie správy
commitov, nie názvy tried.

Ak od posledného tagu pribudla migrácia (`git diff --stat <posledný tag>..HEAD -- src/Kalkulacie.Core/Migrations`),
pridaj odrážku, že databáza sa pri otvorení upraví a staršia verzia programu ju už nemusí otvoriť.

## 4. Kontroly pred vydaním

- `dotnet build -c Release` bez chýb.
- Menil sa `PriceCalculator` alebo `PricingSettings`? Spusti skill `over-vzorce`.
- Pribudla migrácia? Musí byť odskúšaná na kópii skutočnej databázy (skill `migracia`).
- Zmenilo sa správanie alebo okná? `CLAUDE.md` a `README.md` majú sedieť (skill `aktualizuj-docs`).

## 5. Zvýšenie verzie a skúška

Uprav `<Version>`, commitni (`Verzia X.Y.Z: stručne čo`) a spusti skúšku — nič nepushne ani nevytvorí:

```powershell
$notes = @'
- Prvá novinka
- Druhá novinka
'@
.\release.ps1 -DryRun -Notes $notes
```

V súhrne skontroluj verziu, veľkosť exe (~50 MB) a poznámky. Skript sám zlyhá, ak je v `publish\` niečo
iné než exe a `data\`, ak tag už existuje na inom commite, alebo ak beží aplikácia z `publish\`.

## 6. Ostré vydanie

Ukáž používateľovi verziu a presný text poznámok a počkaj na súhlas. Potom:

```powershell
.\release.ps1 -Notes $notes -Yes
```

`-Yes` je potrebné, lebo skript sa inak pýta cez `Read-Host`, čo v neinteraktívnom behu nejde. Skript pushne
`master`, vytvorí tag `vX.Y.Z` spolu s GitHub Release a nahrá `Kalkulacie.App.exe` a `.sha256`.

## 7. Overenie

```powershell
gh release view vX.Y.Z -R oprencak/kalkulacie --json tagName,isDraft,isPrerelease,assets
```

Release nesmie byť draft ani pre-release (aplikácia také ignoruje) a musí mať oba súbory. Používateľovi
pošli odkaz `https://github.com/oprencak/kalkulacie/releases/tag/vX.Y.Z`.

## Keď niečo zlyhá

- Zlyhal `gh release create` (napr. token bez práva zápisu do Contents): tag nevznikol, po oprave stačí
  skript spustiť znova.
- Tag existuje na HEAD, ale release nie: skript to rozpozná a release dokončí.
- Vydaná verzia je chybná: release nemaž a tag neprepisuj — niektoré inštalácie ju už môžu mať. Oprav a vydaj
  vyššiu verziu.
