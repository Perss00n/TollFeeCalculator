# TollFeeCalculator

Ett C#/.NET-kodprov för att beräkna trängselskatt i Göteborg enligt den medföljande kravspecifikationen. Fokus är korrekt affärslogik, testbarhet och en liten Onion/Clean Architecture med tydliga ansvar.

## Status

Utvecklingsplan version 2 är godkänd. **M0–M6 är genomförda lokalt.** M0–M5 är granskade och godkända av användaren; M6 inväntar granskning. Startsidan har nu ett fungerande Blazor-formulär med dynamiska tidsrader, fältvalidering och förklarad passage-/periodredovisning. M7 är inte påbörjad.

Grunden är .NET 10, Blazor Web App med Interactive Server, tre produktionsprojekt och xUnit.net v3 med Microsoft.Testing.Platform. Domain innehåller `TollCalculator`, `TollTariff`, `SwedishTollCalendar`, tre resultatmodeller och enumtyperna `VehicleType` och `TollFreeReason`. Application innehåller `CalculateDailyToll`, `DailyTollRequest` och `DailyTollResponse`. Ingen databas, inloggning eller administration ingår i MVP.

## Underlag och beslut

- [Utvecklingsplan version 2](docs/IMPLEMENTATION_PLAN.md), inklusive spårbarhet från original till nya ansvar i avsnitt 2.5.
- [Godkända arbetsantaganden A01–A04](docs/WORKING_ASSUMPTIONS.md). Dessa är våra arbetsantaganden, inte bekräftade förtydliganden från företaget.
- [Original och SHA-256-kontroll](docs/ORIGINAL_INTEGRITY.md). Alla sex originalfiler finns oförändrade i `original/` och ska inte kompileras i den nya lösningen.
- [M0/M1: verifiering och tekniska anpassningar](docs/M0_M1_VERIFICATION.md).
- [M2: TDD, testfall, CI-kontroller och egen kodgranskning](docs/M2_VERIFICATION.md).
- [M3: kalenderregler, oberoende datumfixturer, TDD och verifiering](docs/M3_VERIFICATION.md).
- [M4: dagsberäkning, perioder, tak, kalenderkorrigering och verifiering](docs/M4_VERIFICATION.md).
- [M5: användningsfall, validering, DI och strikt CI](docs/M5_VERIFICATION.md).
- [M6: verkliga webbläsartester, gränssnitt och verifieringsbilder](docs/M6_VERIFICATION.md).

`original/Krav.txt` styr kodprovets regler och belopp. Verkliga aktuella skatteregler ersätter inte uppgiftens krav. Ursprungskoden är statiskt granskad; dess beteende har inte verifierats genom körning.

## Starta lokalt

Installera .NET 10 SDK. Verifierad version är **10.0.401**; `global.json` tillåter stabila patchuppdateringar inom samma SDK-featureband.

Kör följande från projektroten, där `TollFeeCalculator.slnx` ligger:

```text
dotnet restore TollFeeCalculator.slnx
dotnet build TollFeeCalculator.slnx --configuration Release --no-restore
dotnet run --project src/TollFee.Web --configuration Release --no-build --launch-profile http
```

Öppna [http://127.0.0.1:5128](http://127.0.0.1:5128). Avsluta med Ctrl+C. Den lokala utvecklingsprofilen använder HTTP på loopback och kräver inget HTTPS-certifikat. Den är ingen driftsättningskonfiguration.

Profilen sätter `Development`, vilket laddar SDK:ns statiska webbresurser för lokal körning från källträdet. Produktionsstart från publicerad utmatning verifieras i M7.

## Använd webbapplikationen

Välj fordonstyp och datum, ange dagens passagetider och välj **Beräkna trängselskatt**. Tiderna avser svensk lokal tid i Göteborg. Lägg till eller ta bort rader efter behov; även noll passager är giltigt. Inga fordons- eller datumvärden är förvalda.

Resultatet visar total, avgiftsfria skäl, periodernas tidsgränser/maximum och dagstakets påverkan. Ändrad indata eller tillagda/borttagna rader rensar tidigare resultat och fel. Valideringen körs på nytt vid nästa beräkningsförsök. Formulärstate är inte beständigt vid omladdning eller förlorad circuit.

[Datorvy](docs/images/m6-desktop.jpg) · [Mobilvy, emulerad skärmbredd](docs/images/m6-mobile.jpg)

## Tester och kodstil

Domain.Tests innehåller **121 upptäckta, körda och godkända testfall**: 15 tariffall, 64 kalenderfall och 42 kalkylatorfall. Samtliga är oförändrade från M4. Application.Tests har **21 upptäckta, körda och godkända testfall** för E01/E02, request-snapshot och svarskontraktets inkapsling. Kör båda projekten strikt:

```text
dotnet test --project tests/TollFee.Domain.Tests/TollFee.Domain.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
dotnet test --project tests/TollFee.Application.Tests/TollFee.Application.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info
```

CI använder dessa två separata teststeg. Båda kräver minst ett kört test och inget felutfall ignoreras. Avsiktliga assertionsfel har verifierats ge exitkod 2, och noll matchande tester har gett exitkod 8 för båda projekten. Det tidigare undantaget för tomt Application.Tests är borttaget.

Hela solutionen kan också testas med följande verifierade kommando, som nu kör **142 godkända tester** och returnerar exitkod 0:

```text
dotnet test --solution TollFeeCalculator.slnx --configuration Release --no-build
```

Nullable, byggvarningar som fel och stilkontroller aktiveras gemensamt. Klammerparenteser krävs i kontrollblock. Oanvända using-direktiv kontrolleras av formatteringssteget på `info`-nivå; teknisk bakgrund finns i verifieringsrapporten.

M6 behåller samtliga 142 tester oförändrade. U01–U04 har kontrollerats med verklig Chrome-interaktion på Windows, inklusive tangentbord och skärmbredderna 1440, 768, 390 och 320 px. Inget UI-testramverk har lagts till. Fysisk mobil, skärmläsare och en annan servertidszon är inte verifierade; detaljer finns i M6-rapporten.

## Projekt och beroenden

```text
TollFeeCalculator.slnx
src/
  TollFee.Domain/              inga projektreferenser
  TollFee.Application/         → Domain
  TollFee.Web/                 → Application och Domain
tests/
  TollFee.Domain.Tests/        → Domain
  TollFee.Application.Tests/   → Application
docs/
original/                     oförändrat referensmaterial
.github/workflows/ci.yml
```

Domain äger affärsreglerna. `TollTariff.GetRate(TimeOnly)` använder en privat, skrivskyddad tabell med halvöppna tidsintervall och ger hela kronor i SEK. Den känner inte till `VehicleType`, datum, kalender, periodisering eller dagstak.

`SwedishTollCalendar.GetFreeReason(DateOnly)` hanterar endast datum och returnerar `null` för en vanlig dag. Prioriteten är `July` → `Weekend` → `PublicHoliday` → `DayBeforePublicHoliday`. Fasta datum och beräknade rörliga helgdagar gäller oberoende av år. Dagen före kontrolleras mot nästa dags allmänna helgdag, inte mot nästa dags avgiftsfrihet. M4 korrigerar en heltalsdivision för proleptiska år före den gregorianska kalenderns införande; det innebär ingen historisk svensk kalendermodell.

`TollCalculator.Calculate(date, vehicleType, passageTimes)` använder verklig tariff och kalender. Den validerar argument, prioriterar fordonsundantag och sorterar en kopia stabilt. Bara passager med positiv avgift bildar förankrade perioder, med exakt 60 minuter inkluderade. Periodmaximum summeras före tak, därefter fördelas högst 60 kr kronologiskt. Alla passager redovisas, även efter uppnått tak.

`TollCalculation` samlar dag, kategori, belopp och skrivskyddade listor av `PassageAssessment` och `ChargeWindow`. Passagebedömningen behåller ursprungligt nollbaserat radindex; periodnummer börjar på 1. Avgiftsfria passager har skäl och saknar periodnummer. Resultaten har interna konstruktorer, endast läsbara egenskaper och egna kopior av samlingarna. De påverkas inte av ändrad indata eller senare anrop.

`CalculateDailyToll.Execute(DailyTollRequest?)` validerar hela förfrågan före domänanropet. Requesten har nullable datum/fordon/tidsrader och en egen skrivskyddad snapshot av listan. En saknad lista är fel; en tom lista är giltig. Svarskontraktet har antingen domänens ursprungliga `TollCalculation` och inga fel, eller inget resultat och en skrivskyddad feldictionary. Fältnycklarna är `Request`, `Date`, `VehicleType`, `PassageTimes` och `PassageTimes[index]`, med ursprungliga nollbaserade index.

Web äger presentation och composition root. `Program.cs` registrerar de fyra konkreta klasserna `TollTariff`, `SwedishTollCalendar`, `TollCalculator` och `CalculateDailyToll` som singleton. De är tillståndslösa mellan anrop, har skrivskyddade beroenden och använder lokalt arbetsminne. Ingen användarinmatning eller circuit-state lagras i tjänsterna. Den direkta Web→Domain-referensen används för typade värden/resultat och registrering. Det finns inget Infrastructure-projekt i MVP.

`Home.razor` äger ensam routen `/`, formulärstate och anropet till Application. `CalculationResult.razor` presenterar domänresultatet direkt. En liten statisk `VehicleLabels` delar svenska kategorinamn mellan formulär och resultat; den är ingen DI-tjänst. All skatteberäkning ligger kvar i Domain.

## CI och begränsningar

GitHub Actions är konfigurerad för restore, Release-build, test och formatteringskontroll på Ubuntu. Workflowen har endast läsbehörighet och gör ingen deployment. Den har **inte körts på GitHub**, eftersom ingenting har publicerats eller pushats och inget remote är konfigurerat.

M7:s kontroll från ren klon och av publicerad utmatning återstår. Varje domänanrop gäller ett fordon och en dag; skicka alla dagens relevanta passager. Separata anrop slås inte ihop. Kalendern använder återkommande moderna regler även för historiska datum; den simulerar inte historisk svensk lagstiftning. Inga användaruppgifter eller passager lagras. AI-verktyg har använts för planering, implementation och lokal verifiering; kandidatens fortsatta granskning och förståelse av lösningen är central.
