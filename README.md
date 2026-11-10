# TollFeeCalculator

Ett C#/.NET-kodprov för att beräkna trängselskatt i Göteborg enligt den medföljande kravspecifikationen. Fokus är korrekt affärslogik, testbarhet och en liten Onion/Clean Architecture med tydliga ansvar.

## Status

Utvecklingsplan version 2 är godkänd. **M0–M3 är genomförda lokalt.** M0–M2 är granskade och godkända av användaren; M3 inväntar granskning. Solutionen bygger, Blazor-grunden fungerar och både tidsbaserad tariff och svensk kalender är implementerade och testade. M4 är inte påbörjad. Dagsberäkning och fordonsundantag är ännu inte implementerade.

Grunden är .NET 10, Blazor Web App med Interactive Server, tre produktionsprojekt och xUnit.net v3 med Microsoft.Testing.Platform. Domain innehåller `TollTariff`, `SwedishTollCalendar` och enumtyperna `VehicleType` och `TollFreeReason`. Application innehåller ännu endast sin projektfil. Ingen databas, inloggning eller administration ingår i MVP.

## Underlag och beslut

- [Utvecklingsplan version 2](docs/IMPLEMENTATION_PLAN.md), inklusive spårbarhet från original till nya ansvar i avsnitt 2.5.
- [Godkända arbetsantaganden A01–A04](docs/WORKING_ASSUMPTIONS.md). Dessa är våra arbetsantaganden, inte bekräftade förtydliganden från företaget.
- [Original och SHA-256-kontroll](docs/ORIGINAL_INTEGRITY.md). Alla sex originalfiler finns oförändrade i `original/` och ska inte kompileras i den nya lösningen.
- [M0/M1: verifiering och tekniska anpassningar](docs/M0_M1_VERIFICATION.md).
- [M2: TDD, testfall, CI-kontroller och egen kodgranskning](docs/M2_VERIFICATION.md).
- [M3: kalenderregler, oberoende datumfixturer, TDD och verifiering](docs/M3_VERIFICATION.md).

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

## Tester och kodstil

Domain.Tests innehåller **77 upptäckta, körda och godkända testfall**: 15 oförändrade tariffall och 62 kalenderfall, sammanlagt elva teorier. Tarifftesterna täcker gränser en tick före, på och efter gränsen, regressionerna 09:00/12:15/14:29 och dygnsändpunkterna. Kalenderfallen täcker K01–K06, orsakernas prioritet, oberoende påskdatum och `DateOnly`-gränser. Kör strikt, utan undantag för noll tester:

```text
dotnet test --project tests/TollFee.Domain.Tests/TollFee.Domain.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
```

Application.Tests innehåller fortfarande **0 testfall**. Endast detta projekt har ett tillfälligt undantag för exitkod 8 fram till M5:

```text
dotnet test --project tests/TollFee.Application.Tests/TollFee.Application.Tests.csproj --configuration Release --no-build --ignore-exit-code 8
dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info
```

CI använder dessa två separata teststeg. Domänsteget har inget ignorerat felutfall och kräver minst ett kört test; både verkliga assertionsfel och noll matchande tester har verifierats ge felstatus. Application-stegets undantag gäller endast dess nolltester-kod och ska tas bort när dess första verkliga tester tillkommer. Inga meningslösa tester har lagts till.

Ett direkt solution-test inkluderar även det tomma Application-projektet. I M2 verifierades att detta ger exitkod 8 trots godkända domäntester. Använd de separata stegen ovan för det aktuella testflödet; lägg inte ett globalt nolltester-undantag över solutionen.

Nullable, byggvarningar som fel och stilkontroller aktiveras gemensamt. Klammerparenteser krävs i kontrollblock. Oanvända using-direktiv kontrolleras av formatteringssteget på `info`-nivå; teknisk bakgrund finns i verifieringsrapporten.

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

Domain äger affärsreglerna. `TollTariff.GetRate(TimeOnly)` använder en privat, skrivskyddad tabell med halvöppna tidsintervall och ger hela kronor i SEK. Den känner inte till `VehicleType`, datum, kalender, periodisering eller dagstak. Enumens fordonskategorier finns för kommande kalkylatorarbete, men inget fordonsundantag är implementerat i M2.

`SwedishTollCalendar.GetFreeReason(DateOnly)` hanterar endast datum och returnerar `null` för en vanlig dag. Prioriteten är `July` → `Weekend` → `PublicHoliday` → `DayBeforePublicHoliday`. Fasta datum och beräknade rörliga helgdagar gäller oberoende av år. Dagen före kontrolleras mot nästa dags allmänna helgdag, inte mot nästa dags avgiftsfrihet. Kalender och tariff kopplas ihop först i M4.

Application ska äga användningsfallets validering och inmatningskontrakt. Web äger presentation och composition root. Den direkta Web→Domain-referensen är avsedd för typade värden/resultat och registrering, inte egna skatteberäkningar i komponenterna. Det finns inget Infrastructure-projekt i MVP.

## CI och begränsningar

GitHub Actions är konfigurerad för restore, Release-build, test och formatteringskontroll på Ubuntu. Workflowen har endast läsbehörighet och gör ingen deployment. Den har **inte körts på GitHub**, eftersom ingenting har publicerats eller pushats och inget remote är konfigurerat.

Periodisering, dagstak, fordonsundantag och beräkningsformulär kommer i senare granskade milstolpar. Kalendern använder återkommande moderna regler även för historiska datum; den simulerar inte historisk svensk lagstiftning. Inga användaruppgifter eller passager lagras. AI-verktyg har använts för planering, implementation och lokal verifiering; kandidatens fortsatta granskning och förståelse av lösningen är central.
