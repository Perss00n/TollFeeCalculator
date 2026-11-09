# TollFeeCalculator

Ett C#/.NET-kodprov för att beräkna trängselskatt i Göteborg enligt den medföljande kravspecifikationen. Fokus är korrekt affärslogik, testbarhet och en liten Onion/Clean Architecture med tydliga ansvar.

## Status

Utvecklingsplan version 2 är godkänd. **M0 och M1 är genomförda lokalt.** Solutionen bygger och Blazor-startsidan fungerar. Ingen avgiftsberäkning är implementerad och M2 är inte påbörjad.

Grunden är .NET 10, Blazor Web App med Interactive Server, tre produktionsprojekt och xUnit.net v3 med Microsoft.Testing.Platform. Ingen databas, inloggning eller administration ingår i MVP. Domain och Application innehåller ännu endast projektfiler; inga platshållarklasser har skapats.

## Underlag och beslut

- [Utvecklingsplan version 2](docs/IMPLEMENTATION_PLAN.md), inklusive spårbarhet från original till nya ansvar i avsnitt 2.5.
- [Godkända arbetsantaganden A01–A04](docs/WORKING_ASSUMPTIONS.md). Dessa är våra arbetsantaganden, inte bekräftade förtydliganden från företaget.
- [Original och SHA-256-kontroll](docs/ORIGINAL_INTEGRITY.md). Alla sex originalfiler finns oförändrade i `original/` och ska inte kompileras i den nya lösningen.
- [M0/M1: verifiering och tekniska anpassningar](docs/M0_M1_VERIFICATION.md).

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

Testprojekten är konfigurerade, men innehåller avsiktligt **0 testfall i M1**. Inga meningslösa tester har lagts till för att göra körningen grön. Ordinarie kommando är:

```text
dotnet test TollFeeCalculator.slnx --configuration Release --no-build
```

Med de tomma projekten returnerar det exitkod 8, vilket betyder att inga tester kördes. Endast under detta skelettsteg tillåter CI uttryckligen den koden:

```text
dotnet test TollFeeCalculator.slnx --configuration Release --no-build --ignore-exit-code 8
dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info
```

Det första kommandot returnerar 0 med tillägget men verifierar fortfarande ingen affärslogik. Övriga felkoder ignoreras inte. **När ett testprojekt får verkliga tester ska det köras utan undantaget.** I M2 körs Domain.Tests strikt; Application.Tests kan ligga i ett separat tillfälligt CI-steg med undantaget tills dess första funktionalitet och tester tillkommer i M5. Kontrollera då också faktisk testupptäckt och att ett misslyckat test ger felstatus.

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

Domain äger de framtida affärsreglerna. Application ska äga användningsfallets validering och inmatningskontrakt. Web äger presentation och composition root. Den direkta Web→Domain-referensen är avsedd för typade värden/resultat och registrering, inte egna skatteberäkningar i komponenterna. Det finns inget Infrastructure-projekt i MVP.

## CI och begränsningar

GitHub Actions är konfigurerad för restore, Release-build, test och formatteringskontroll på Ubuntu. Workflowen har endast läsbehörighet och gör ingen deployment. Den har **inte körts på GitHub**, eftersom ingenting har publicerats eller pushats och inget remote är konfigurerat.

Endast skelettet är klart. Fordonsmodell, tariff, kalender, periodisering, dagstak och beräkningsformulär kommer i senare granskade milstolpar. Inga användaruppgifter eller passager lagras. AI-verktyg har använts för planering, skelett och lokal verifiering; kandidatens fortsatta granskning och förståelse av lösningen är central.
