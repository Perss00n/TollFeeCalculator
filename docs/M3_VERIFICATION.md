# M3 – svensk kalender: implementation och verifiering

Datum: 2026-11-10. Omfattning: endast M3 enligt utvecklingsplan version 2. M0–M2 är tidigare godkända. M3 är genomförd och lokalt verifierad, och inväntar användarens granskning. M4 har inte påbörjats.

## Implementation och ändrade filer

| Fil | Ändring och ansvar |
|---|---|
| `src/TollFee.Domain/SwedishTollCalendar.cs` | Ny, fristående datumkalender med privat helgdags- och påskberäkning. |
| `src/TollFee.Domain/TollFreeReason.cs` | Ny enum med de sex överenskomna orsakerna. Kalendern använder endast de fyra datumrelaterade värdena. |
| `tests/TollFee.Domain.Tests/SwedishTollCalendarTests.cs` | Ny, åtta teorier med 62 kalenderfall genom det publika kontraktet. |
| `README.md` | Uppdaterad status, testantal, kalenderansvar och länk till denna rapport. |
| `docs/IMPLEMENTATION_PLAN.md` | Endast aktuell status och nästa godkännandegräns uppdaterade; version 2 och dess regelbeslut behålls. |
| `docs/WORKING_ASSUMPTIONS.md` | Aktuell auktoriserad omfattning uppdaterad till M3. A01–A04 är oförändrade. |
| `docs/M3_VERIFICATION.md` | Denna nya rapport. |

`GetFreeReason(DateOnly date)` returnerar `TollFreeReason?`: `null` betyder att kalendern inte ger något avgiftsundantag. Prioriteten är **July → Weekend → PublicHoliday → DayBeforePublicHoliday**. Exempelvis får nationaldagen på en lördag orsaken `Weekend`, och juldagen prioriteras framför att den också föregår annandag jul.

Kalendern känner inte till tariff, fordon, klockslag, perioder, dagstak, Application eller Blazor. Domain har fortsatt inga projekt- eller paketberoenden. Inga paket, interfaces, generella regelmotorer eller publika testhjälpare har införts. Tariff och kalender kopplas inte ihop förrän i M4.

## Kalenderregler och påskalgoritm

En privat skrivskyddad tabell innehåller sex återkommande datum: 1 januari, 6 januari, 1 maj, 6 juni, 25 december och 26 december. Midsommardagen är lördagen 20–26 juni; alla helgons dag är lördagen 31 oktober–6 november. Alla söndagar är allmänna helgdagar, vilket även omfattar påskdagen och pingstdagen. Dessa datumregler stämmer med [lagen om allmänna helgdagar](https://www.riksdagen.se/sv/dokument-och-lagar/dokument/svensk-forfattningssamling/lag-1989253-om-allmanna-helgdagar_sfs-1989-253/).

Påskdagen beräknas privat med **J.-M. Oudins gregorianska algoritm från 1940**, dokumenterad av [U.S. Naval Observatory](https://aa.usno.navy.mil/faq/easter). Beräkningen använder heltalsaritmetik, årets position i 19-årscykeln, sekelkorrigeringar och veckodagsjustering. Två epaktundantag för värdena 29 respektive 28 med cykelposition minst 11 korrigeras före veckodagsberäkningen. Därifrån härleds långfredagen (−2 dagar), annandag påsk (+1) och Kristi himmelsfärdsdag (+39).

Påskdagen och pingstdagen behöver inte egna grenar: de täcks av söndagsregeln och får `Weekend` enligt prioriteten. Att enbart testa dessa söndagar skulle däremot inte verifiera påskformeln. Därför innehåller testerna även påskberoende vardagar, kontrollfredagar och en riktad felinjektion.

Dagen före kontrolleras med den privata frågan **är nästa dag en allmän helgdag?** Den anropar inte `GetFreeReason` rekursivt. Därmed blir varken alla fredagar, 30 juni eller 30 december avgiftsfria. Den 31 december hanteras uttryckligen som dagen före nyårsdagen före ett eventuellt `AddDays(1)`. Detta behåller orsakernas prioritet och undviker overflow även vid `DateOnly.MaxValue`. Övriga nästa-dag-anrop är inom intervallet; påskens datumförskjutningar stannar inom samma år.

Kontraktet accepterar hela `DateOnly`-intervallet, år 1–9999. Samma moderna återkommande regler används över intervallet i den proleptiska gregorianska kalendern. Det innebär inte att historiska svenska helgdagslagar eller skatteregler simuleras. Ingen klocka, tidszon, kulturberoende parsning eller extern tjänst används vid beräkning.

## Oberoende datumfixturer

2026 och 2027 täcker både april- och marspåsk. [USNO:s kalender för 2026](https://aa.usno.navy.mil/api/observances/christian?year=2026) anger påskdagen 5 april, långfredagen 3 april, himmelsfärdsdagen 14 maj och pingstdagen 24 maj. [Motsvarande kalender för 2027](https://aa.usno.navy.mil/api/observances/christian?year=2027) anger 28 mars, 26 mars, 6 maj respektive 16 maj. Annandag påsk och dagarna före härleddes som kalenderdatum från dessa fixturer, inte genom produktionsalgoritmen.

Ytterligare explicit förväntade påskdatum hämtades ur [U.S. Census Bureaus datumtabell](https://www.census.gov/data/software/x13as/genhol/easter-dates.html). Långfredagarna nedan räknades som två kalenderdagar före de publicerade datumen och skrevs in som testdata:

| År | Publicerad påskdag | Långfredag i test | Vanlig fredag som negativ kontroll |
|---|---|---|---|
| 1900 | 15 april | 13 april | 20 april |
| 1954 | 18 april | 16 april | 23 april |
| 1981 | 19 april | 17 april | 24 april |
| 2000 | 23 april | 21 april | 28 april |
| 2038 | 25 april | 23 april | 16 april |

Dessa år prövar sekelhantering, de två epaktundantagen och en sen påsk. Förväntade resultat beräknas aldrig med kalenderns privata hjälpfunktion. Källorna används som utvecklingsunderlag; applikationen har inget nätverksberoende.

## TDD – faktiskt observerad Red–Green

Första testet var exakt **2026-07-08 → July**. Mot en kompilerbar stub som returnerade `null` blev utfallet ett assertionsfel, inte ett kompileringsfel. Den minsta juliimplementationen gjorde testet grönt. Därefter utökades tester och implementation stegvis:

| Steg | Rött: faktiskt utfall inklusive befintliga M2-tester | Grönt efter implementation |
|---|---|---|
| Juli 2026-07-08 | 1 fel av 16, exitkod 2; förväntat `July`, faktiskt `null`. | 16 godkända, exitkod 0. |
| Juli konsoliderad till teori, vardag och helg | 2 fel av 23, exitkod 2. | 23 godkända, exitkod 0. |
| Fasta helgdagar | 4 fel av 29, exitkod 2. | 29 godkända, exitkod 0. |
| Dagar före helgdag och negativa kontroller | 4 fel av 38, exitkod 2. | 38 godkända, exitkod 0. |
| Påskberoende och lördagsbundna helgdagar | 14 fel av 63, exitkod 2. | 63 godkända, exitkod 0. |

Det första julifallet konsoliderades i teorin i stället för att behållas dubbelt. Slutligen tillkom 10 oberoende påskfixturer och fyra fall vid `DateOnly`-gränserna: 77 godkända. Dessa sista kontroller var gröna direkt mot den redan implementerade algoritmen; ingen separat röd cykel påstås för dem.

Originalets årslåsning har endast granskats statiskt. Regressionstestet visar den nya kalenderns beteende. **Originalkoden har inte kompilerats eller körts**, och resultaten ovan är inte en jämförande körning av original och ny kod.

## Slutlig testtäckning och upptäckt

| Testfamilj | Separat upptäckta fall | Syfte |
|---|---:|---|
| Juli, K01 | 5 | 2025–2027 samt juli före både lördag och söndag i prioriteten. |
| Vardag och helger, K01 | 3 | Vanlig måndag ger `null`; lördag och söndag ger `Weekend`. |
| Fasta helgdagar, K02 | 6 | Alla sex datum; korrekt prioritet när de sammanfaller med helg eller föregår annan helgdag. |
| Helgdagsaftnar och kontrollfall, K02/K05/K06 | 9 | Bland annat 5 juni, julafton, årsskifte, 30 juni, vanlig fredag, 30 december och skottdag. |
| Påskberoende helgdagar, K03 | 14 | Vardagseffekter och dagar före i mars/april 2026–2027; påsk-/pingstsöndagar som kompletterande kontroller. |
| Midsommar och alla helgons dag, K04 | 11 | Fredagar avslöjar helgdagarnas placering; båda datumintervallens ändar och negativa fall utanför intervallen. |
| Oberoende påskfixturer | 10 | Fem långfredagar samt fem vanliga fredagar; bland annat algoritmens sällsynta korrigeringar. |
| Datumgränser | 4 | 0001-01-01/02 och 9999-12-30/31: rätt resultat utan overflow. |
| Oförändrade T01–T03 från M2 | 15 | Tariffregressioner och tidsgränser. |
| **Totalt Domain.Tests** | **77** | **62 kalenderfall i åtta teorier + 15 tariffall i tre teorier.** |

Native MTP:s `--list-tests` upptäckte **77** tester. Det strikta Domain-steget körde **77**, godkände **77**, hade **0 fel och 0 överhoppade**. Det separata urvalet `--filter-class TollFee.Domain.Tests.TollTariffTests` körde och godkände samtliga **15** M2-fall. Application.Tests har fortsatt **0** tester.

## CI och kontrollerad felinjektion

CI-konfigurationen är oförändrad från M2. Det strikta domänkommandot är:

```text
dotnet test --project tests/TollFee.Domain.Tests/TollFee.Domain.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
```

För att kontrollera både testernas känslighet och felstatusen togs påskalgoritmens två epaktkorrigeringar tillfälligt bort. Felversionen kompilerade utan varningar. Det exakta kommandot ovan körde 77 tester och gav **4 assertionsfel, 73 godkända och exitkod 2**: långfredagarna 1954-04-16 och 1981-04-17 missades, medan de vanliga fredagarna 1954-04-23 och 1981-04-24 blev felaktigt klassade som helgdagar. Dessa vardagsfall kan alltså upptäcka fel även när söndagstester skulle vara gröna.

Källfilens ursprungliga bytes återställdes i `finally`. Efter ombyggnad passerade alla 77 tester igen. Felversionen ingår inte i leveransen. Teststeget ignorerar inga felkoder. M2:s separata nolltestkontroll gav exitkod 8; den kontrollen har inte upprepats i M3 eftersom workflow och runner är oförändrade.

Endast Application-projektets redan dokumenterade undantag behålls:

```text
dotnet test --project tests/TollFee.Application.Tests/TollFee.Application.Tests.csproj --configuration Release --no-build --ignore-exit-code 8
```

Det steget körde 0 tester och returnerade 0 med undantaget. Undantaget tas bort när de första Application-testerna tillkommer i M5. Inga meningslösa tester eller globala nolltestundantag har skapats.

## Slutkontroller

Miljö: Windows x64, .NET SDK **10.0.401** och oförändrade paketversioner från M2. Följande kontroller avser korrekt, återställd slutkod:

| Kontroll | Faktiskt resultat |
|---|---|
| `dotnet restore TollFeeCalculator.slnx` | Godkänd, exitkod 0. |
| `dotnet build TollFeeCalculator.slnx --configuration Release --no-restore` | Alla fem projekt byggda; **0 fel, 0 varningar**, exitkod 0. |
| Strikt Domain-teststeg | **77/77 godkända**, exitkod 0. |
| Separat M2-urval | **15/15 godkända**, exitkod 0. |
| Separat upptäckt med `--list-tests` | **77**: 62 kalenderfall och 15 tariffall. |
| Avgränsat Application-steg | 0 tester, exitkod 0 med endast dess kod-8-undantag. |
| `dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info` | Godkänd, exitkod 0; inga ändringar krävs. |
| Paketkontroll inklusive transitiva beroenden | Inga kända sårbara paket rapporterades av de aktuella NuGet-källorna. Inga paket ändrade eller tillagda. |
| Originalmaterial | Alla sex filer har samma längd och SHA-256 som sina zip-poster och är oförändrade i Git. Zip-arkivets egen SHA-256 överensstämmer med M0-manifestet. |
| Avgränsning | Tariff, `VehicleType`, M2-tester, Application, Web, bygginställningar, paket och CI är oförändrade jämfört med M2-commit `c21d93a`. |

Originalarkivets SHA-256 är fortsatt `39A2788A4929BE6879BB557726E4426147B90DD2752C1151D06425EE932E1827`. Filmanifestet finns i [ORIGINAL_INTEGRITY.md](ORIGINAL_INTEGRITY.md). Endast de sju käll-/dokumentationsfilerna i inledningen ingår i M3; inga genererade filer eller hemligheter har lagts till.

GitHub Actions har **inte körts på GitHub**. Verifieringen är lokal på Windows; Linux-körning påstås inte. Inget remote är konfigurerat och inget har pushats eller publicerats. Web är oförändrat och har inte startats om inom M3; detta är ingen ny verifiering av webbgränssnittet.

## Avslutande egen kodgranskning

- En klass äger datumundantagen. `IsPublicHoliday` används för både dagens helgdag och morgondagens helgdag, utan att juli eller helgundantag sprids rekursivt till vardagar.
- Prioriteten uttrycks i ett enda ordnat flöde. Tester täcker överlapp mellan juli/helg, helg/helgdag och helgdag/dag före helgdag.
- En liten privat påskfunktion och två lördagsregler är tillräckliga. Den fasta tabellen är skrivskyddad och exponeras inte. Ingen extra tjänst, konfiguration eller hierarki behövs.
- Vardagseffekter, oberoende förväntningar, negativa kontrollfredagar och den observerade felinjektionen minskar risken för falsk trygghet från söndagsfallen. Inga privata hjälpare exponeras för tester.
- Decembergränsen är hanterad före datumaddition; påskens förskjutningar kan inte lämna året. Ändpunkterna provas genom det publika kontraktet.
- M2-kod och dess tester är oförändrade och gröna. Nullable, klammerparenteser, oanvända using-direktiv och kompilator-/analysatorvarningar har kontrollerats med bygge och formattering.

Inga kvarvarande konkreta kodproblem identifierades i denna egen granskning. Den ersätter inte en oberoende granskning. Inga arkitektur- eller omfattningsavvikelser behövdes: Oudin är en dokumenterad gregoriansk algoritm inom planens valfrihet; Meeus/Jones/Butcher nämns där som exempel. De kompletterande årtalen motiveras av de faktiska algoritmriskerna och är samlade i en teori.

A01–A04 kvarstår som **våra godkända arbetsantaganden, inte förtydliganden från företaget**. A04:s kalenderregler är implementerade; varken aktuella verkliga skatteregler eller historiska lagändringar ersätter kodprovets krav. Inga belopp eller integrerade beräkningar har verifierats i M3. M4 kräver nästa uttryckliga godkännande.

## Lokala commits

1. `3c8bc23 feat: calculate Swedish toll-free dates across years` – kalender, enum och tester.
2. `docs: record M3 calendar verification` – denna rapport, README och status i plan/arbetsantaganden. Rapporten ingår själv i dokumentationscommiten; dess hash hämtas med `git log -1 --oneline -- docs/M3_VERIFICATION.md` och redovisas i leveransmeddelandet.

Ingen publicering eller push har gjorts.
