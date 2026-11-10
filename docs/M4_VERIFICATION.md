# M4 – dagsberäkning, periodisering och dagstak

Datum: 2026-11-10. Omfattning: M4 enligt utvecklingsplan version 2 samt den uttryckligen beställda kalenderkontrollen. M0–M3 är tidigare granskade. M4 är genomförd och lokalt verifierad, och inväntar användarens granskning. **M5 har inte påbörjats.**

## Implementerat och ändrade filer

| Fil | Ändring och ansvar |
|---|---|
| `src/TollFee.Domain/TollCalculator.cs` | Ny dagsberäkningsmotor: argumentkontroll, fordonsundantag, samordning av kalender/tariff, förankrade perioder och dagstak. |
| `src/TollFee.Domain/TollCalculation.cs` | Nytt sammanhängande, skrivskyddat dagsresultat med härledda summor och takstatus. |
| `src/TollFee.Domain/PassageAssessment.cs` | Ny förklaring per passage med ursprungligt index, avgift före gruppering, skäl och periodkoppling. |
| `src/TollFee.Domain/ChargeWindow.cs` | Ny periodredovisning med nummer, start, inkluderad slutgräns, maximum och debiterat belopp. |
| `tests/TollFee.Domain.Tests/TollCalculatorTests.cs` | Ny, 42 fall som täcker P01–P10/V01–V02 och kalenderkopplingen. |
| `src/TollFee.Domain/SwedishTollCalendar.cs` | Riktad heltalskorrigering för proleptisk påskberäkning. |
| `tests/TollFee.Domain.Tests/SwedishTollCalendarTests.cs` | Två tillagda regressioner för 1497; de 62 tidigare fallen är kvar. |
| `README.md` | Aktuell status, testantal, kalenderkorrigering och beräknings-/resultatkontrakt. |
| `docs/IMPLEMENTATION_PLAN.md` | Endast aktuell status och nästa godkännandegräns uppdaterade. Version 2 och regelbesluten behålls. |
| `docs/WORKING_ASSUMPTIONS.md` | Aktuell omfattning och verifieringsstatus för A03-exemplet uppdaterade. A01–A04 är oförändrade. |
| `docs/M4_VERIFICATION.md` | Denna nya rapport. |

Inga projekt, paket, interfaces, DTO-lager eller services har tillkommit. Domain saknar fortsatt projekt- och paketberoenden. Application, Web, tariffen, enumtyperna, bygginställningar och CI är oförändrade från M3.

## Inledande kalenderkontroll

Anmärkningen bekräftades före kalkylatorarbetet. [USNO beskriver Oudins formel](https://aa.usno.navy.mil/faq/easter) för gregoriansk påsk med heltalsdivision, men anger inget uttryckligt stöd för hela `DateOnly`-intervallet. Ett [närbesläktat Oudin-baserat paket, dateutil](https://dateutil.readthedocs.io/en/stable/_modules/dateutil/easter.html), dokumenterar 1583–4099 för sin gregorianska metod. Det paketets intervall är inte ett bevis för USNO-formelns exakta gränser, och paketet har inte lagts till i lösningen. M3:s proleptiska kontrakt behöver en egen kontroll.

Som oberoende referens användes [PTB:s Gauss/Lichtenberg-formel, ekvation (1)–(9)](https://www.ptb.de/cms/ptb/fachabteilungen/abt4/fb-44/ag-441/darstellung-der-gesetzlichen-zeit/wann-ist-ostern.html). En separat numerisk kontroll gav följande:

| Kontroll | Observerat utfall |
|---|---|
| Proleptisk påsk 1497 enligt PTB-formeln | 28 mars. |
| Oudin-uttrycket med C#-liknande trunkering | 4 april 1497. |
| Jämförelse för år 1–9999 | 78 skillnader mellan trunkeringsvarianten och PTB-referensen. |
| Samma jämförelse för 1583–9999 | 0 skillnader. |
| Golvkorrigerad variant mot PTB, år 1–9999 | 0 skillnader. |

Kontrollen var en tillfällig beräkning utanför repot som jämförde två aritmetikvarianter med PTB-referensen. Den är **inte** 9 999 extra xUnit-tester eller en verifiering av historiskt firad svensk påsk. PTB-referensen anropade ingen produktionskod. År 1497 ligger före den gregorianska reformen; här tillämpas samma gregorianska modell bakåt i tiden, utan juliansk konvertering.

Ett fokuserat publikt regressionstest lades till: 1497-03-26 ska vara `PublicHoliday` och 1497-04-02 ska ge `null`. Båda fredagarna gav assertionsfel mot M3-koden: 2 fel, 77 godkända, exitkod 2. Därefter ändrades en formelrad:

```csharp
// floor((century - 17) / 25), utan negativ heltalsdivision i C#.
int centuryCorrection = (century + 8) / 25 - 1;
```

För icke-negativa sekel är detta golvdivisionens identitet: täljaren flyttas en nämnare upp och 1 dras av efter divisionen. Övriga helgdagsregler och algoritmsteg behölls. Alla **79** tester passerade efter korrigeringen, innan M4-kalkylatorn påbörjades. Korrigeringen sparades i en separat commit. Den historiska [M3-rapporten](M3_VERIFICATION.md) beskriver läget före denna korrigering.

## Beräkningsalgoritm och ansvar

`TollCalculator` tar verklig `TollTariff` och `SwedishTollCalendar` i konstruktorn och avvisar saknade beroenden. Det publika, synkrona kontraktet är:

```csharp
TollCalculation Calculate(
    DateOnly date,
    VehicleType vehicleType,
    IReadOnlyList<TimeOnly> passageTimes)
```

1. Avvisa null-lista med `ArgumentNullException` och okänd enum med `ArgumentOutOfRangeException`, innan datum- eller fordonsundantag kan dölja felet. En tom lista är giltig.
2. Bestäm dagsundantag: den privata enumkontrollen omfattar A01:s sex kategorier. `Car` är skattepliktig. Fordon prioriteras framför kalendern, som i sin tur prioriteras framför avgiftsfri tid.
3. Skapa en stabilt sorterad kopia av `(Time, OriginalIndex)`. Ursprungligt radindex är nollbaserat; dubbletter behålls i ursprunglig ordning. Anroparens lista ändras inte.
4. Bedöm varje passage. Fordons-/datumundantag ger 0 och valt skäl; annars används tariffen. Avgift 0 får ingen period enligt A03-B. Avgiftsfri tid får `OutsideChargingHours` när inget högre prioriterat undantag gäller.
5. För positiv avgift: starta en period om ingen finns eller om hela tidsdifferensen från senaste periodens ankare är **större än** 60 minuter. Annars uppdateras endast maximum. Tidsdifferensen använder `ToTimeSpan()` med tickprecision. Periodnumret är ettbaserat. En nollavgiftspassage ändrar inget periodtillstånd.
6. När alla maximum är färdiga fördelar den privata `ApplyDailyCap` högst 60 kr på perioderna i kronologisk ordning. Även senare perioder skapas när återstående belopp är 0. Slutgränsen räknas som start + 60 minuter och ingår i resultatet.
7. Skapa ett stabilt dagsresultat. Summa maximum ger `UncappedTotalSek`; summa debiteringar ger `TotalSek`. Reduktion och takstatus härleds. Takstatus är true även vid exakt 60 kr utan reduktion.

`DailyCapSek` och `SingleChargeDuration` ägs enbart av kalkylatorn. Tariffens tidsintervall och kalenderns datumregler återimplementeras inte. Sorteringen kostar O(n log n), genomgångarna O(n) och minnet O(n). För uppgiftens tariff kan en positiv periodstart som senast vara före 18:30; slutgränsen en timme senare korsar därmed inte midnatt.

Exemplet 06:00, 07:01, 08:02, 09:03, 15:30 ger maximum **8, 18, 13, 8, 18**, summa **65 kr**. Debiteringarna blir **8, 18, 13, 8, 13**, total **60 kr** och reduktion **5 kr**. En samdebiterad passage eller en passage efter uppnått tak klassas inte som ett fordons-/kalenderundantag.

## Resultatmodeller och inkapsling

De tre resultattyperna är förseglade klasser med interna konstruktorer och endast läsbara egenskaper. Externa konsumenter kan varken skapa motsägande resultat med publika konstruktorer eller ändra belopp, skäl och kopplingar. Klasser valdes för ett tydligt läskontrakt utan publika `init`-/`with`-vägar; planen kräver inte records.

`TollCalculation` tar egna arraykopior av passage- och periodsekvenserna och exponerar dem med `Array.AsReadOnly`. Ett publikt `IReadOnlyList` döljer därmed inte bara en ändringsbar lista som anroparen äger. Barnobjekten är också oföränderliga. Summor räknas från de lagrade perioderna; separata, godtyckliga totalsummor eller takflaggor kan inte skickas in.

Algoritmens lokala listor och tupler är tillfälligt arbetsminne. Inget tillstånd sparas mellan anrop. Det finns inga extra resultat-DTO:er, mappers, builders, generella Result-ramverk eller publika testhjälpare.

## Testfamiljer och faktiska antal

Alla kalkylatortester använder verklig tariff och kalender, som standard med datum 2026-11-09. Expected-belopp och perioddata är explicita krav-/plangrundade förväntningar, inte anrop till produktionsalgoritmen. AAA och namnen `Calculate_State_ExpectedBehavior` följer projektets stil.

| Grupp | Upptäckta fall | Vad som verifieras |
|---|---:|---|
| P02 | 2 | Periodmaximum debiteras en gång, även när senare avgifter sjunker. |
| P03 | 3 | Exakt 60 minuter, +1 tick och +1 minut; belopp, periodantal och kopplingar. |
| P04/P05 | 2 | Nytt ankare efter glapp samt förankrad i stället för rullande gruppering. |
| P01 | 3 | En passage, tom lista och enbart avgiftsfria tider inklusive dygnsändpunkter. |
| P07 | 3 | 13 kr med/utan den extra 05:50-passagen; avgiftsfri 18:30 efter positiv passage. |
| V02 | 6 | Null-lista samt enum 999/−1 på vanlig dag och i juli, även med tom lista. |
| V01 och orsakernas prioritet | 8 | Bil, alla sex undantagskategorier och fordonsundantag före kalender/tid. |
| Kalenderkoppling | 4 | Ett representativt fall per kalenderorsak, utan att upprepa hela kalenderns datumsvit. |
| P06/P10 och resultatinkapsling | 4 | Osorterat, stabila dubbletter/index, oförändrad indata, snapshot och avvisade mutationsförsök via `IList`. |
| P08 | 4 | 47, exakt 60 och 65 kr samt fortsatt redovisning efter taket; maximum, debiteringar, summor, reduktion och takstatus. |
| P09 | 3 | Midnattsnära tider följda av nästa dag, separat tak per dag och fordonsbyte mellan anrop. |
| **Nya kalkylatorfall** | **42** | 22 testmetoder: nio teorier och 13 fakta. |
| Kalender, inklusive två nya regressioner | **64** | De 62 M3-fallen är kvar. |
| Oförändrade tarifftester | **15** | Samtliga M2-fall är kvar. |
| **Totalt Domain.Tests** | **121** | **121 körda, 121 godkända, 0 fel, 0 överhoppade.** |

Upptäckten kontrollerades separat med native MTP:s `--list-tests`: **121** listade testfall, fördelade 42/64/15 mellan klasserna. Application.Tests innehåller fortsatt **0** tester.

## Observerad Red–Green

Varje röd körning nedan kompilerade och gav assertions-/kontraktsfel, inte ett fel på grund av saknade typer. Antalen inkluderar samtliga tidigare domäntester:

| Steg | Faktiskt rött utfall | Grönt efter ändring |
|---|---|---|
| Kalender 1497 | 2 fel av 79, exitkod 2. | 79 godkända, exitkod 0. |
| P02 mot kalkylatorstub | 2 fel av 81, exitkod 2. | 81 godkända, exitkod 0. |
| P03, periodgräns | 2 fel av 84, exitkod 2. | 84 godkända, exitkod 0. |
| A03-B, avgiftsfria passager | 3 fel av 92, exitkod 2. | 92 godkända, exitkod 0. |
| Null-listans argumentkontrakt | 2 fel av 94, exitkod 2; LINQ:s parameternamn var inte domänkontraktets. | 94 godkända, exitkod 0. |
| Okänd enum | 4 fel av 98, exitkod 2. | 98 godkända, exitkod 0. |
| Fordonsundantag och prioritet | 7 fel av 106, exitkod 2. | 106 godkända, exitkod 0. |
| Kalenderkoppling | 4 fel av 110, exitkod 2. | 110 godkända, exitkod 0. |
| Dagstak | 2 fel av 118, exitkod 2. | 118 godkända, exitkod 0. |

P04/P05 och basfallen lades till efter den generella periodiseringen och var direkt gröna (88 totalt). Sorterings-/snapshotfallen var också direkt gröna (114 totalt), liksom de sista oberoende anropen (121 totalt). Ingen separat röd cykel påstås för dessa kompletteringar. Slutlig formattering/refaktorering följdes av nytt grönt bygge och alla 121 tester.

Originalet har inte kompilerats eller körts. Regressionerna skyddar mot statiskt identifierade feltyper i den nya implementationen; de är inte jämförande körningar mot originalkoden.

## Slutverifiering och CI

Miljö: Windows x64 och .NET SDK **10.0.401**, med oförändrade paketversioner och projektreferenser.

| Kontroll | Observerat slutresultat |
|---|---|
| `dotnet restore TollFeeCalculator.slnx` | Godkänd, exitkod 0. |
| `dotnet build TollFeeCalculator.slnx --configuration Release --no-restore` | Alla fem projekt byggda, **0 fel och 0 varningar**, exitkod 0. |
| Strikt Domain-teststeg | **121/121 godkända**, exitkod 0. Samtliga M2-/M3-fall ingår. |
| Separat testupptäckt | **121** fall, exitkod 0. |
| Application-teststeg | 0 tester, exitkod 0 med endast dess begränsade kod-8-undantag. |
| `dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info` | Godkänd, exitkod 0; inga ändringar krävs. |
| Paketkontroll inklusive transitiva beroenden | Inga kända sårbara paket rapporterades av de aktuella NuGet-källorna. Inga paket ändrade eller tillagda. |
| Originalintegritet | Sex av sex filer exakt byteidentiska med respektive zip-post; arkivets SHA-256 oförändrad. |
| Avgränsning och Git-diff | Endast de elva inledningsvis listade filerna. Inga genererade filer eller hemligheter tillagda. |

Formatteringen hittade först förslag om collection expressions och xUnits tydligare `IsType(..., exactMatch: false)`. CA1859 föreslog konkret `List` för den privata takhjälparens parameter, som bara anropas med den lokala listan. Förslagen åtgärdades utan suppressioner eller ändringar av publika skrivskyddade kontrakt. Slutbygge, tester och formatteringskontroll kördes efter ändringarna.

Roslyn MCP:s diagnostik- och antipatternverktyg svarade `Workspace has not been initialized`. Ingen lyckad MCP-analys påstås. Kompilator-/SDK-/xUnit-analysatorer, formattering, riktad textsökning och manuell kodgranskning användes i stället.

CI-konfigurationen ändrades inte. Följande exakta Domain-kommando kräver minst ett test och ignorerar inga felkoder:

```text
dotnet test --project tests/TollFee.Domain.Tests/TollFee.Domain.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
```

En kontrollerad felinjektion ändrade tillfälligt periodvillkoret från `> SingleChargeDuration` till `>= SingleChargeDuration`. Felversionen byggde; det exakta kommandot ovan gav **1 fel, 120 godkända och exitkod 2**. Testet för exakt 60 minuter upptäckte felet. Källfilens bytes återställdes i `finally`; korrekt kod byggdes om och alla 121 tester passerade igen. Felversionen ingår inte i någon commit.

Endast det tomma Application-projektet behåller sitt tidigare undantag:

```text
dotnet test --project tests/TollFee.Application.Tests/TollFee.Application.Tests.csproj --configuration Release --no-build --ignore-exit-code 8
```

Det undantaget ska tas bort när de första verkliga Application-testerna tillkommer i M5. M2:s separata kontroll av nolltester gav exitkod 8; den har inte upprepats här eftersom workflow och runner är oförändrade. GitHub Actions har **inte körts på GitHub**, och Linux-körning påstås inte. Web har inte startats om inom M4; dess kod och tidigare webbgrund är oförändrade.

Originalarkivets SHA-256 är fortsatt `39A2788A4929BE6879BB557726E4426147B90DD2752C1151D06425EE932E1827`. Se [integritetsmanifestet](ORIGINAL_INTEGRITY.md). Git jämfört med M3-commit `e9530a3` visar inga ändringar i original, tariff, enumtyper, tarifftester, Application, Web, bygg-/paketfiler eller workflow.

## Kritisk egen kodgranskning och kvarvarande antaganden

- **Ansvar:** kalkylatorn håller ihop dagsberäkningen och äger tak/längd/fordonsundantag. Tariff och kalender behåller sina separata ansvar. Application har inte fått ett vidarebefordrande skal eller förtida användningsfall.
- **Algoritm:** positiv avgift krävs för periodkoppling. Ankaret flyttas endast vid ny period. Hela tidsdifferensen jämförs och maximum sparas, utan att första passageavgiften upprepade gånger dras från en totalsumma.
- **Redovisning:** periodmaximum och debiterat belopp är skilda värden. Inget avbrott sker vid 60 kr. Summor kommer från perioderna och testen granskar fördelningen, inte bara slutbeloppet.
- **Muterbarhet:** eget sorteringsminne, get-only-objekt och kopierade skrivskyddade samlingar. Tester granskar inputordning, dubbletter, senare inputändring, listmutationsförsök och oberoende anrop. Inget globalt muterbart beräkningstillstånd finns.
- **Testkvalitet:** grupperade förväntningar för samma beteende, explicita belopp och verkliga regler. Endast fyra representativa kalenderkopplingar upprepas i kalkylatorn. Inga mocks, deklarationstester av enumen eller privata test-API:er införs.
- **Enkelhet:** tre nödvändiga redovisningsnivåer och en kalkylator; tillfälliga lokala tupler behöver ingen extra domäntyp. Den privata takhjälparen gör de två algoritmfaserna synliga. Inga omotiverade lager eller beroenden identifierades.

Inga kvarvarande konkreta kodproblem identifierades i egen granskning. Det är inte ett utlåtande från en separat granskare. Ingen större arkitekturavvikelse behövdes. Valet av slutna klasser och den riktade aritmetikkorrigeringen följer kontraktets inkapsling respektive datumomfattning; kalendern skrevs inte om.

**A01–A04 är fortfarande våra godkända arbetsantaganden, inte bekräftade förtydliganden från företaget.** Periodgränsens inklusivitet, förankringen och A03-B ska inte framställas som entydiga formuleringar i kravfilen. Datum och tider är svenska lokala kalender-/klockvärden. Proleptisk gregoriansk beräkning innebär inte historisk svensk lagstiftning. Varje anrop gäller ett fordon och en dag; ingen identitet, lagring eller sammanslagning mellan anrop finns.

## Lokala commits och nästa gräns

1. `57fa9bb fix: preserve proleptic Easter calculation before Gregorian adoption` – riktad kalenderkorrigering och två regressioner, verifierade före M4-arbetet.
2. `891d7b0 feat: calculate anchored charge windows and daily cap` – kalkylator, tre resultattyper och 42 testfall.
3. `docs: record M4 calculation verification` – denna rapport samt README, planstatus och arbetsantagandenas aktuella omfattning. Den slutliga dokumentationshashen fås med `git log -1 --oneline -- docs/M4_VERIFICATION.md` och redovisas i leveransmeddelandet.

Inget remote är konfigurerat; inget har pushats eller publicerats. Arbetet avslutas efter M4. M5 kräver användarens nästa uttryckliga godkännande.
