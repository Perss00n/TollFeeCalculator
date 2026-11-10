# M2 – tariff, typat fordonsval och verifiering

Datum: 2026-11-10. Omfattning: endast M2 enligt utvecklingsplan version 2. M0/M1 är godkända. M3 har inte påbörjats.

## Implementation

`TollTariff.GetRate(TimeOnly)` returnerar enbart tidsbaserad grundavgift i hela SEK. Nio positiva intervall följer `original/Krav.txt`; tider utanför dem ger 0. Varje post har inkluderad start och exkluderat slut. Ingen minutavrundning eller konvertering av datum/tidszon görs.

En privat `readonly record struct TollRate` beskriver tabellraden. Tabellen skapas med `Array.AsReadOnly<TollRate>` och hålls i ett privat readonly-fält. Den omslutna arrayen lämnas inte ut och ingen ändringsbar referens behålls separat. Tariffobjektet äger tabellen och saknar muterande operationer. En enkel genomgång av nio rader är tillräcklig; ingen regelmotor, konfiguration, interface eller cache behövs.

`VehicleType` är en enum med `Car`, `Motorcycle`, `Tractor`, `Emergency`, `Diplomatic`, `Foreign` och `Military`. Namnbytena från originalets `Motorbike` och `Diplomat` är dokumenterade i arbetsantagandena. Ingen fordonsundantagslogik eller enum-existenstest har lagts till. Tariffen använder inte enumen.

## Faktiskt observerad Red–Green–Refactor

Alla nedanstående körningar gäller **den nya koden**, inte originalets kalkylator. Originalkoden har inte körts. En minimal kompilerbar tariffmetod som gav 0 gjorde det möjligt att först observera ett verkligt assertionsfel, inte bara ett kompileringsfel.

| Steg | Ny kod/testomfattning | Observerat resultat | Exitkod |
|---|---|---|---:|
| Red 1 | Första testet: 09:00 ska ge 8; den ännu oimplementerade tariffmetoden ger 0. | 1 kört, 1 fel. `Expected: 8`, `Actual: 0`. | 2 |
| Green 1 | Minsta första tabell: 08:30–15:00 ger 8, övrigt 0. | 1 kört, 1 godkänt. | 0 |
| Red 2 | Tio gränsrader läggs till med före/på/efter-kontroller. | 11 körda, 10 fel, den ursprungliga regressionen passerar. | 2 |
| Green 2 | Återstående åtta tariffposter införs. | 11 körda, 11 godkända. | 0 |
| Konsolidering | Första regressionen blir en teori med 09:00, 12:15 och 14:29. Två dygnsändpunkter kompletterar täckningen. | 15 körda, 15 godkända. Dessa kompletteringar behövde ingen ny produktionsregel; ingen röd körning påstås för dem. | 0 |
| Slutlig refaktorering | Den skrivskyddade tabellen blir instansägd efter analysatorfyndet CA1822. | 15 körda, 15 godkända; formatterings-/analyskontrollen godkänd. | 0 |

De röda mellanlägena är inte incheckade som trasiga commits. Loggarna från körningarna fångades under arbetet; tabellen redovisar endast resultat som faktiskt observerats.

## T01–T03 och testantal

| Familj | Datadrivna testfall | Vad som kontrolleras |
|---|---:|---|
| T01 | 10 | 06:00, 06:30, 07:00, 08:00, 08:30, 15:00, 15:30, 17:00, 18:00 och 18:30. Varje rad kontrollerar −1 tick, exakt gräns och +1 tick: totalt 30 tidskontroller. |
| T02 | 3 | 09:00, 12:15 och 14:29 ger 8 kr. |
| T03 | 2 | 00:00 samt dygnets sista tick, 23:59:59.9999999, ger 0 kr. |

**Upptäckta: 15. Körda: 15. Godkända: 15. Fel: 0. Överhoppade: 0.** Det är tre testmetoder med totalt 15 separat upptäckta teorirader, inte 35 tester. Alla expected-belopp är uttryckliga kravvärden och räknas inte fram med produktionskoden. Tester följer AAA och använder verklig tariff utan mocks.

Upptäckten verifierades separat med native MTP:

```text
dotnet test --project tests/TollFee.Domain.Tests/TollFee.Domain.Tests.csproj --configuration Release --no-build --list-tests
```

Runnern rapporterade `Discovered 15 tests` och listade varje teorirad.

## Strikt CI och negativa kontroller

Workflowen kör nu två separata projektsteg. Domain har **inget ignorerat felutfall**:

```text
dotnet test --project tests/TollFee.Domain.Tests/TollFee.Domain.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
```

Två negativa kontroller utfördes med den installerade SDK-/runner-kombinationen:

1. Samma kommando med `--filter-class TollFee.Domain.Tests.NoMatchingTests` körde 0 tester och returnerade **8**, med meddelandet `Minimum expected tests policy violation, tests ran 0, minimum expected 1`. Det felklassas alltså inte som grön CI. Ingen testklass skapades för detta urval.
2. Tariffposten 08:30–15:00 ändrades tillfälligt från 8 till 0. Efter ett lyckat bygge gav det exakta Domain-CI-kommandot **5 assertionsfel av 15 tester och exitkod 2**. Källfilens bytes återställdes i `finally`, varefter korrekt kod byggdes och samtliga 15 tester passerade igen. Denna kontroll är en tillfällig felinjektion för CI, inte ytterligare levererad funktionalitet eller ett påstående om originalbeteendet.

Native MTP:s faktiska hjälptext och [xUnits MTP-dokumentation](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform) användes för flaggorna. Inga VSTest-filter eller nya testpaket infördes. Exitkoden ovan är den faktiskt observerade koden, även om senare SDK-versioners dokumentation kan beskriva andra aggregeringsdetaljer.

Application.Tests är fortfarande tomt och endast dess separata steg behåller:

```text
dotnet test --project tests/TollFee.Application.Tests/TollFee.Application.Tests.csproj --configuration Release --no-build --ignore-exit-code 8
```

Det körde 0 tester och returnerade 0 med det uttryckliga undantaget. Undantaget tas bort när Application får sina första tester i M5. Ett direkt strikt test av hela solutionen körde 15 godkända domäntester och 0 Application-tester, men returnerade **8** för den tomma modulen. Därför är projektstegen det aktuella fullständiga CI-flödet; inget globalt nolltester-undantag används.

## Slutkontroller och begränsningar

Miljö: Windows x64 och .NET SDK 10.0.401, samma paket-/runner-versioner som i M1.

| Kontroll | Resultat |
|---|---|
| Restore av solutionen | Godkänd, exitkod 0. |
| Release-build av alla fem projekt | Godkänd, 0 fel och 0 varningar. |
| Strikt Domain-teststeg | 15 godkända, exitkod 0. |
| Avgränsat Application-steg | 0 tester; exitkod 0 med endast dess kod-8-undantag. |
| Rått solution-test utan undantag | 15 godkända, 0 testfel; exitkod 8 på grund av tomt Application.Tests. |
| Formatterings-/analyskontroll med `--severity info` | Godkänd, inga ändringar krävs. |
| Paketkontroll, inklusive transitiva beroenden | Inga kända sårbara paket rapporterades av de aktuella NuGet-källorna. Inga paket har ändrats eller lagts till. |
| Originalmaterial | Alla sex filer har samma längd och SHA-256 som motsvarande zip-post. Zip-arkivets egen SHA-256 och originalens Git-innehåll är oförändrade från M1. |

Roslyn MCP rapporterade att dess workspace inte var initialiserat; därifrån finns inga analyssvar att åberopa. Kompilatorn, SDK-/paketanalysatorerna, `dotnet format` och manuell granskning användes. GitHub Actions har inte körts på GitHub och Linux är inte verifierat; inget remote eller push ingår i arbetet.

## Kort egen granskning

- Ansvarsgränsen är ren: tariffen accepterar endast `TimeOnly` och returnerar `int`. Inga datum-, fordons-, period- eller takregler har smugit sig in. Domain har fortsatt inga projekt-/paketberoenden.
- Nio synliga, halvöppna intervall stämmer med kravtabellen. Exkluderade sluttider förhindrar luckor vid sekunder/ticks och tar bort originalets felaktiga tim-/minutvillkor.
- Tabellraden är privat och readonly, tabellen skrivskyddad och inte exponerad. Inga överflödiga interfaces, regelobjekt, valideringslager eller generiska mönster behövs.
- Tre teorier återanvänder testupplägget utan att återanvända produktionsregler för expected. Varje gränsrads tre assertions beskriver samma övergång. Tidsändpunkterna skapas direkt som `TimeOnly`, utan kulturberoende parsning.
- CA1822-fyndet åtgärdades utan diagnossuppression eller ändring av det planerade instanskontraktet. En liten tabell per tariffobjekt är en rimlig kostnad här.
- Inga tester som bara speglar enumdeklarationen har skapats. Fordonsbeteenden väntar till M4. Application- och Web-kod är oförändrad.

Inga arkitekturavvikelser eller kvarvarande konkreta kodproblem identifierades i denna egen granskning. Den ersätter inte en oberoende granskning. M3 och senare funktionalitet påbörjas först efter nästa uttryckliga instruktion.
