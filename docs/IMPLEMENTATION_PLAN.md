# Utvecklingsplan – trängselskatt i Göteborg

Datum: 2026-11-09. Version: 2, reviderad efter användarens granskning. Status dokumenterad 2026-11-10: M0–M7 är genomförda, granskade och godkända av användaren. Källkoden har efter separat godkännande lagts på GitHub med bevarad historik och verifierad Ubuntu-CI. Repositoryt behålls privat enligt användarens senaste uttryckliga beslut. Ingen deployment eller företagsinlämning har gjorts. Se [publiceringskontrollen](GITHUB_PUBLICATION.md). M7-rapporten beskriver det historiska läget före publiceringen, inklusive blockerad lokal katalogstädning.

**Godkännandestatus:** användaren har godkänt A01–A04 som våra arbetsantaganden, inklusive A03 alternativ B. Detta är inte bekräftade förtydliganden från företaget. Se [arbetsantagandena](WORKING_ASSUMPTIONS.md). Planens ursprungliga formuleringar om att bekräfta dessa antaganden beskriver beslutsläget före godkännandet. Aktuell implementationsstatus och punktvis Definition of Done finns i [README](../README.md) och [M7-slutrapporten](M7_FINAL_REVIEW.md). M7 och därefter GitHub-publicering med CI auktoriserades separat av användaren. Ingen ytterligare funktionalitet eller deployment ingår. Publiceringskontrollen kompletterar M7-rapportens dåvarande DoD-status för GitHub/Linux.

**Rekommendation:** bygg en liten Blazor Web App på .NET 10, med ren och vältestad beräkningslogik, tre produktionsprojekt och två testprojekt. Använd en dag och ett fordon per beräkning. Samla de tidsbaserade avgiftssatserna i en explicit, oföränderlig domäntabell. Avstå från databas, EF Core och Testcontainers i MVP. Lägg tyngdpunkten på regler, förklarbara resultat och regressionstester.

Detta dokument togs fram utan applikationskod, solution, paketreferenser, databas eller GitHub-publicering. Det används nu som styrdokument för de uttryckligen godkända milstolparna.

Teknikinriktningen .NET 10, Blazor, tre produktionsprojekt, xUnit och ingen databas i MVP behålls enligt användarens återkoppling. Revisionen renodlar domänansvar, rekommenderar att endast avgiftsbelagda passager bildar debiteringsperioder och konsoliderar testplanen. Affärstolkningarna är fortfarande uttryckliga förslag; `Krav.txt` har inte ändrats.

## 1. Sammanfattning av kodprovet

### 1.1 Underlag och instruktionernas status

Samtliga sex filer i `Kodprov.zip` har lästs i sin helhet:

| Fil i arkivet | Innehåll och betydelse |
|---|---|
| `Kodprov/Readme.txt` | Företagets mål, rekommenderad leveranstid och inlämning via egen GitHub med synlig commithistorik. |
| `Kodprov/Krav.txt` | Auktoritativa affärsregler för kodprovet. |
| `Kodprov/source/TollCalculator.cs` | Beräkning, fordonsundantag och kalenderhantering. |
| `Kodprov/source/Vehicle.cs` | Interface med en strängbaserad typidentifierare. |
| `Kodprov/source/Car.cs` | Returnerar strängen `Car`. |
| `Kodprov/source/Motorbike.cs` | Returnerar strängen `Motorbike`. |

Arkivet innehåller inga `.csproj`, solutionfiler, tester, startbar webbapplikation eller databasfiler. Kodgranskningen är en manuell, statisk granskning med genomräknade exempel. Originalet har inte kompilerats eller körts; inga Roslyn-, bygg- eller testresultat påstås vara verifierade.

Den inklistrade uppdragstexten är användarens beställning. Företagets filer är analysunderlag. Uppmaningen i företagets README att publicera lösningen är därför ett framtida leveranskrav, inte tillåtelse att publicera något i detta analyssteg. Teknikönskemålen i beställningen är förslag som ska prövas, inte företagets absoluta krav.

`Krav.txt` använder en annan textkodning än övriga textfiler och har lästs som Windows-1252. Originalbytes ska bevaras vid den senare initiala importen.

### 1.2 Vad företaget efterfrågar

Företaget efterfrågar en applikation som hanterar och beräknar Göteborgs trängselskatt, samt genomtänkta förbättringar av den befintliga koden. README betonar struktur och allmän programmeringskunskap. Det specificeras ingen viss arkitektur, databas, webbteknik eller extern integration.

README anger ingen hård deadline men rekommenderar ett resultat inom 7–10 dagar. Lösningen ska läggas på kandidatens GitHub så att utvecklingen går att följa. Planen ska därför ge en begriplig serie färdiga förändringar, inte ett stort slutligt kodsläpp.

### 1.3 Kravens auktoritet

Ordningen vid motstridiga uppgifter är:

1. `Krav.txt` styr kodprovets belopp och uttryckliga affärsregler.
2. README styr företagets övergripande mål och leveransform.
3. Befintlig kod kan ge stöd för avsikten där kravtexten är ofullständig, men dess beteende är inte facit.
4. Dokumenterade antaganden fyller luckor. De ska kunna ändras efter förtydligande utan att orelaterad kod påverkas.

Aktuella verkliga skattesatser ska inte hämtas in som ersättning för kodprovets tabell. Externa primärkällor används här för teknikval och innebörden av svenska helgdagar, inte för att ändra uppgiftens skatt.

## 2. Analys av befintlig kod

Alla radnummer nedan avser filerna inne i originalarkivet. Viktning: **hög** innebär risk för fel belopp eller krasch vid rimlig indata; **medel** innebär bristande kontrakt eller underhållbarhet; **låg** innebär främst läsbarhet.

### 2.1 Faktiska buggar och brister i indatakontraktet

| ID | Vikt | Plats | Problem, konsekvens och rekommenderad hantering |
|---|---|---|---|
| B01 | Hög | `TollCalculator.cs:25–28` | `DateTime.Millisecond` är millisekunddelen, 0–999, inte en tidsstämpel. Skillnaden ligger mellan −999 och 999. Heltalsdivisionen med 1000 och sedan 60 ger alltid 0. Därför nås aldrig grenen för mer än 60 minuter. Använd skillnaden mellan kompletta tider och jämför direkt med `TimeSpan.FromMinutes(60)`. |
| B02 | Hög | `TollCalculator.cs:23,30–32` | `tempFee` återskapas från den första passagens avgift vid varje varv. Summeringen drar därför inte alltid bort det tidigare periodmaximum som faktiskt lagts till. På en vanlig vardag ger 06:00, 06:30, 06:40 stegvis 8, 13, 18 kr, trots att korrekt periodavgift är 13 kr. Behåll periodens maximum som separat tillstånd och summera varje färdig period en gång. |
| B03 | Hög | `TollCalculator.cs:18,34–37` | `intervalStart` uppdateras aldrig. Även efter att B01 lagats skulle passager efter den första timmen inte grupperas till nya korrekta perioder. Exempel 06:00, 08:00, 08:10 skulle då bli 8+13+13=34 kr i stället för 8+13=21 kr. Flytta periodstart när en ny period öppnas. |
| B04 | Hög | `TollCalculator.cs:66` | Villkoret för 08:30–14:59 kräver `minute >= 30` under varje timme. Därför blir 09:00–09:29 till och med 14:00–14:29 avgiftsfria. Exempel 09:00 ska ge 8 kr men ger 0 kr. Ersätt de överlappande tim-/minutvillkoren med sammanhängande tidsintervall. |
| B05 | Hög | `TollCalculator.cs:82–95` | Helgdagar, dagar före helgdag och juli hanteras endast när året är 2013. Exempel 2026-07-08 och 2026-01-01 kl. 07:00 blir 18 kr i stället för 0 kr. Beräkna kalenderregler för det angivna året och kontrollera juli oberoende av år. |
| B06 | Hög | `TollCalculator.cs:18` | En tom array ger `IndexOutOfRangeException`; `null` ger `NullReferenceException`. Tom lista ska enligt det nya kontraktet ge 0 kr. En saknad lista ska ge ett tydligt valideringsfel, inte behandlas som samma sak. |
| B07 | Hög | `TollCalculator.cs:18–20` | Ingen sortering och inget uttalat krav på sorterad indata. Beräkningen använder första inskickade elementet som ankare. Oordnad indata skulle ge fel även efter en enkel korrigering av tidsdifferensen. Sortera en kopia stabilt; ändra inte anroparens lista. |
| B08 | Hög | `TollCalculator.cs:16–40` | Kommentaren säger en dag, men flera datum accepteras utan kontroll. Dagsgräns och tak tillämpas då inte korrekt. Den nya MVP-metoden tar ett gemensamt datum och en lista tider, så flera dagar inte kan blandas av misstag. |
| B09 | Medel | `TollCalculator.cs:43–52,55–57` | `null`-fordon betraktas som ett skattepliktigt fordon. En egen `Vehicle`-implementation som returnerar `null` kan i stället orsaka `NullReferenceException` i `.Equals`. Det är inkonsekvent indatabeteende. Använd ett typat fordonsvärde och validera okända enumvärden innan beräkningen, även på en avgiftsfri dag. |
| B10 | Medel | Samtliga `DateTime`-parametrar | `Kind`, UTC och svensk lokal tid saknar kontrakt. Samma verkliga passage kan placeras i fel avgiftsintervall om UTC skickas som lokal tid. MVP använder uttryckligen svenskt lokalt datum och klockslag, med separata `DateOnly`/`TimeOnly`. |

Exempel som tydligt isolerar B01: på en vanlig vardag ger 06:00 och 07:01 i originalet 18 kr, medan två separata perioder ska ge 8+18=26 kr. Exemplen är härledda ur koden, inte rapporterade från en körd testsuite.

### 2.2 Arkitektur- och underhållsproblem

| ID | Plats | Bedömning och åtgärd |
|---|---|---|
| AR01 | `TollCalculator.cs` | Klassen ansvarar samtidigt för tidsavgifter, kalender, fordonsundantag, periodisering och totalsumma. Extrahera tidsavgifterna till `TollTariff` och datumbedömningen till `SwedishTollCalendar`. Behåll beräkningens fordonskontroll, periodisering och dagstak i `TollCalculator`. Det är en sammanhängande beräkningsuppgift, inte skäl att skapa en service per regel. |
| AR02 | `Vehicle.cs`, `Car.cs`, `Motorbike.cs` | Polymorfismen bär bara en typsträng; den modellerar inget varierande fordonsbeteende. Byt till `VehicleType`. Skapa inte ett interface eller en klass per kategori. |
| AR03 | `TollCalculator.cs:47–52,99–106` | En privat enum jämförs med externa strängar. Stavfel och skiftläge blir dolda affärsregler, och flera undantagna kategorier saknar konkreta fordonsklasser. Använd en typad enum och en liten privat undantagskontroll i kalkylatorn. |
| AR04 | `TollCalculator.cs:62–91` | Affärsvärden är utspridda i villkor. Samla tidsavgifterna i tariffen. Låt kalkylatorn äga namngivna värden för dagstak och periodlängd; tariffen ska inte bli en behållare för alla skatteregler. |
| AR05 | `GetTollFee`-överlagringarna | En metod returnerar en enskild passageavgift, den andra en dagsavgift. Namnet förklarar inte skillnaden och resultatet innehåller ingen motivering. Använd `TollTariff.GetRate` för tidsavgiften och `TollCalculator.Calculate` för hela dagsberäkningen. |
| AR06 | Hela leveransen | Utan projekt, tester och körinstruktioner kan granskaren inte direkt verifiera lösningen. Lägg till en startbar solution, återkörbara tester och tidig CI i senare implementation. |

DIP innebär här att domänen ska vara oberoende av UI och lagring. Det kräver inte ett interface för varje ren klass. OCP motiverar en samlad tariff och kalender, inte ett regelmotorramverk. Det finns inte tillräckligt underlag för att påstå särskilda LSP- eller ISP-brott i dessa fyra små filer.

### 2.3 Stilförbättringar – håll dem skilda från buggar

- Oanvända `using` i fordonsfilerna och `System.Globalization` i kalkylatorn tas bort.
- `String`/`string` och `Boolean`/`bool` används inkonsekvent. Välj språkets alias.
- Kalkylatorn saknar det namespace som fordonsklasserna har. Använd konsekventa namespace per projekt.
- Kontrollblock saknar ofta klammerparenteser. Inför en gemensam `.editorconfig`.
- Javadoc-liknande kommentarer ersätts med korta XML-kommentarer där publika kontrakt faktiskt behöver förklaras.
- `hour == 15 && minute >= 0 || hour == 16 && minute <= 59` på rad 68 är svårläst och innehåller redundanta kontroller. **Det är inte i sig ett påvisat avgiftsfel:** föregående gren har redan fångat 15:00–15:29, och `&&` binder hårdare än `||`. En avgiftstabell undanröjer läsbarhetsproblemet.

### 2.4 Sådant som är värt att behålla

Heltalsbelopp passar uppgiftens hela kronor. Det finns inga databas- eller nätverksberoenden i kärnan, och dagsmaximum är åtminstone synligt som avsikt. En liten ren kalkylator är en bra utgångspunkt när dess ansvar och algoritm rättas till.

### 2.5 Spårbar refaktorering från original till ny lösning

Detta är en stegvis omstrukturering med uttalade buggrättningar och ett tydligare publikt kontrakt. Hela förändringen är därför inte en beteendebevarande refaktorering. Avsikten och regelunderlaget bevaras; felaktiga belopp, krascher och strängberoenden ska inte bevaras.

| Originalets funktionalitet | Ny placering | Vad förändras och var det blir synligt |
|---|---|---|
| `TollCalculator.GetTollFee(Vehicle, DateTime[])` | `TollCalculator.Calculate` i Domain. | Ett uttryckligt datum och typade passagetider ersätter en ospecificerad datumarray. Stabil sortering, periodmaximum, nya periodstarter och dagstak blir separata, läsbara steg. M4:s commit och P02–P09 visar avsiktliga beteendeändringar. |
| Tidsvillkoren i `GetTollFee(DateTime, Vehicle)` | `TollTariff.GetRate(TimeOnly)` i Domain. | Extrahera motsvarande avgiftstabell och rätta luckan 09:00–14:29 med kravbaserade tester. M2 och T01–T03. |
| `IsTollFreeVehicle` och privata `TollFreeVehicles` | `VehicleType` och privat `TollCalculator.IsExemptVehicle`. | Samma preliminära undantagskategorier uttrycks som typade värden. Inga `.ToString()`-jämförelser eller extra fordonsservice. M2/M4 och V01–V02. |
| `IsTollFreeDate` med 2013-listan | `SwedishTollCalendar.GetFreeReason` i Domain. | Årsoberoende juli, återkommande helgdagar och rörliga datum ersätter listan för ett enda år. M3 och K01–K06. |
| `Vehicle.GetVehicleType()` | Parametern `VehicleType` i domänkontraktet. | Interfacet tas bort i den nya koden eftersom det inte modellerar fordonsbeteende. Inget kompatibilitetsinterface införs utan en faktisk konsument. |
| `Car` som endast returnerar `"Car"` | `VehicleType.Car`. | Klassen ersätts av ett enumvärde; avgiftsbeläggningen beslutas i kalkylatorn. V01 visar vanlig bil. |
| `Motorbike` som endast returnerar `"Motorbike"` | `VehicleType.Motorcycle`. | Klassen ersätts av ett enumvärde med dokumenterat namnbyte. Undantaget finns i kalkylatorns typade kontroll. V01 visar 0 kr. |
| `if (totalFee > 60)` och avsedd timperiod | `TollCalculator` med `DailyCapSek` och `SingleChargeDuration`. | Reglerna får namn och tillämpas på färdiga perioder. P03/P08 skiljer tidsgräns och dagstak åt. |
| Endast ett returnerat heltal | `TollCalculation` med passage- och periodredovisning. | Resultatet utökas för användarens förklaringskrav; det är en ny funktion, inte en rättelse av originalets signatur. |

Bevara originalets fyra C#-filer oförändrade i `original/source/` som jämförelseunderlag, utanför kompilerade projekt. Commits ska visa tariffextraktion och dess rättelse, kalenderersättning och därefter omarbetad dagsberäkning med tester. README länkar till denna tabell så att granskaren kan följa hur ansvar flyttats. Undvik en enda svårgranskad omskrivningscommit.

Det finns inga levererade externa anropare eller ett uttryckligt krav på bakåtkompatibilitet. Därför föreslås inga adapters för gamla strängtyper eller metodsignaturer. Om nya konsumenter upptäcks under implementation behöver den avgränsningen prövas igen.

## 3. Funktionella krav och acceptanskriterier

**K** nedan betyder uttryckligt företagskrav. **U** betyder funktion/kvalitet som användaren efterfrågar för lösningen. **A** betyder föreslagen tolkning av en lucka, inte en uppgift som står i `Krav.txt`.

| ID | Ursprung | Krav och mätbart acceptanskriterium | Verifiering |
|---|---|---|---|
| F01 | K | En passage på en skattepliktig vardag får exakt avgift enligt tabellen i avsnitt 7.1. | T01–T03. |
| F02 | K | Ett fordons samlade passager under en dag ger högst 60 kr. Taket tillämpas efter periodisering. | P08. |
| F03 | K+A | Undantagna fordon får 0 kr. De sex kategorierna i startkoden används tills annat klargörs. | V01–V02. |
| F04 | K | Ingen skatt måndag–fredag utanför avgiftstiden, på helgdagar, dagen före helgdag, på helger eller i juli. | T01/T03, K01–K06. |
| F05 | K+A | Avgiftsbelagda passager inom en förankrad period om högst 60 minuter debiteras med periodens högsta avgift. Att bara dessa passager bildar perioder är rekommendationen A03, inte ett fastställt krav. | P02–P07. |
| F06 | U | Oordnade passager ger samma belopp och perioder som sorterade passager. Indatalistan ändras inte. | P06/P10. |
| F07 | U+A | Tom lista ger ett giltigt resultat med 0 kr; dubbla passager behålls i redovisningen men ökar inte periodavgiften. | P01/P06. |
| F08 | U+A | MVP tar ett datum och ett fordon per beräkning; alla inskickade tider hör till det datumet. Ingen beräkning eller period följer med till nästa dag eller nästa anrop. | P09. |
| F09 | U | UI låter användaren välja kategori, datum och flera tider, lägga till/ta bort rader och beräkna. | Manuell UI-checklista U01. |
| F10 | U | Resultatet visar total, avgiftsorsaker, periodernas maximum, eventuell takreduktion och om taket nåtts. | P07/P08, E02, U02. |
| F11 | U+A | Saknat datum, saknad kategori, okänd kategori eller ofullständig tidsrad ger fältnära valideringsfel och inget nytt belopp. | E01, U03. |
| F12 | U+A | Datum/tid betyder svensk lokal kalender och klocka. Samma indata ger samma resultat oavsett serverns tidszon och kultur. | Kontrakts-/kodgranskning, typade testdata, UTC i CI och U04. |
| F13 | K+U | En ny granskare kan följa Git-historiken och starta samt testa lösningen med README:s instruktioner. | Ren klon och grön CI enligt avsnitt 12 och 14. |

Ett anrop är en fullständig beräkning för **ett och samma fordon**, inte ett register som identifierar fordon. Fordonstypen räcker för reglerna. Utan fordonsidentitet och lagring kan appen inte slå ihop separata körningar för samma registreringsnummer. Användaren måste därför ange dagens samtliga relevanta passager i beräkningen. Det begränsar MVP:s användning, men ändrar inte dagstaket för dess indata.

## 4. Rekommenderad teknikstack

Arkitekturfrågorna kan huvudsakligen besvaras av beställningen: en utvecklare, ett litet beräkningsområde, inga externa integrationer, inga angivna krav på audit, användarkonton eller hög last, och 7–10 dagars arbete. Långsiktig drift och last är inte specificerade och ska inte användas som argument för extra infrastruktur.

| Teknik | Beslut | Motivering och alternativ |
|---|---|---|
| C# / .NET 10 | Ja, stabil SDK och `net10.0`. | Passar användarens huvudspår. .NET 10 är LTS med stöd till november 2028 enligt [Microsofts supportpolicy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core). Välj aktuell stabil patch vid start och dokumentera SDK i `global.json`; använd inte previewpaket. |
| Blazor Web App, Interactive Server | Ja, en sida. | Formulär, dynamiska rader och resultat kan skrivas i C# utan separat klient och API. Interaktiviteten körs på servern och kräver en fungerande anslutning. Det är en rimlig kostnad för demonstrationen. Se [renderingsmodeller](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes?view=aspnetcore-10.0). Razor Pages med formulärpostning är ett enklare alternativ om Blazor försenar kärnan. |
| Clean / Onion Architecture | Ja, liten variant. | Tre faktiska produktionsprojekt ger tydliga beroendegränser. Ett enda webbprojekt med separata mappar vore också rimligt, men projektgränserna stöder önskat fokus på testbar domän. Varken full DDD eller fyra tomma lager behövs. |
| SQL Server | Nej i MVP. | Kraven kräver inte beständig lagring. Installation, driftsättning och migrations ger liten nytta för en ren räknare. Se separat beslut i avsnitt 8. |
| EF Core | Nej i MVP. | Behövs först när relationslagring valts. Tillför inget till avgiftsberäkningen. |
| xUnit | Ja, stabil xUnit v3. | Datadrivna tester lämpar sig för tariff och kalender. Använd xUnits egna assertions. Kontrollera testupptäckt med vald stabil version och runner; kopiera inte en prerelease från dokumentationsexempel. Se [xUnit v3](https://xunit.net/docs/getting-started/v3/getting-started). |
| NSubstitute | Avvakta. | Ingen extern resurs behöver mockas i MVP. Lägg till först vid exempelvis ett historiklager som applikationslagret ska kunna ersätta i test. |
| Testcontainers | Avvakta. | Motiverat om SQL Server läggs till. Då verifieras riktiga migrations och constraints med [SQL Server-modulen](https://dotnet.testcontainers.org/modules/mssql/). |
| GitHub Actions | Ja, tidigt. | Byggning och testning från en ren miljö gör kvaliteten synlig. Ingen automatisk deployment behövs. |
| bUnit / Playwright | Möjlig förbättring. | Ett fåtal UI-beteenden kan automatiseras när kärnan är klar. Installera inte två UI-testramverk för denna uppgift. Manuell interaktiv kontroll ingår i MVP. |
| MediatR/CQRS, AutoMapper, FluentValidation, generisk repository/Unit of Work | Nej. | Ett use case, en liten inmatningsmodell och manuella fältkontroller behöver ingen separat pipeline eller mappningsmotor. |
| Serilog, OpenTelemetry, cache, Aspire, containerisering av appen | Utanför MVP. | Standardloggning och vanlig lokal start räcker för uppgiften. |

Kodstandard: engelska kodnamn, svenska UI-texter, nullable reference types, klammerparenteser i alla kontrollblock och inga oanvända using. Använd SDK:ns analysatorer och en liten `.editorconfig` för bland annat `IDE0011`. Låt build rapportera varningar och rätta dem; gör relevanta varningar till fel i CI när baslinjen är ren. Lägg inte till ett stort regelpaket bara för att öka antalet kontroller.

Använd gärna `Directory.Build.props` för gemensamt target framework, nullable och analysnivå. Central pakethantering i `Directory.Packages.props` är rimlig för de två testprojekten som delar testpaket, men ska hållas till en liten lista. Ingen paketlista för hypotetiska framtida funktioner. Records och collection expressions används där de gör koden tydligare; nya språkfunktioner är inget självändamål.

## 5. Arkitektur, projekt och beroenden

### 5.1 Föreslagen struktur

```text
TollFeeCalculator/
├── TollFeeCalculator.slnx
├── global.json
├── Directory.Build.props
├── Directory.Packages.props
├── .editorconfig
├── .gitignore
├── src/
│   ├── TollFee.Domain/
│   │   ├── VehicleType.cs
│   │   ├── TollTariff.cs
│   │   ├── SwedishTollCalendar.cs
│   │   ├── TollCalculator.cs
│   │   ├── TollCalculation.cs
│   │   ├── ChargeWindow.cs
│   │   ├── PassageAssessment.cs
│   │   └── TollFreeReason.cs
│   ├── TollFee.Application/
│   │   └── Calculations/
│   │       ├── CalculateDailyToll.cs
│   │       ├── DailyTollRequest.cs
│   │       └── DailyTollResponse.cs
│   └── TollFee.Web/
│       ├── Program.cs
│       └── Components/
│           ├── Pages/Calculator.razor
│           └── Calculations/
│               ├── PassageEditor.razor     # extraheras endast vid nytta
│               └── CalculationResult.razor
├── tests/
│   ├── TollFee.Domain.Tests/
│   │   ├── TollTariffTests.cs
│   │   ├── SwedishTollCalendarTests.cs
│   │   └── TollCalculatorTests.cs
│   └── TollFee.Application.Tests/
│       └── CalculateDailyTollTests.cs
├── original/
│   ├── Krav.txt
│   ├── Readme.txt
│   └── source/                 # originalfiler, oförändrade och ej kompilerade
├── docs/
│   └── IMPLEMENTATION_PLAN.md
├── .github/workflows/ci.yml
└── README.md
```

Filnamnen är en riktning, inte ett krav på en separat fil för varje mycket liten resultatrecord. Håll först mapparna grunda. `Infrastructure` och `IntegrationTests` skapas först när de innehåller verkligt beteende.

### 5.2 Referensregler

```mermaid
flowchart LR
    Web[TollFee.Web] --> App[TollFee.Application]
    App --> Domain[TollFee.Domain]
    Web -->|värderegistrering, enum och resultattyper| Domain
    Infra[TollFee.Infrastructure – endast vid lagring] -.-> App
    Infra -.-> Domain
    Web -.->|endast composition root vid lagring| Infra
```

Pilarna betyder tillåtna kompileringsberoenden. Körflödet är komponent → use case → kalkylator. Varken Domain eller Application känner till komponenterna.

| Projekt | Ansvar | Tillåtna referenser och innehåll |
|---|---|---|
| Domain | Alla skatteregler, periodisering, maxbelopp och förklaring av resultatet. | Inga andra lösningsprojekt eller EF/Blazor-paket. Endast vanliga .NET-typer och rena domäntyper. |
| Application | Ett användningsfall: validera komplett förfrågan, skapa typad indata, anropa domänen och returnera antingen resultat eller fältfel. | Endast Domain. Inga HTTP-anrop, `.razor`, SQL eller EF-typer. |
| Web | Formulär, presentationsstate, svensk formatering, felvisning och sammansättning av beroenden i `Program.cs`. | Application och Domain för typade värden/resultat och registrering. Komponenter anropar use caset; de anropar inte tariff eller kalender för egna beräkningar. |
| Infrastructure, senare | EF Core, databasmodeller, mappings, migrations och konkret historiklagring. | Application och Domain. Web refererar hit för att registrera implementationen. Domain/Application refererar aldrig tillbaka. |
| Domain.Tests | Verifierar verkliga affärsregler. | Domain och xUnit. |
| Application.Tests | Verifierar inmatningskontrakt och det sammanhängande användningsfallet. | Application/Domain och xUnit; verklig kalkylator i MVP. |

`CalculateDailyToll` äger ett konkret, UI-oberoende inmatningskontrakt: saknat datum, saknad/okänd kategori, saknad lista och ofullständiga tidsrader blir fältkopplade fel. En giltig tom lista är tillåten. Först när hela förfrågan är giltig skapas en icke-nullbar kopia av tiderna och domänen anropas. Ingen partiell beräkning presenteras som färdig. Web äger parsning och felvisning; Domain äger skattens regler. Detta är applikationslagrets faktiska värde och testas genom förfrågningar, inte genom att kontrollera om en mockmetod anropats.

Ett direktanrop från Blazor till Domain vore enklare, men skulle placera detta användningsfallskontrakt i komponenten. Vi behåller därför Application enligt önskad Onion/Clean-inriktning. Lägg inte till en manager, fasad, handlerkedja eller ytterligare tjänst mellan dessa två klasser.

Registrera konkreta, tillståndslösa klasser med constructor injection. Ingen `ITollCalculator`, `IVehicle` eller `IHolidayCalendar` behövs för att kunna testa verkliga regler. Återanvändbar oföränderlig tariffdata är acceptabel; global muterbar state och delade passagelistor är det inte. Ren CPU-beräkning får vara synkron; den ska inte göras asynkron med `Task.Run` för formens skull.

## 6. Domändesign och kontrakt

### 6.1 Centrala typer

| Typ / föreslagen metod | Ansvar och representation |
|---|---|
| `VehicleType` | Enum med `Car`, `Motorcycle`, `Tractor`, `Emergency`, `Diplomatic`, `Foreign`, `Military`. `Motorcycle` motsvarar originalets `Motorbike`, `Diplomatic` dess `Diplomat`. Inget arv behövs. |
| Privat `TollRate` i `TollTariff` | Liten oföränderlig tabellrad med `StartInclusive`, `EndExclusive` och `AmountSek`. Den konsumeras bara av tariffen och behöver varken egen fil eller publikt domänkontrakt. |
| `TollTariff.GetRate(TimeOnly time)` | Ansvarar enbart för tidsbaserade avgiftssatser och deras gränser. Övriga klockslag ger 0. Känner inte till fordon, kalender, perioder eller dagstak. |
| `SwedishTollCalendar.GetFreeReason(DateOnly date)` | Ger eventuell kalenderorsak. Privata hjälpare för helgdagar, påskdatum och midsommar/alla helgons dag. Ingen nätverksåtkomst eller testmotiverad publik hjälpar-API. |
| `TollCalculator.Calculate(DateOnly date, VehicleType vehicleType, IReadOnlyList<TimeOnly> passageTimes)` | Skyddar grundkontraktet och äger dagsberäkningen. En liten privat `IsExemptVehicle` använder `VehicleType`. Kalkylatorn äger även namngivna värden `DailyCapSek = 60` och `SingleChargeDuration = 60 minuter`, sorterar en kopia, anropar kalender/tariff, bildar perioder och tillämpar tak. |
| `PassageAssessment` | Oföränderlig redovisningsrad: ursprungligt radindex, klockslag, `FeeBeforeGroupingSek`, eventuell `TollFreeReason` och nullable periodnummer. Avgiften är efter fordons-/kalenderundantag men före periodisering/tak. En 0-kronorspassage har inget periodnummer enligt rekommenderat A03. |
| `ChargeWindow` | Periodnummer, första avgiftsbelagda passagetid, uträknad inkluderad slutgräns, periodmaximum och debiterat belopp efter tak. Behövs för att visa samdebiteringen utan att beloppet kopieras till varje passage. |
| `TollCalculation` | Ett självförklarande dagsresultat: datum, fordonstyp, skrivskyddade passage-/periodlistor, summa före tak, total och `AppliedDailyCapSek`. Härled `DailyCapReductionSek` och `IsDailyCapReached` ur resultatvärdena; håll inte separata muterbara flaggor. |
| `TollFreeReason` | Typade orsaker, exempelvis `ExemptVehicle`, `July`, `Weekend`, `PublicHoliday`, `DayBeforePublicHoliday`, `OutsideChargingHours`. UI översätter till svenska. |

`TollCalculator`, `TollTariff` och kalendern är vanliga fokuserade klasser. Resultat och tariffposter passar som records. En enum passar när värdemängden är liten och sluten. Det finns inget behov av en generell `Money`-typ när alla belopp är heltal i SEK; använd `int` och tydliga egenskapsnamn.

En separat `Vehicle`-entitet saknar uppgift utan identitet eller registrering. En separat `TollPassage` behövs inte som indata när alla tider har samma datum. Om flera dagar eller registrerade passager senare införs kan `TollPassage(DateOnly Date, TimeOnly Time)` tillkomma. Bygg inte aggregat, basklasser och domänhändelser för värden som bara ska räknas på.

**Ansvarsgränsen:** fordonsundantaget är en liten del av bedömningen om dagsberäkningen är skattepliktig. Periodlängden och taket styr samma beräkning. De hör därför hemma i kalkylatorn, inte i den tidsbaserade tariffen. Ingen `VehicleExemptionService`, `DailyCapService`, generell `TollRules`-behållare eller nytt interface behövs. Privata hjälpfunktioner får bryta upp kalkylatorn när det förbättrar läsbarheten.

### 6.2 Fordonsundantag

`Krav.txt` säger att vissa fordon är undantagna men räknar inte upp vilka. Bevara därför preliminärt startkodens sex kategorier: motorcykel, traktor, utryckningsfordon, diplomatfordon, utländska fordon och militära fordon. Vanlig bil beskattas.

Detta är **antagande A01**, inte en uppgift om dagens verkliga lagstiftning. Lägg inte till exempelvis buss, elbil eller nya specialfall. `Foreign` måste beskrivas som en kategori i kodprovet, eftersom mer detaljerade registreringsregler saknas.

### 6.3 Tid och precision

Använd ett `DateOnly` för den valda svenska dagen och `TimeOnly` för varje lokalt klockslag. Dessa typer uttrycker datum respektive tid utan att införa en UTC-konvertering, enligt [Microsofts beskrivning](https://learn.microsoft.com/en-us/dotnet/standard/datetime/how-to-use-dateonly-timeonly).

UI märks med **Svensk lokal tid (Göteborg)**. MVP:s inmatning har minutprecision, men domänen bevarar `TimeOnly`-precision och rundar eller trunkerar inte. Sekund- och tickgränser ska därför kunna testas även om formuläret normalt matar in hela minuter. Parse av testdata använder explicit format, inte maskinens kultur.

Det finns inget behov av att konvertera manuellt inmatade lokala tider via serverns tidszon. Använd inte `DateTime.Now` som del av beräkningslogiken. Ett eventuellt förvalt datum i UI kan väljas uttryckligen eller beräknas som dagens datum i Stockholm vid presentationsgränsen; det får inte påverka redan inmatad data.

Om ett framtida API tar emot verkliga tidpunkter används `DateTimeOffset` vid gränsen och konvertering till `Europe/Stockholm` före gruppering per lokal dag. Det är ett separat kontrakt. `DateTimeOffset` utan denna konvertering räcker inte för att avgöra rätt svensk dag. Sommartidens tvetydiga/obefintliga lokala tider behöver ingen specialmodell i MVP: omställning sker på söndag, som är avgiftsfri. Modellen påstår däremot inte att varje lokalt klockslag är en unik fysisk tidpunkt.

### 6.4 Indata, inkapsling och fel

- `DailyTollRequest` bär nullable datum/fordon och en lista nullable tider så att saknade formulärfält kan beskrivas utan fejkade standardvärden.
- `CalculateDailyToll.Execute` returnerar en liten `DailyTollResponse` med antingen samma `TollCalculation` som domänen producerade eller fältkopplade fel. Använd två tydliga skapelsevägar som förhindrar både resultat och fel samtidigt. Ett skrivskyddat fältnamn→felmeddelande räcker; ingen extra `ValidationError`-typ eller generiskt Result-ramverk behövs.
- Saknad lista är ett fel. En existerande tom lista är giltig och ger 0 kr. En tillagd men tom tidsrad är ofullständig och ger fel på just den raden.
- Domänens publika metod avvisar `null`-lista med `ArgumentNullException` och okänd fordonstyp med `ArgumentOutOfRangeException`. Dessa är programmeringsfel efter applikationsvalidering, inte normala UI-flöden.
- Fordonsvärdet valideras innan snabb retur för exempelvis juli; annars kan ogiltig indata döljas av en avgiftsfri dag.
- Typerna gör ogiltiga klockslag omöjliga efter parsning. Lägg inte till kontroller för exempelvis `TimeOnly.Hour > 23`.
- Gör egna kopior av indata och exponera resultat via verkligt skrivskyddade samlingar. Ett `IReadOnlyList` ovanpå en externt ägd ändringsbar lista räcker inte som inkapsling.
- Inga `catch (Exception)` som ersätter fel med 0 kr. Oförutsedda tekniska fel får standardloggas och visas som ett allmänt fel, aldrig som en lyckad skatteberäkning.

### 6.5 Granskning av typer, DTO och mappning

| Typ eller kandidat | Konkret nytta / beslut |
|---|---|
| `CalculateDailyToll` | Behåll ett use case. Validerar hela förfrågan, ger fältfel och översätter giltig nullable indata till domänens kontrakt. Ingen skatteberäkning kopieras hit. |
| `DailyTollRequest` | Behåll en liten snapshot av inmatningen, oberoende av Blazor. Samma kontrakt kan anropas direkt i tester. Gör inte en separat request per lager. |
| `DailyTollResponse` | Behåll för att skilja giltigt resultat från förväntade inmatningsfel. Den innehåller domänresultatet direkt och ingen kopia av dess passage-/periodmodeller. |
| `TollCalculation` | Behåll som ett sammanhängande resultat. Behövs för totalsumma, dagskontext och takstatus. Tillämpat dagstak är ett resultatvärde från kalkylatorn, inte en andra regeldefinition. |
| `PassageAssessment` | Behåll eftersom användaren ska se varje passage och varför den är avgiftsfri eller vilken period den tillhör. Behåller även dubblettrader. |
| `ChargeWindow` | Behåll eftersom en period kan innehålla många passager men bara en debitering. Slutgränsen räknas i domänen, så UI behöver inte återskapa periodregeln. |
| `TollRate` | Endast privat tabellrepresentation i tariffen. Inga DTO, factories eller mappers för tariffposter. |
| Redigerbar UI-rad | Vid behov en privat, liten typ i editorn för stabil radnyckel och nullable tid. UI-identiteten stannar i Web; den kräver inget nytt applikationskontrakt eller separat `TollPassage` i Domain. |
| `Vehicle`, `Car`, `Motorbike`, `Money`, generell `Result<T>`, separata `CalculationDto`/`PassageDto`/`WindowDto` och mapperklasser | Avstå i MVP. De duplicerar information eller saknar beteende som motiverar dem. |

Flödet är **redigerade fält → en request-snapshot → validering och icke-nullbar tidslista → ett domänresultat → presentation**. Den lilla anpassningen av indata är nödvändig; en parallell objektgraf för varje lager är det inte. Resultattyperna kan dela fil med `TollCalculation` om det blir mer läsbart. Inga basklasser, separata builderklasser eller DI-registreringar behövs för enkla värden.

Listor och summor ska vara konsekventa vid skapandet. Välj inte en publik konstruktor som låter anroparen ange godtyckliga, motsägande totalsummor och flaggor. Kalkylatorn skapar ett skrivskyddat resultat; UI varken ändrar det eller räknar nya skatteregler.

## 7. Beräkningsalgoritm och kalenderregler

### 7.1 Tariffen

Minutintervallen i kravet tolkas som hela minuter. Använd därför halvöppna tidsintervall. Detta undviker luckor vid exempelvis 06:29:59.

| Från, inklusive | Till, exklusive | Avgift |
|---|---|---:|
| 06:00 | 06:30 | 8 kr |
| 06:30 | 07:00 | 13 kr |
| 07:00 | 08:00 | 18 kr |
| 08:00 | 08:30 | 13 kr |
| 08:30 | 15:00 | 8 kr |
| 15:00 | 15:30 | 13 kr |
| 15:30 | 17:00 | 18 kr |
| 17:00 | 18:00 | 13 kr |
| 18:00 | 18:30 | 8 kr |

00:00–06:00 och 18:30 till dagens slut ger 0 kr. Tabellen behöver därför inte representera ett intervall som korsar midnatt. Dessa belopp är avsiktlig affärsdata i domänen, inte oavsiktliga magiska tal.

### 7.2 Definition av 60-minutersperioden

**Föreslaget antagande A02:** sortera passagerna och starta en period vid den första ännu ej grupperade passage som får bilda en period enligt A03. Perioden omfattar tider från denna passage till och med exakt 60 minuter senare. Nästa sådan passage utanför perioden startar nästa period. Periodens ankare flyttas inte när en senare eller dyrare passage kommer in. Med rekommenderat A03 betyder detta den första avgiftsbelagda passagen.

Kravets ord ”inom 60 minuter” klargör inte om gränsen är inklusiv. Planen väljer `elapsed <= 60 minuter`, även i linje med startkodens avsikt. Jämför en fullständig `TimeSpan`; jämförelse med trunkerade heltalsminuter skulle felaktigt acceptera exempelvis 60 minuter och 59 sekunder.

Ett rullande intervall där varje passage förlänger perioden kan kedja ihop en stor del av dagen. På en vanlig vardag:

| Passager | Förankrad gruppering, rekommenderad | Rullande kedja från föregående passage |
|---|---|---|
| 06:00 (8), 06:50 (13), 07:40 (18) | [06:00, 06:50] = 13, [07:40] = 18; totalt **31 kr**. | Alla intilliggande avstånd är 50 minuter; allt blir en kedja med **18 kr**. |
| 06:00 (8), 07:00 (18) | En period, **18 kr**. | Samma här; testar gränsens inklusivitet. |
| 06:00 (8), 07:00:00 + 1 tick (18) | Två perioder, **26 kr**. | Också två utan avrundning. |

Ett annat rullande alternativ vore ett fönster som räknas om bakåt för varje ny passage. Utan ytterligare regler för hur redan debiterade passager ska hanteras blir det oklart och mer svårförklarligt. Implementera ingen sådan optimering.

#### A03 – två möjliga tolkningar av avgiftsfria passager

`Krav.txt` anger vilka tider som kostar 0 kr och att flera passager inom 60 minuter beskattas en gång. Det sägs inte uttryckligen om en avgiftsfri passage startar en debiteringsperiod. Båda följande tolkningar behöver därför kunna diskuteras:

| Tolkning | Periodbildning | Exempel: 05:50 (0), 06:10 (8), 06:55 (13) | Argument och nackdel |
|---|---|---|---|
| **A: alla passager bildar perioder** | Även 0 kr startar en period och kan ingå i den. | Period 05:50–06:50 har maximum 8; ny period 06:55 har 13. Totalt **21 kr**. | Ligger nära ordet ”passager” utan ytterligare urval. Att originalet använder `dates[0]` ger visst stöd, men dess trasiga algoritm kan inte fastställa avsikten. En tillagd avgiftsfri passage kan oväntat höja totalen. |
| **B: endast avgiftsbelagda passager bildar perioder – rekommenderad** | En passage med positiv avgift startar eller ansluts till en period. Nollavgiftspassager redovisas separat utan periodnummer och ändrar inga periodstarter. | 05:50 redovisas som avgiftsfri. Period 06:10–07:10 har maximum 13. Totalt **13 kr**. | Tolkar timregeln som samdebitering av passager som annars skulle beskattas. Avgiftsfri trafik påverkar inte hur avgifter grupperas. Detta är ett uttryckligt tolkningsval, inte något kravtexten entydigt säger. |

**Rekommendation och motiv:** välj B. Syftet med en debiteringsperiod blir tydligare när den börjar med den första passage som faktiskt kan ge skatt. En kostnadsfri passage före 06:00 bör då inte förkorta den kommande samdebiteringsperioden. Det ger också en enkel avgränsning: 0-kronorspassager finns kvar i förklaringen men påverkar inte belopp eller periodindelning. I exemplet ger 06:10 och 06:55 redan 13 kr; att även registrera 05:50 ändrar inte detta.

Detta är en motiverad rekommendation under osäkerhet, inte ett påstående om företagets eller verklig skattelagstiftnings avsikt. Invarianten att tillagda **nollavgiftspassager** inte ändrar totalen gäller bara om B godkänns; den ska inte generaliseras till att varje ny avgiftsbelagd passage alltid beter sig monotont under förankrad gruppering.

Tidigare plan rekommenderade A. Denna revision rekommenderar B efter en förnyad bedömning av debiteringsbegreppet och det överraskande 13→21-resultatet. Företagets kravfil är oförändrad. Bekräfta A03 innan algoritmen implementeras. Om A väljs ändras algoritmen, resultatets periodkopplingar och P07:s förväntningar tillsammans. Bygg inte en inställning eller två parallella strategier för en enda ännu oklar regel.

### 7.3 Föreslagen algoritm i pseudokod

```text
Calculate(date, vehicleType, passageTimes):
    kontrollera giltig kategori och att listan finns
    sorted = stabilt sorterad kopia av (tid, ursprungligt radindex)

    om sorted är tom:
        returnera tomt resultat med total 0

    om kalkylatorns IsExemptVehicle är true eller kalendern gör dagen avgiftsfri:
        skapa passagebedömningar med avgift 0 och förklaring
        returnera dessa, inga debiteringsperioder, total 0

    windows = tom lista
    currentWindow = saknas

    för varje passage i sorted:
        fee = tariff.GetRate(passage.time)
        skapa passagebedömning; fee 0 får orsaken OutsideChargingHours

        om fee == 0:
            lämna periodnummer tomt och gå vidare till nästa passage

        om currentWindow saknas
           eller passage.time - currentWindow.start > SingleChargeDuration:
            om currentWindow finns: lägg till den färdiga perioden
            currentWindow = ny period med start = passage.time och max = fee
        annars:
            currentWindow.max = max(currentWindow.max, fee)

        koppla passagebedömningen till currentWindow.number

    lägg till den sista perioden om den finns
    uncappedTotal = summan av periodernas maximum
    remaining = DailyCapSek

    för varje period i kronologisk ordning:
        period.charged = min(period.max, remaining)
        remaining = remaining - period.charged

    total = summan av periodernas charged
    returnera passager, perioder, uncappedTotal, total och tillämpat dagstak
```

Pseudokoden följer rekommenderat A03-B. Kalkylatorn äger `SingleChargeDuration` och `DailyCapSek`; tariffen levererar bara tidsavgiften. Periodens inkluderade slutgräns räknas också här och följer med resultatet. En nollavgiftspassage avslutar eller förlänger inte en öppen period; nästa avgiftsbelagda passage jämförs alltid med den oförändrade starttiden.

Tidsdifferensen använder hela tiden sedan midnatt, exempelvis skillnaden mellan två `TimeOnly.ToTimeSpan()`. Den första avgiftsbelagda passagen räknas en gång, sista perioden avslutas uttryckligen och periodmaximum behålls över iterationerna. En dag med enbart nollavgiftspassager får inga debiteringsperioder. Räkna aldrig genom att återkommande dra bort första passagens avgift från en totalsumma.

Sorteringen kostar O(n log n), den efterföljande genomgången O(n). Minnet är O(n) för indata och förklaringen. Ett mer avancerat fönsterträd, parallellism eller cache saknar nytta här.

### 7.4 Dagstak och begriplig redovisning

Applicera dagstaket efter att varje period fått sitt maximum. Fördela sedan återstående 60 kr kronologiskt på perioderna, som i pseudokoden. Det är ett presentationsval för att göra summan spårbar, inte en ny skatteregel. Om summan före tak är 65 kr blir totalen 60 kr och reduktionen 5 kr.

Exempel: 06:00, 07:01, 08:02, 09:03, 15:30 ger periodmaximum 8, 18, 13, 8, 18. Debiterade periodbelopp blir 8, 18, 13, 8, 13. Summan är 60 kr. Även senare passager ska få förklaringar; avbryt inte beräkningen så snart taket nåtts.

Visa beloppet en gång per period. En passage som ingår i periodens maximum är inte automatiskt ”avgiftsfri” på samma sätt som en motorcykel eller helgdag. Skilj mellan undantag, samdebitering och nedsättning på grund av dagstak.

### 7.5 Svensk kalender utan ett hårdkodat år

Tolka helgdag som allmän helgdag enligt [lag (1989:253)](https://www.riksdagen.se/sv/dokument-och-lagar/dokument/svensk-forfattningssamling/lag-1989253-om-allmanna-helgdagar_sfs-1989-253/). Detta är **antagande A04** för ett uttryck som kravtexten inte definierar närmare.

| Typ | Datumregel |
|---|---|
| Fasta helgdagar | 1 januari, 6 januari, 1 maj, 6 juni, 25 december, 26 december. |
| Söndagar | Alltid helgdag; lördag är separat avgiftsfri enligt uppgiften. |
| Påskdag | Beräknas med en dokumenterad gregoriansk computus, exempelvis Meeus/Jones/Butcher. |
| Långfredag / annandag påsk | Påskdag −2 / +1 dag. |
| Kristi himmelsfärdsdag / pingstdag | Påskdag +39 / +49 dagar. |
| Midsommardag | Lördagen mellan 20 och 26 juni. |
| Alla helgons dag | Lördagen mellan 31 oktober och 6 november. |

Beräkna att en dag är avgiftsfri om den är helg, juli, allmän helgdag eller om **nästa kalenderdag är allmän helgdag**. Kontrollera inte om nästa dag bara är generellt avgiftsfri: då skulle exempelvis varje fredag före en vanlig lördag och 30 juni före juli felaktigt bli avgiftsfria.

Midsommarafton följer av dagen före midsommardagen, julafton av dagen före juldagen och nyårsafton av dagen före nyårsdagen. De kräver inga nya fristående undantag. Hantera årsskiftet: 31 december följs av 1 januari nästa år. Detta kan uttryckas direkt för 31 december och undviker även overflow vid `DateOnly.MaxValue`.

Beräkna påsk med kalenderalgoritm, inte astronomiska nätverksanrop eller uppskattningar av månfas. [US Naval Observatory](https://aa.usno.navy.mil/faq/easter) beskriver skillnaden mellan kyrklig och astronomisk påsk. Kontrollera kalenderalgoritmen mot oberoende förväntade datum, bland annat [2026](https://aa.usno.navy.mil/api/observances/christian?year=2026) och [2027](https://aa.usno.navy.mil/api/observances/christian?year=2027). Appen använder inga av dessa tjänster under drift.

Detta är samma uppsättning moderna, återkommande kalenderregler för de år användaren beräknar, inte en historisk simulator för skatte- eller helgdagslagstiftning. Lägg inte till en hårdkodad begränsning till 2013. Vid kalenderdatum långt bakåt i tiden gäller den dokumenterade gregorianska modellen, inte påstådd historisk svensk kalenderpraxis.

För överlappande avgiftsfria orsaker väljer domänen en primär orsak i ordningen fordon, juli, helg, helgdag, dagen före helgdag, avgiftsfri tid. UI översätter den valda orsaken utan en egen prioriteringsregel. Beloppet påverkas inte av ordningen. Kalenderns rörliga regler verifieras framför allt genom deras effekter på vardagar; ett 0-kronorstest på en söndag bevisar inte att påskdatumet beräknats korrekt.

## 8. Databasbeslut och eventuell datamodell

### 8.1 Beslut för MVP

**Ingen databas.** Appen är en räknare, inte ett passage- eller fordonsregister. Kraven anger varken sparad historik, användarägda data, registreringsnummer eller administration av regler. Ett fungerande formulär behöver inte långlivad lagring för att uppfylla uppgiften.

| Alternativ | Fördel | Kostnad/risk | Bedömning |
|---|---|---|---|
| Oföränderlig tariff i domänen | Enkel att läsa, versionshantera och testa. Samma regler varje gång koden körs. | Regeländring kräver kodändring och ny version. | Rekommenderat för kodprovet. |
| JSON/appsettings | Kan ändras utan omkompilering. | Kräver bindning, validering av överlapp/luckor, felhantering och versionsspårning. Kan göra resultat miljöberoende. | Välj endast vid ett faktiskt krav på externt redigerbara regler. |
| Tarifftabeller i SQL Server | Passar administration och giltighetsperioder i en större produkt. | DB-beroende vid läsning, migrations, seedning, versionshantering och fler integrationsfel. | Avstå i MVP. |
| Passage-/resultathistorik i SQL Server | Beständighet och relationsconstraints. | Databasstart, anslutning, migrations och tester behöver underhållas. | Separat tillval efter att ett tydligt användningsfall valts. |
| SQLite som senare historiklager | Enkel lokal filbaserad demonstration. | Annat databassystem, egna lås-/datatypsbeteenden och fortfarande migrations. | Möjligt enklare alternativ om lokal historik blir enda behovet. Inte heller nödvändigt nu. |

Regler i källkod är här ett avsiktligt val. De ska ligga samlat och vara oföränderliga, inte vara utspridda `if`-satser i UI. Versionshantera tariff, kalenderantaganden och algoritm tillsammans. Ett enkelt `RulesVersion`, exempelvis `kodprov-v1`, blir relevant om resultat senare sparas; i MVP räcker dokumentation och Git-version.

### 8.2 Så läggs historik till utan att bygga om kärnan

Ett konkret nytt krav kan vara: ”Spara denna beräkning och visa dess redovisning efter omstart.” Då tillkommer ett separat användningsfall för att spara ett redan uträknat resultat. Kalkylatorn och dess enhetstester ändras inte.

Lägg då ett smalt `ICalculationHistoryStore` i Application med exempelvis `SaveAsync` och `GetAsync`, endast för de operationer UI faktiskt använder. Implementera det i Infrastructure. Detta är en gräns mot en extern resurs, inte ett generiskt repository per entitet. Exponera inte `DbSet`, `IQueryable` eller EF-typer i domänen eller det befintliga beräkningskontraktet.

### 8.3 Liten SQL Server-modell om historik väljs

Följande är en **villkorad skiss**, inte beställd MVP eller ett automatiskt arbetsmoment dag 9. Den följer rekommenderat A03-B och får omprövas när ett verkligt historikbehov beslutas. Tre tabeller bevarar både resultat och förklaring utan att duplicera en periodavgift på varje passage:

| Tabell | Kolumner och constraints |
|---|---|
| `TollCalculations` | `Id uniqueidentifier` PK; `LocalDate date NOT NULL`; `VehicleType smallint NOT NULL` med check för definierade kategorier; `RulesVersion nvarchar(40) NOT NULL`; `CreatedAtUtc datetimeoffset(7) NOT NULL`; snapshot av `AppliedDailyCapSek int CHECK > 0` (60 för kodprovet); `UncappedTotalSek int NOT NULL CHECK >= 0`; `TotalSek int NOT NULL CHECK >= 0`, `<= AppliedDailyCapSek` och `<= UncappedTotalSek`. |
| `CalculationWindows` | `CalculationId uniqueidentifier` FK till beräkningen; `WindowNumber int CHECK > 0`; sammansatt PK `(CalculationId, WindowNumber)`; `StartLocal` och `EndInclusiveLocal time(7)`; `MaximumFeeSek int CHECK IN (8,13,18)`; `ChargedFeeSek int CHECK >= 0 AND <= MaximumFeeSek`. |
| `CalculationPassages` | `CalculationId uniqueidentifier` FK; `SequenceNumber int CHECK >= 0`; sammansatt PK `(CalculationId, SequenceNumber)`; `LocalTime time(7)`; `FeeBeforeGroupingSek int CHECK IN (0,8,13,18)`; nullable `FreeReason smallint`; nullable `WindowNumber int`. Sammansatt FK `(CalculationId, WindowNumber)` till periodtabellen hindrar koppling till en annan beräknings period. |

`time(7)` bevarar domänens tickprecision. `int` i SEK undviker flyttalsfel. Periodnummer är bara unikt inom en beräkning, vilket framgår av nyckeln. Dubblettider är tillåtna; det ska inte finnas ett unikt index på datum/tid. Indexera på `(CreatedAtUtc, Id)` om historiken listas i tidsordning. För uppslag via beräknings-ID räcker de angivna nycklarna; lägg inte till ett index för varje kolumn.

Spara hela grafen i en transaktion. Summan av barnradernas debitering är ett invariant som applikationens sparflöde och integrationstester måste verifiera; en vanlig `CHECK` över en rad kontrollerar inte detta automatiskt. Snapshots ändras inte i efterhand. Ny beräkning med nya regler skapar ett nytt resultat.

Separata `Vehicles` och `VehicleTypes`-tabeller är inte motiverade när endast kategori behövs i en beräkning. En verklig fordonsidentitet blir aktuell först om registrerade passager för samma fordon ska samlas över tid. Då måste även duplikathantering mellan importförsök och identitetsregler bestämmas. Den frågan ska inte lösas genom ett förhastat registreringsnummerfält i MVP.

Ingen tariffseedning behövs när tariffen fortfarande finns i kod. Om redigerbara databasregler senare krävs, inför oföränderliga regelversioner och rader med giltighetsperiod, start/slut och belopp. Tillåt inte att gamla tariffposter redigeras så att sparade resultat ändrar innebörd. Kräv validering av överlapp och luckor; sådana intervallconstraints följer inte automatiskt av vanliga SQL Server-nycklar.

### 8.4 EF Core och migrations vid ett sådant tillval

- Placera `TollDbContext`, EF-konfigurationer, lagringsmodeller och migrations i Infrastructure. Handmappa den lilla resultatgrafen; inget mappningsbibliotek behövs.
- Använd `IDbContextFactory<TollDbContext>` inne i lagringsimplementationen och skapa/disponera ett kortlivat context per operation. Behåll inte en långlivad context över en Blazor-circuit. Detta följer [Microsofts Blazor/EF-råd](https://learn.microsoft.com/en-us/aspnet/core/blazor/blazor-ef-core?view=aspnetcore-10.0).
- Spara asynkront och skicka `CancellationToken` genom verklig I/O. Den rena beräkningen fortsätter vara synkron.
- Skapa och granska en initial migration. Versionshantera migrations; senare schemaändringar får nya migrations. Ändra inte redan använda historiska migrations.
- Låt utvecklaren uttryckligen applicera migrations enligt README. Kräv inte automatisk schemaändring vid varje webbstart. Ange Infrastructure som migrationsprojekt och Web som startprojekt i de faktiska kommandon som senare verifieras.
- Förvara anslutningsuppgifter i lokal secrets-hantering eller miljövariabler. Lägg inte anslutningshemligheter i repo eller exempel.
- Testa tom databas → migrations → spara → läs samma förklaring → omstart/ny context med riktig SQL Server via Testcontainers. Testa FK, constraints, tillåtna dubbletter och rollback. EF InMemory ersätter inte dessa tester.

## 9. Blazor-gränssnitt och användarupplevelse

### 9.1 MVP med en sida och en dag

Formuläret innehåller fordonstyp, ett gemensamt datum, en lista passagetider, knappar för att lägga till/ta bort tid och en tydlig beräkningsknapp. Lägg till en kort text om svensk lokal tid och att alla passager gäller samma fordon och dag.

En dag i taget gör dagstaket synligt och eliminerar oklar gruppering över midnatt. Att samtidigt bygga flerdagssammanställning ger relativt liten nytta. Om det senare läggs till ska tider först grupperas per lokal dag och varje dag anropa samma domänkalkylator; ett nytt dygn får egen periodisering och eget tak.

### 9.2 Resultatvy

Föreslagen ordning:

1. **Total trängselskatt: 31 kr** och vald dag/fordonstyp.
2. Kort sammanfattning: antal passager och perioder, summa före dagstak, eventuell reduktion och status ”Dagstaket 60 kr uppnått”. Visa takstatus även när summan är exakt 60 utan reduktion.
3. Passagetabell: tid, passageavgift före samdebitering, periodnummer och förklaring. Avgiftsfria passager får exempelvis ”0 kr – juli” eller ”0 kr – avgiftsfri tid”.
4. Periodtabell: första avgiftsbelagda passage, den av domänen uträknade slutgränsen inklusive 60 minuter, högsta passageavgift och faktiskt debiterat belopp. Nollavgiftspassager visas utan period enligt rekommenderat A03.
5. Kort förklaring av den förankrade 60-minutersregeln. Exempeldata kan erbjudas som ett litet tillval om det underlättar granskningen.

För exempelpassagerna 06:00, 06:50 och 07:40 blir passageavgifterna 8, 13 och 18 kr, medan perioderna debiteras 13 och 18 kr. Det ska gå att se kopplingen utan att summera samma periodavgift flera gånger.

### 9.3 Komponentansvar

- `Calculator.razor` håller formulärets state, anropar `CalculateDailyToll` via DI och visar resultat/fältfel.
- `PassageEditor.razor` hanterar redigerbara tidsrader och stabila UI-nycklar. Den känner inga skatteregler.
- `CalculationResult.razor` presenterar redan uträknade domänresultat. Den formaterar SEK och orsaker men räknar inte ut skatt, maxbelopp eller perioder.
- `Program.cs` registrerar beroenden och Interactive Server. Ingen separat HTTP-API-runda från serverkomponenten till samma app behövs.

En privat redigerbar radtyp är motiverad om den behövs för stabila radnycklar. Övriga formulärfält kan ligga direkt i komponentens state. Vid beräkning tas en enda `DailyTollRequest`-snapshot; bygg inte både en fullständig `FormModel` och flera nästan identiska input-DTO. Resultatet går direkt till presentationen. `PassageEditor` kan börja som markup i sidan och extraheras först om det förenklar koden; komponentuppdelningen kräver inga ytterligare serviceklasser.

### 9.4 Fel och praktisk användbarhet

Använd etiketter, tangentbordsvänliga knappar, tillgänglig valideringssammanfattning och tabellrubriker. Informationen får inte kommuniceras enbart med färg. En enkel responsiv sida och ramverkets grundstyling räcker.

När indata ändras ska gammalt resultat rensas eller tydligt markeras som inaktuellt; det får inte se ut att avse den nya inmatningen. Ett misslyckat beräkningsförsök visar fel utan att gamla belopp framstår som nya. Ett borttaget fält ska även ta bort tillhörande gammal validering.

Tom lista ger 0 kr med ”Inga passager angivna”. En befintlig tom rad ger valideringsfel. Låt inte defaultvärdet för enum innebära att ett saknat fordonsval blir en bil i smyg. Återanslutningsmeddelande för Interactive Server får behållas i enkel standardform. Förklara i README att formulärstate inte är beständigt vid omladdning eller förlorad circuit.

Ingen inloggning, administrationssida, avancerad navigering, export eller fordonsregistrering ingår.

## 10. Teststrategi och konkret testmatris

### 10.1 Kvalitet, evidens och prioritering

**Inga tester har körts mot originalkoden.** Felen i avsnitt 2 är statiskt identifierade och exemplen är manuellt härledda. Ordet regressionstest betyder här ett planerat skydd mot dessa feltyper i den nya lösningen. Det betyder inte att ett test har observerats fallera mot originalet. En röd–grön-cykel i den nya koden bevisar inte heller originalets exekverade beteende. Om ett exakt originalutfall senare behöver bekräftas ska det köras i en separat, tillfällig harness med oförändrade originalfiler, och resultatet dokumenteras först därefter. En sådan harness är inget obligatoriskt MVP-projekt.

Målet är att upptäcka fel i regler och kontrakt med lättförståeliga förväntningar, inte att nå ett visst antal tester eller 100 procent täckning. ID:n nedan är spårbarhetsgrupper; de är inte ett krav på en testmetod per rad. En `[Theory]` kan ha flera tydligt namngivna dataset. Dela däremot inte ihop orelaterade beteenden i ett enda långt test som blir svårt att felsöka.

Konsolidering jämfört med föregående plan:

- Alla tariffgränser ryms i en gemensam datadriven testfamilj. Separata mittpunkts- och sista-minuten-tester som verifierar samma gräns tas bort. En riktad regression för det felaktiga minutvillkoret behålls.
- Fordonskategorier, kalenderdatum, periodmaximum och de tre dagstaksfallen grupperas efter beteende med explicit expected per dataset.
- Resultatsummor och takfördelning verifieras i domäntesterna; hela matrisen upprepas inte i Application eller UI. Application får en familj för valideringsfel och ett representativt lyckat helhetsflöde.
- Undvik direkt tester av privata hjälpfunktioner, mockade domänklasser och publika API:er som bara skapas för tester. Kalendern verifieras genom sitt publika datumkontrakt och observerbara vardagseffekter, inte genom att en söndag råkar ge 0 kr.

Skriv först T02 och P02–P04 för de tydligaste felriskerna. Lås därefter tariffgränserna T01 och tolkningarna P05/P07. Implementera fordon och kalender med V01–V02/K01–K06, följt av dagstak, indataegenskaper och applikationskontrakt. Ordningen inom respektive milstolpe får följa vad som just byggs; skriv inte hela sviten innan första avgränsade beteendet finns.

Alla tester följer AAA och använder beskrivande engelska namn, exempelvis `Calculate_PassagesExactlySixtyMinutesApart_UsesHighestFee`. Använd `[Theory]`/`[InlineData]` för enkla värden och `[MemberData]` när passagelistor eller datumset blir tydligare. Förväntade värden anges oberoende av produktionsalgoritmen. Testa verklig tariff/kalender i kalkylatorn och verklig kalkylator i Application. Ingen mocking- eller property-based-dependency behövs i MVP.

Alla tider är svenska lokala tider. Standarddatum är **2026-11-09**, en vanlig måndag, och standardfordonet är `Car`. Typade testdata undviker implicit kulturparsning. Samtliga belopp och perioder nedan är planerade förväntningar för den nya lösningen efter godkända antaganden.

### 10.2 Tariff – en gränsfamilj och riktade regressioner

**T01:** en gemensam teori för varje gräns. ”Före” är 1 tick före gränsen, ”efter” 1 tick efter; 1 tick är 100 ns. Det verifierar även att den sista sekunden av en minut hör till rätt intervall. Domänen ska inte trunkera tidsvärdet till hela minuter.

| Gräns | Förväntat före / på / efter, kr |
|---|---|
| 06:00 | 0 / 8 / 8 |
| 06:30 | 8 / 13 / 13 |
| 07:00 | 13 / 18 / 18 |
| 08:00 | 18 / 13 / 13 |
| 08:30 | 13 / 8 / 8 |
| 15:00 | 8 / 13 / 13 |
| 15:30 | 13 / 18 / 18 |
| 17:00 | 18 / 13 / 13 |
| 18:00 | 13 / 8 / 8 |
| 18:30 | 8 / 0 / 0 |

| ID | Ytterligare dataset | Förväntat och syfte |
|---|---|---|
| T02 | 09:00, 12:15, 14:29 | 8 kr för varje tid. Riktad regression för originalets villkor som felaktigt kräver minut ≥30 under varje timme. |
| T03 | 00:00 och 23:59:59.9999999 | 0 kr. Täcker de avgiftsfria delarna på vardera sidan av den positiva tabellen. |

### 10.3 Fordon och domänens grundkontrakt

| ID | Dataset | Förväntat |
|---|---|---|
| V01 | En passage 07:00. `Car`: 18 kr. Var och en av `Motorcycle`, `Tractor`, `Emergency`, `Diplomatic`, `Foreign`, `Military`: 0 kr. | En fordonsfamilj med explicit expected per kategori. Undantagna fordon får `ExemptVehicle` och inga debiteringsperioder. |
| V02 | Direkt domänanrop med null-lista; separat dataset med enumvärde 999 på vanlig dag och i juli. | `ArgumentNullException` för saknad lista; `ArgumentOutOfRangeException` för okänd kategori även på avgiftsfri dag. Applikationens användarvänliga fel verifieras endast i E01. |

V02 kan vara två små tester eftersom felkontrakten skiljer sig. Bevara läsbarheten i stället för att pressa in olika exceptionstyper i en generell hjälptestare.

### 10.4 Kalender – datadrivna förväntningar med vardagseffekter

Kalenderns publika datumkontrakt kontrolleras med explicit förväntad avgiftsfrihet/orsak. Ett representativt fall per regelkoppling går även genom hela kalkylatorn; det finns ingen anledning att dubblera alla datum på båda nivåerna. Vid beloppskontroll används en bil kl. 07:00, där skattepliktig dag ger 18 kr och avgiftsfri dag 0 kr.

| ID | Datum/dataset | Förväntat och syfte |
|---|---|---|
| K01 | 2026-11-09; 2026-11-14; 2026-11-15 | Vardag: skattepliktig. Lördag/söndag: avgiftsfria. |
| K01 | 2025-07-08, 2026-07-08, 2027-07-08 | Avgiftsfria med orsaken juli i olika år. |
| K02 | 2026-01-01, 01-06, 05-01, 06-06, 12-25, 12-26 | Samtliga avgiftsfria. När datumet är helg kan primärorsaken vara `Weekend`. |
| K02 | 2026-01-05, 06-05 och 12-24 | Avgiftsfria dagar före helgdag. 06-05 visar särskilt effekten av nationaldagen på en lördag. |
| K03 | 2026-04-02, 04-03, 04-06, 05-13, 05-14 | Avgiftsfria: före långfredag, långfredag, annandag påsk, före himmelsfärd och himmelsfärd. Vardagsdatum skiljer korrekt påskberäkning från ett generellt helgundantag. |
| K03 | 2027-03-25, 03-26, 03-29, 05-05, 05-06 | Samma effekter ett annat år, där påsken ligger i mars. |
| K03 | 2026-04-05/05-24 och 2027-03-28/05-16 | Påsk-/pingstsöndagar är avgiftsfria. Dessa kontrollfall täcker helgdagarna men bevisar inte ensamma en korrekt rörlig kalender. |
| K04 | 2026-06-19/06-20; 2026-10-30/10-31; 2027-11-05/11-06 | Alla avgiftsfria. Fredagsfallen verifierar midsommardagens placering och alla helgons dag i både oktober och november. |
| K05 | 2026-12-31 och 2027-01-01 | Båda avgiftsfria; nästa dags helgdag hittas över årsskiftet. |
| K06 | 2026-06-30, 2026-11-13, 2026-12-30 och 2024-02-29 | Alla skattepliktiga, 18 kr kl. 07:00. Dagen före juli, vanlig fredag, dagen före en avgiftsfri nyårsafton och en vanlig skottdag skapar inga extra undantag. |

Påskfixturerna bygger på de oberoende 2026-/2027-datum som länkas i avsnitt 7.5. Expected skapas inte genom ett anrop till den egna påskfunktionen. Tekniska extremår och ytterligare kalenderfixturer är möjliga kompletteringar om ett konkret fel eller en algoritmrisk motiverar dem; de får inte tränga undan fallen ovan.

### 10.5 Dagsberäkning – fokuserade scenarier

| ID | Passager/dataset | Förväntat och den felrisk som täcks |
|---|---|---|
| P01 | [07:00]; tom lista; [05:00, 05:30] | 18 kr/en period; 0 kr/inga rader eller perioder; 0 kr/två förklarade rader men inga perioder enligt A03-B. Dessa enkla basfall kan vara separata datadrivna körningar. |
| P02 | [06:00, 06:30, 06:40] respektive [07:30, 08:00, 08:15] | 13 respektive 18 kr, en period vardera. Tidigare maximum får varken debiteras igen eller sänkas av senare lägre avgift. |
| P03 | [06:00, 07:00]; [06:00, 07:00 + 1 tick]; [06:00, 07:01] | 18, 26, 26 kr. Exakt gräns inkluderas men inget truncerat minutvärde eller millisekunddel får dölja en överskridning. |
| P04 | [06:00, 08:00, 08:10] | 21 kr, periodstarter 06:00 och 08:00. Avslöjar att ankaret måste flyttas efter ett glapp. |
| P05 | [06:00, 06:50, 07:40] | 31 kr: periodmaximum 13 och 18. Avslöjar rullande kedjegruppering som annars skulle ge 18 kr. |
| P06 | P05 i ordningen [07:40, 06:00, 06:50]; ytterligare dataset [06:00, 06:50, 06:50, 07:40] | 31 kr och samma debiteringsperioder i båda. Alla tre respektive fyra rader finns kvar med rätt ursprungligt index. Sortering och exakt dubblett får inte ändra beloppet. |
| P07 | [06:10, 06:55] och [05:50, 06:10, 06:55] | 13 kr i båda enligt rekommenderat A03-B; periodstart 06:10. Den extra 05:50-raden har 0 kr, orsak `OutsideChargingHours` och inget periodnummer. Tolkning A skulle ge 21 kr i det andra datasetet och ska inte implementeras samtidigt. |
| P07 | [17:45, 18:30] | 13 kr; 18:30-raden är avgiftsfri och saknar periodnummer. Testar även en nollavgiftspassage efter en positiv passage. |
| P08 | [06:00, 07:01, 08:02, 09:03] | 47 före/efter tak; reduktion 0 och takstatus false. |
| P08 | Föregående lista plus 17:00 | 60 före/efter tak; reduktion 0 och takstatus true. |
| P08 | Samma första fyra tider plus 15:30 | 65 före tak, 60 efter; reduktion 5 och takstatus true. Periodernas maximum är 8,18,13,8,18 och deras debiteringar 8,18,13,8,13. Alla passager redovisas även när taket nås. |
| P09 | Samma kalkylator: 2026-11-09 [00:00, 23:59], sedan 2026-11-10 [06:00]; separata dataset med 65-kronorslistan för båda dagarna samt bil→motorcykel kl. 07:00. | 0→8 kr; 60→60 kr per dag; 18→0 kr mellan fordon. Ingen överförd period, global maxgräns eller annan kvarvarande state. Samla inte alla dessa körningar i ett svårtolkat jättetest. |
| P10 | En ändringsbar, osorterad indatalista. Beräkna och ändra därefter ursprungslistan. | Kalkylatorn ändrar inte indata. Efterföljande ändringar hos anroparen ändrar inte det redan returnerade resultatet. |

I P08 verifieras även att summan av periodmaximum är summa före tak och att summan av debiteringarna är totalen. Det fångar fel som ett ensamt `Assert.Equal(60, total)` skulle dölja. Dessa assertions hör till samma redovisningsinvariant och behöver inte upprepas överallt.

MVP stöder inte flera datum i samma förfrågan. P09 verifierar oberoende dagsanrop och tider nära midnatt, inte ett ännu obefintligt flerdags-API. En framtida import ska uttryckligen dela upp datum eller avvisa dem; den får inte tyst filtrera passager.

### 10.6 Application – ett felkontrakt och ett lyckat flöde

| ID | Dataset/scenario | Förväntat |
|---|---|---|
| E01 | Saknat datum; saknad kategori; kategori 999 på vanlig dag respektive i juli; null-lista; en lista med två tider och en null-rad. | Fältkopplat fel för respektive problem, inget resultat och inga delbelopp som ser slutliga ut. Samma valideringsfamilj med separata dataset; inte en kopia av domänens tariff- och kalendersvit. |
| E02 | Ett giltigt anrop med verklig domän och P05:s tider; dessutom tom lista som eget kontraktsdataset. | 31 kr, tre rader, två perioder och första maximum 13; tom lista är i stället ett giltigt resultat med 0 kr. Domänresultatet går direkt till svaret utan DTO-mappning. |

Blazor-specifik parsning, radnycklar, formatering och inaktuellt resultat testas i UI, inte genom att Application ges kännedom om komponenter. Typade domänvärden behöver inga kulturberoende parsningstester. Granska att ingen lokal-/UTC-konvertering sker i beräkningen; Linux-CI i UTC och den manuella lokaltidskontrollen ger kompletterande miljöevidens, inte ett generellt bevis för alla tidszoner.

### 10.7 UI- och eventuella integrationstester

| ID | Manuell kontroll i riktig webbläsare | Godkänt när |
|---|---|---|
| U01 | Lägg till, ta bort och redigera tider med tangentbord; byt fordon/datum. | Rätt rader beräknas; inga gamla rader eller valideringsfel ligger kvar. |
| U02 | Kör P05, P07 och P08:s takfall samt ett fordons-/kalenderundantag. | Belopp, perioder, skäl och takstatus stämmer. Nollavgiftspassager har inget periodnummer enligt rekommendationen. |
| U03 | Tom lista, tom tillagd rad, saknat datum/fordon; ändra indata efter lyckat resultat. | Tom lista förklaras som 0; ofullständiga fält får fel; gammalt resultat rensas eller markeras inaktuellt. |
| U04 | Kontrollera att inmatade svenska datum/tider återges oförändrat, kör från Windows och en host i annan lokal zon om tillgänglig, kontrollera smal vy. | Samma inmatade värden och rätt gränsbelopp. Ange vilka miljöer som faktiskt använts; kalla inte en UTC-byggning en genomförd interaktiv flermiljötest. |

Ett fokuserat bUnit-test för inaktuellt resultat eller fel på en tom tidsrad kan tillkomma om komponentstate visar sig vara en verklig risk. En komplett webbläsarsvit eller två olika UI-testramverk ryms inte i basplanen.

Ingen publik API byggs för att kunna använda `WebApplicationFactory`. Ett host-smoketest kan kontrollera uppstart och HTTP-svar, men verifierar inte Blazors interaktiva händelser. Application-tester med verklig domän och faktisk UI-kontroll är mer träffsäkra för MVP.

Om databas senare beställs tillkommer ett separat integrationsprojekt med riktig SQL Server via Testcontainers: migration från tom databas, roundtrip av P08:s 65→60-resultat med förklaring, viktiga constraints, tillåtna dubbla tider, rollback och oföränderlig historik. Det tillvalet ingår inte i 7–10-dagarsplanen. EF InMemory ersätter inte relationsdatabasens beteende; mocks kan endast komplettera för I/O-felhantering.

## 11. Utvecklingsfaser för ungefär 7–10 dagar

Planen är relativ till projektstart, inte ett löfte om vissa kalenderdatum. Målet är en fungerande MVP senast omkring dag 7, följd av granskning och buffert dag 8–10. Sjudagarsversionen måste ta in slutkontrollerna tidigare. Tidsåtgången är ett grovt planeringsantagande om **40–60 fokuserade timmar**, inte en verifierad uppskattning av kandidatens arbetstakt. 7–10 dagar är rimligt om flera timmar per dag finns tillgängliga och scope hålls; vid enstaka kvällstimmar behövs längre kalendertid.

| Arbetsområde | Grov budget |
|---|---:|
| M0–M1: beslut, originalimport, skelett och CI | 6–9 h |
| M2: tariff och typat fordonsval | 4–6 h |
| M3: kalender | 5–7 h |
| M4: dagsberäkning och förklaringar | 7–10 h |
| M5: applikationskontrakt | 3–4 h |
| M6: enkel Blazor-sida | 7–10 h |
| M7: slutgranskning och körinstruktioner | 4–6 h |
| Felrättningsbuffert | 4–8 h |

Milstolparnas dagsintervall kan överlappa eftersom de inte tar hela dagar var för sig. Bufferten ska inte förbrukas på nya funktioner innan slutgranskningen är klar. De villkorade databasförslagen i avsnitt 8 är en framtidsskiss, inte ett extra arbetsblock inom dessa timmar.

Varje milstolpe avslutas med genomgång av diff, relevanta tester och kriterierna nedan innan nästa påbörjas. Git-commits och push görs efter användarens godkännande i den senare arbetsprocessen; planen utför inga sådana åtgärder.

### M0 – lås uppdragets tolkningar och importera original, dag 1

- **Arbete/projekt:** ännu inga affärsimplementationer. Bevara sex originalfiler under `original/`, lägg den godkända planen under `docs/` och skriv kort README med syfte, aktuell status och hänvisning till spårbarhetstabellen i 2.5.
- **Beslut:** bekräfta kategorierna A01, förankring/inkluderad gräns A02, nollavgiftens påverkan A03, kalender A04 och en dag utan lagring A05/A06 i avsnitt 13.
- **Tester/kontroll:** jämför originalfilerna med zip-underlaget; kontrollera att inga hemligheter eller oavsiktliga genererade filer ingår.
- **Beroende:** materialanalysen i detta dokument.
- **Acceptans:** beslut och kända luckor finns samlade; originalet går att jämföra med framtida lösning.
- **Commitförslag:** `chore: preserve original exercise and document implementation plan`.
- **Risk:** ett för sent besked om A03 ändrar periodstarter. Klargör det före algoritmen; bygg inte ett konfigurationssystem för båda alternativen.

### M1 – körbart skelett och tidig CI, dag 1–2

- **Arbete/projekt:** solution, Domain/Application/Web, två testprojekt, standard Blazor-start, `.editorconfig`, gemensamma bygginställningar och `global.json`. Enkel CI för restore/build/test.
- **Klasser/komponenter:** endast nödvändig webbmall och värdregistrering; ingen provisorisk skatt i `.razor`.
- **Tester:** verklig testupptäckt verifieras när första domänbeteendet tillkommer; ett grönt bygge med noll tester får inte beskrivas som verifierad affärslogik. Behåll inga meningslösa `true == true`-tester.
- **Beroende:** M0 och vald stabil SDK/test-runner.
- **Acceptans:** appen startar, referenser pekar inåt, restore/build fungerar lokalt och i CI. Initial tom testkörning är tydligt märkt.
- **Commitförslag:** `chore: establish solution boundaries and CI`.
- **Risk:** test-runner och paketversioner tar tid. Välj en stabil kompatibel kombination, lås den och undvik parallell utvärdering av flera runners.

### M2 – tariff och typat fordonsval, dag 2–3

- **Arbete/projekt:** Domain och Domain.Tests. Flytta originalets tidsavgiftsansvar till `TollTariff`, med privat tabellrad, och rätta minutvillkoret. Ersätt strängbaserad fordonsrepresentation med `VehicleType` enligt spårbarhetstabellen. Den lilla undantagskontrollen implementeras i kalkylatorn i M4, inte i tariffen.
- **Tester:** T01–T03. Börja med T02:s 09:00→8 kr, och komplettera gränsfamiljen. Skriv inte tester som bara räknar enumvärden eller motsvarar dess deklaration.
- **Beroende:** M1.
- **Acceptans:** samtliga avgiftsgränser är testade; tariffen känner varken till fordon eller dagstak; det nya fordonskontraktet är typat. Undantagsbeteendet blir verifierat först i M4.
- **Commitförslag:** `refactor: extract time tariff and replace vehicle type strings` med kravbaserade tariffregressioner i samma begripliga förändring, eller två fokuserade commits.
- **Risk:** minutgränser modelleras som exakt slut på minuten i stället för exklusiv nästa gräns. Använd tabellen i avsnitt 7.1.

### M3 – kalender för flera år, dag 3–4

- **Arbete/projekt:** ersätt originalets årslista med `SwedishTollCalendar`, `TollFreeReason` och Domain.Tests. Behåll regelansvaret men ändra den felaktiga årsbegränsningen uttryckligen.
- **Tester:** K01–K06 som datadrivna familjer, inklusive oberoende påskfixturer och observerbara vardagseffekter. Verifiera att vanlig fredag och 30 juni inte blir avgiftsfria. Exponera inte privata kalenderhjälpare enbart för att öka testantalet.
- **Beroende:** M2 och dokumenterat A04.
- **Acceptans:** kalendern fungerar utan en årslista eller nätverk, årsskiftet är korrekt och juli gäller oberoende av år. Kalenderorsaker är typade.
- **Commitförslag:** `feat: calculate Swedish toll-free dates across years`.
- **Risk:** testdata beräknas med samma felaktiga påskformel som produktionskoden. Använd explicit förväntade datum och källor.

### M4 – periodisering, dagstak och förklaringar, dag 4–5

- **Arbete/projekt:** omarbeta originalets dagsberäkning till `TollCalculator`, med privat fordonsundantag, egna värden för periodlängd/dagstak, samt `PassageAssessment`, `ChargeWindow` och `TollCalculation`. Återanvänd M2:s tariff och M3:s kalender; kopiera inte tillbaka deras regler till kalkylatorn.
- **Tester:** börja med P02/P03/P04, komplettera P01–P10 samt V01–V02. Assert även perioder/summor där de skiljer felaktiga algoritmer åt. Ett fåtal representativa kalenderfall kontrollerar ihopkopplingen; dubblera inte alla datumtester.
- **Beroende:** M2–M3 och A02/A03.
- **Acceptans:** matrisens domänbeteenden är verifierade med fokuserade tester; pseudokoden kan följas i implementationen; A03:s godkända tolkning används konsekvent och 65→60-exemplet har korrekt redovisning. Inga UI-/I/O-beroenden eller nya regelservices.
- **Commitförslag:** `feat: calculate anchored charge windows and daily cap`.
- **Risk:** rätt total maskerar felaktiga perioder på grund av 60-kronorstaket. Assert även periodmaximum och summa före tak.

### M5 – användningsfall och valideringskontrakt, dag 5–6

- **Arbete/projekt:** Application och Application.Tests med `CalculateDailyToll`, `DailyTollRequest`, `DailyTollResponse`; registrera konkreta beroenden i Web.
- **Tester:** E01–E02, med verklig domänkalkylator. Valideringsdataset ger fältnära fel; lyckat flöde visar att hela redovisningen returneras utan DTO-kopia. Ingen upprepning av domänsviten och inga mocks för rena regler.
- **Beroende:** M4.
- **Acceptans:** ofullständiga förfrågningar ger stabila fältfel före domänanrop; giltig request ger domänens resultat direkt; tom lista och null skiljs åt. Application refererar endast Domain och har ett verkligt validerings-/anpassningsansvar.
- **Commitförslag:** `feat: expose daily calculation use case with validation`.
- **Risk:** Application blir ett extra lager utan ansvar. Håll kontrakt och validering här och undvik servicekedjor och ytterligare DTO-kopior.

### M6 – fungerande Blazor-MVP, dag 6–7

- **Arbete/projekt:** Web med `Calculator` och `CalculationResult`; extrahera `PassageEditor` bara om det förenklar sidan. Enkel styling och svensk formatering.
- **Tester:** U01–U04 manuellt mot matrisen. Dokumentera faktisk kontroll. Ett fokuserat bUnit-tillval endast om komponentstate visar sig vara en konkret risk och tid finns efter kärnan.
- **Beroende:** M5. Resultatkontraktet bör vara stabilt först.
- **Acceptans:** alla UI-funktioner i avsnitt 9 går att använda; avgiftsfria skäl, perioder och maxbelopp visas rätt; inaktuellt resultat är tydligt; inga skatteregler finns i komponenterna.
- **Commitförslag:** `feat: add Blazor passage entry and calculation breakdown`.
- **Risk:** visuell finputsning tränger undan testning. Frys styling när sidan är läsbar och funktionell.

### M7 – ren klon, dokumentation och seniorgranskning, dag 8

- **Arbete/projekt:** alla projekt, README och planens besluts-/begränsningsdelar. Granska referenser och diff, ta bort oanvänd mallkod och paket.
- **Tester:** Release-build, full testsvit, formateringskontroll, `dotnet publish` till tillfällig katalog och start/smoketest av publicerat resultat. Kör README:s instruktioner från ren klon och kontrollera verklig UI-interaktion separat.
- **Beroende:** M6.
- **Acceptans:** Definition of Done i avsnitt 14 uppfylld; CI visar att tester faktiskt har körts; inga kända fel i kärnreglerna.
- **Commitförslag:** `docs: document rules decisions and verified run instructions` samt en separat fokuserad fixcommit om granskningen hittar en bugg.
- **Risk:** dokumentationen beskriver planerade funktioner som färdiga. Skriv endast det som slutligen har implementerats och verifierats.

### M8 – buffert och endast motiverade förbättringar, dag 9–10

- **Arbete:** åtgärda konkreta granskningsfynd först. Välj högst någon liten förbättring: exempeldata, bättre tillgänglighet eller ett UI-regressionstest.
- **Tester:** kör om berörda kontroller och fulla obligatoriska kontroller efter sista kodändring.
- **Beroende:** M7 ska redan ge ett inlämningsbart resultat.
- **Acceptans:** ändringen har ett synligt syfte och försvårar inte start eller förklaring; annars avstå.
- **Commitförslag:** namnge det faktiska beteendet, exempelvis `test: cover invalidated results after input changes`.
- **Risk:** databas eller extra frontend blir ett nytt projekt. Lägg inte till SQL Server här enbart för att fylla återstående tid. Historik kräver nytt scopebeslut och eget komplett vertikalt steg med migration, UI och integrationstester.

**Om bara sju dagar finns:** kombinera M1/M2 och gör M7:s kontroller löpande samt vid slutet av dag 7. Ta bort M8, automatiserade UI-tillval och extra styling. Behåll tariff-, kalender-, period- och taktesterna samt den manuella genomgången.

**Stoppregel mot överarbete:** om M4 inte är korrekt och begriplig vid slutet av dag 5 går återstående tid till felrättning, enklast möjliga UI och dokumentation. Lägg inte till modeller eller teknik för att visa fler mönster. En identifierad bugg kan motivera ett nytt test; ett högre antal tester eller typer är inget eget mål. Om basfunktionerna och slutkontrollerna ändå inte ryms ska tidsrisken redovisas tidigt, inte döljas genom att sänka korrekthetskraven.

## 12. Git-, CI- och dokumentationsstrategi

### 12.1 Naturlig commithistorik

Milstolparnas commitförslag är logiska hållpunkter, inte ett krav på exakt en commit per dag. Dela gärna M4 i separata förändringar för gruppering respektive tak/förklaring om båda är begripliga och gröna. Samla beteende och dess tester i samma commit. En lokal röd-grön-cykel behöver inte publicera mellanläget med trasiga tester.

Initial import saknar av naturliga skäl ett byggbart projekt, eftersom originalet inte innehåller något sådant. Efter skelettsteget ska varje applikationscommit lämna lösningen byggbar och relevanta tester gröna. Bevara originalet så att förbättringarna kan granskas, men kompilera inte originalfilerna i den nya lösningen.

Använd kortlivade, begripliga grenar om det underlättar delgranskning. Komplicerad GitFlow, fabricerade tidsstämplar och en enda slutlig ”allt klart”-commit ger sämre insyn. Undvik slutlig squash som tar bort den utvecklingshistorik företaget uttryckligen vill följa. Commit/push och val av GitHub-repo hanteras vid den senare implementationen med användarens godkännande.

### 12.2 CI från tidigt skelett

Planera en workflow för push och pull request med läsbehörighet till innehåll, en Ubuntu-runner och en stabil .NET 10-SDK. Välj aktuella kompatibla versioner av [checkout](https://github.com/actions/checkout) och [setup-dotnet](https://github.com/actions/setup-dotnet) när filen skapas. Lägg inte in gissade action-SHA:n i planen.

Grundflödet är det vanliga restore/build/test-flödet i [GitHubs .NET-guide](https://docs.github.com/en/actions/tutorials/build-and-test-code/net):

```text
1. Check out repository.
2. Install SDK version specified by global.json.
3. dotnet restore TollFeeCalculator.slnx
4. dotnet build TollFeeCalculator.slnx --configuration Release --no-restore
5. dotnet test TollFeeCalculator.slnx --configuration Release --no-build
6. dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore
```

Kommandona är en plan för den kommande solutionen; de har inte körts mot något projekt här. Välj en konsekvent runner. En stabil xUnit v3-konfiguration med VSTest använder adapter och `Microsoft.NET.Test.Sdk`; om Microsoft.Testing.Platform väljs i stället ska dess paket och CLI-flaggor användas konsekvent. Kontrollera testantal och att ett avsiktligt fel verkligen ger icke-noll exitkod innan CI betraktas som fungerande. Växla inte runner mitt under provet utan ett problem som motiverar det.

CI ska misslyckas direkt när restore, build eller tester misslyckas. Ingen `continue-on-error` på obligatoriska steg. Publicera gärna testrapport som artifact även vid fel när vald runner har konfigurerats för det. Undvik cache i första versionen om den kräver extra lockfilskonfiguration; lägg till först när den ger mätbar nytta. Databas, Docker och produktionshemligheter behövs inte för MVP-jobbet.

Sätt gärna UTC som runner-miljö för att upptäcka dolda lokaltidsantaganden. En stor matris med flera OS och SDK-versioner behövs inte. Lokal Windows-verifiering plus ren Linux-CI ger tillräcklig variation för uppgiften.

### 12.3 README som hjälper granskaren

README bör vara en kort ingång, medan detaljerna finns i detta dokument:

1. Syfte och vad applikationen kan göra, med ett litet verifierat exempel.
2. Förutsättningar: exakt testad SDK, hur den installeras och hur appen startas.
3. Faktiskt verifierade kommandon för restore, build, test och run med projektsökväg.
4. Teknikval och ett kompakt beroendediagram.
5. Varför databas saknas och hur historik skulle kunna införas.
6. Antaganden: fordonskategorier, förankrad period med inkluderad 60-minutersgräns, nollavgiftspassage, svensk lokal tid och kalenderdefinition.
7. Begränsningar: en dag/ett fordon per beräkning, ingen beständighet och ingen historisk simulering av regeländringar.
8. Testernas inriktning, CI-status och vad som faktiskt verifierats manuellt.
9. Några få möjliga förbättringar, tydligt skilda från färdig funktionalitet.

Länka även till original→nytt-tabellen i avsnitt 2.5. Beskriv avsiktliga bugg-/kontraktsändringar separat från rena omstruktureringar. Skriv inte att originalbeteendet har reproducerats om evidensen fortfarande bara är statisk analys.

Om AI-verktyg används i implementationen bör arbetssättet beskrivas sakligt i proportion till användningen. Kandidaten ska kunna förklara, granska och motivera all inlämnad kod. Gör inte påståenden om självständigt skrivna delar eller verifierade resultat som inte stämmer.

## 13. Risker, antaganden och avgränsningar

### 13.1 Beslutslogg inför implementation

Teknikinriktningen och ingen databas i MVP behålls efter användarens granskning. Affärsantagandena, särskilt A01–A04, är däremot inte fastställda av ett företagsförtydligande eller ett godkännande av denna revision. Lås dem vid M0, gärna efter ett samlat förtydligande om möjligheten finns. Om företagets besked saknas ska användaren godkänna dokumenterade arbetsantaganden innan implementation; detta gör dem inte till verifierade företagskrav. Ingen implementation påbörjas genom denna dokumentrevision.

| ID | Lucka / beslut | Rekommenderat val | Påverkan vid ändring |
|---|---|---|---|
| A01 | Vilka fordon är undantagna? | De sex kategorierna från startkoden. | Enum, undantagsmängd, UI-val och fordonstester. |
| A02 | Förankrad/rullande period och exakt gräns? | Första ännu ogrupperade avgiftsbelagda passage som ankare med rekommenderat A03; exakt 60 minuter inkluderas. | Periodalgoritm, redovisning och P03/P05. |
| A03 | Startar eller ingår en 0-kronorspassage i en debiteringsperiod? | Nej enligt rekommenderad tolkning B: den visas separat och ändrar inte perioderna. Tolkning A inkluderar alla passager och är fortfarande en möjlig läsning av kravet. | P07: 05:50/06:10/06:55 ger 13 kr enligt B, 21 kr enligt A. Även periodkopplingar och algoritm behöver följa valt alternativ. |
| A04 | Vad betyder helgdag och dagen före? | Allmän svensk helgdag; nästa kalenderdag, inte nästa avgiftsfria dag. | Kalender och dess förklaringar/tester. |
| A05 | En eller flera dagar, och fordonsidentitet? | En dag och ett fordon per komplett beräkning; välj kategori, ingen fordonsregistrering. | Framtida flerdags-/register-use-case, inte nödvändigtvis kalkylatorn. |
| A06 | Beständig historik eller administrerbara regler? | Ingen databas i MVP enligt användarens bekräftade inriktning; fasta regler i domänen, ingen historikfunktion. | Infrastruktur, egna use cases och integrationstester först efter nytt scopebeslut. |
| A07 | Sekunder och tidszon? | Svensk lokal tid; halvöppna tariffintervall och ingen avrundning i domänen. | Gränstester och eventuellt framtida importadapter. |
| A08 | Dubbletter och tom lista? | Behåll dubblettrader; 0 för tom lista, valideringsfel för saknad lista eller tom rad. | Indatakontrakt, redovisning och testfall. |

De mest affärskritiska förtydligandena är A01–A04. Teknikvalen A05/A06 är främst användarens scopebeslut. Rekommendationen är inte att vänta med plandokumentet tills alla frågor besvarats; dokumentet visar precis vilka val som behöver bekräftas innan implementationen börjar.

### 13.2 Risker och åtgärder

| Risk | Åtgärd |
|---|---|
| Aktuella verkliga skatteregler blandas in. | Märk appen som kodprov och använd bara kravfilens belopp. |
| Enkla exempel passerar trots fel periodisering. | Testa rullande kedja, återställning av ankare, tidigare maximum och belopp före dagstak. |
| Kalendern testar bara 0 kr på söndagar. | Använd oberoende datum och deras vardagseffekter för att verifiera rörliga helgdagar. Exponera inte privata metoder enbart för tester. |
| Nya klasslager gör designen svår att försvara. | Behåll tre projekt, ett use case och tre tydliga regelansvar; inga interfaces utan extern gräns. |
| UI räknar om egna versioner av reglerna. | Domänresultatet innehåller all förklaring; komponenterna formaterar endast. |
| En grön pipeline kör inga tester eller fel testprojekt. | Verifiera upptäckt, antal och fel-exitkod tidigt. |
| Tid går åt till DB-/containerinstallation. | Ingen databas i MVP; separat beslut för historik. |
| Rätt beräkning misstolkas som ett beständigt skattebeslut. | Förklara fullständig indata per körning, avsaknad av fordonsregister och kodprovets begränsningar. |

### 13.3 Prioritering

**MVP – måste finnas**

- Korrekt tariff, fordon, kalender, perioder och dagstak enligt dokumenterade tolkningar.
- Konkreta gräns-, kalender- och regressionstester med xUnit.
- Tre tydliga produktionsprojekt och rena beroenden.
- Enkel fungerande Blazor-sida med validering och förklarade resultat.
- Startinstruktioner, ärlig beslutslogg, naturlig Git-historik och grön CI.

**Värdefulla förbättringar efter färdig MVP**

- Ett par fokuserade UI-regressionstester, exempeldata och bättre tillgänglighet.
- Host-smoketest om uppstart visar sig vara en återkommande risk.
- Fler kalenderfixturer, exempelvis ytterligare år med ovanlig påskplacering.
- Flerdagssammanställning om den efterfrågas och varje dag fortsätter beräknas separat.
- Beständig historik endast efter ett tydligt användningsfall och avsatt tid för hela lagringsflödet.

**Utanför scope**

Inloggning, administration av taxor, registreringsnummersökning, externa register, fakturering, betalning, realtidsinsamling, flera städer, generell regelmotor, historisk skattelagstiftning, mikroservicar, CQRS, händelsebuss, cachelager och produktionsdrift. Dessa funktioner behövs inte för att visa kvalitet i den aktuella uppgiften.

## 14. Definition of Done

Checklistan nedan bevarar planens ursprungliga acceptanskriterier. Aktuell punktvis status (Verifierad, Verifierad med begränsning, Återstår eller Inte tillämplig) med evidens finns i [M7-slutrapportens avsnitt 10](M7_FINAL_REVIEW.md#10-definition-of-done--planens-14). Rutorna nedan ska inte tolkas som slutlig verifieringsstatus.

Kodprovet kan lämnas in när följande är uppfyllt, inte enbart när sidan visar ett belopp:

- [ ] Samtliga sex originalfiler är bevarade och jämförbara. Planens valda tolkningar har noterats som beslut eller uttryckliga antaganden.
- [ ] F01–F13 är uppfyllda inom den överenskomna MVP-avgränsningen.
- [ ] Testfamiljerna T01–T03, V01–V02, K01–K06, P01–P10 och E01–E02 täcker de angivna regelriskerna och passerar. Dataset får dela testmetod där det är tydligt; det finns inget minimikrav på antal tester. Kvarvarande luckor är uttryckligen motiverade.
- [ ] Kalendern har kontrollerats mot oberoende datum för minst två olika påskår och testar både oktober- och novemberplacering för alla helgons dag.
- [ ] Alla kontroller gäller den slutliga koden. Restore, Release-build, tester och formateringskontroll är gröna i en ren CI-miljö, med verifierad testupptäckt.
- [ ] Det publicerade byggresultatet startar lokalt och U01–U04 har genomförts. En HTTP-sida som svarar räcker inte som verifiering av interaktiv funktion.
- [ ] Domain saknar referenser till Blazor, EF Core, SQL Server och andra lösningsprojekt. Application refererar bara Domain.
- [ ] Tariffen äger enbart tidsavgifter, kalendern datumregler och kalkylatorn fordonsundantag, perioder och dagstak. Application validerar användningsfallet och returnerar domänresultatet direkt.
- [ ] Inga skatteregler finns i `.razor`, inga oanvända paket/using, inga oavsiktliga globala tillstånd och inga omotiverade wrappers/interfaces.
- [ ] Indatafel och tom lista har tydligt skilda beteenden. Tekniska fel presenteras inte som 0 kr.
- [ ] Resultatets perioder, summor och takreduktion är konsekventa, och gammalt UI-resultat framstår inte som aktuellt efter en ändring.
- [ ] README fungerar från ren klon och anger testad SDK, start/testkommandon, tolkningar och kvarvarande begränsningar.
- [ ] Original→nytt-spårbarheten är begriplig i tabell och commithistorik. Dokumentationen skiljer statiska slutsatser om originalet från faktiskt körda tester i den nya lösningen.
- [ ] Git-historiken visar faktiska steg, och den överenskomna GitHub-leveransen är tillgänglig för granskaren efter användarens godkännande.
- [ ] Inga kända beloppsfel eller oförklarade röda tester återstår. Kandidaten kan förklara algoritmen, testvalen, beroendena och varför databasen valts bort.

Om historik uttryckligen lagts till utökas DoD med granskade migrations, verifierad SQL Server-start, riktiga databas-integrationstester, snapshotbevarande och dokumenterad anslutningskonfiguration. De punkterna ska inte påstås vara genomförda när lagringen fortfarande är en möjlig framtidsidé.

## 15. Slutlig arkitekturgranskning

Detta är en kritisk egen granskning av planen ur en senior .NET-utvecklares perspektiv, inte ett utlåtande från en separat granskare eller resultatet av en körd implementation.

| Möjlig invändning | Bedömning och justering i den slutliga planen |
|---|---|
| ”Tre eller fyra lager är mycket för en liten räknare.” | Invändningen är rimlig. En enda webbapp med ren kärna i en mapp hade också kunnat fungera. Tre produktionsprojekt motiveras av önskad och kompileringsstyrd separation; det tomma Infrastructure-projektet har tagits bort. |
| ”Application riskerar att bli en tom service.” | Det äger saknade/ogiltiga inmatningsvärden, fältnära fel och omvandling till domänens icke-nullbara kontrakt. E01/E02 verifierar detta, och domänresultatet returneras direkt. Ingen vidarebefordrande servicekedja eller DTO-graf införs. |
| ”Varför saknas SQL Server i ett backendkodprov?” | För att beständighet inte efterfrågas. Bedömbar backendkompetens visas här bättre av korrekt domän, kantfall, tester och tydliga gränser. En frivillig lagringsskiss gör beslutet begripligt utan att kräva oanvänd teknik. |
| ”Blazor ger anslutningsstate som ett formulär egentligen inte kräver.” | Korrekt. Interactive Server väljs för användarens C#-spår och smidiga formulär, men Razor Pages är ett godtagbart enklare reservval. Ingen klientapp, intern API eller avancerad statehantering läggs till. |
| ”Är 60-minutersregeln verkligen så här definierad?” | Nej, inte entydigt. Förankring, inkluderad gräns och A03 är separata antaganden. P03/P05/P07 visar skillnaderna. Revisionen rekommenderar avgiftsbelagda passager som periodunderlag, men redovisar även 21-kronorsalternativet. Detta är den viktigaste kvarvarande affärsosäkerheten. |
| ”Påskalgoritmen och egen helgdagskod kan bli fel.” | Kalendern hålls liten och separat. En dokumenterad computus, oberoende datumfixturer och vardagseffekter ger rimlig trygghet utan ett externt runtimeberoende eller test-API för privata hjälpare. |
| ”Många resultattyper kan bli modellöverarbete.” | Typgranskningen i 6.5 motiverar tre resultatnivåer: dag, passage och period. Tariffens rad är privat och ingen resultatinformation kopieras till Application-DTO. Inga fordonsentiteter, generiska wrappers eller mappningsservices behövs. |
| ”Kalkylatorn har fortfarande flera regler – är det ett SRP-brott?” | Den håller ihop en sammanhängande dagsberäkning. Tidsavgifter och datumregler har egna tydliga ansvar. Ett litet typat fordonsvillkor och beräkningens tak/längd motiverar inte egna services. Tariffen blir därför ingen generell regelbehållare. |
| ”Visar detta en förbättring av startkoden eller bara en ny app?” | Tabellen i 2.5 och M2–M4:s commits gör regelansvar och medvetna beteendeändringar spårbara. Originalfilerna bevaras; bakåtkompatibilitetslager för okända konsumenter byggs inte. |
| ”Är testsuiten för stor för ett kodprov?” | Duplicerade mittpunkts-/gränstester och upprepningar i Application har konsoliderats. Bedöm varje tests förmåga att upptäcka ett begripligt fel. Testantal och kodtäckningsprocent är inga leveransmål. Originalkoden har inte körts och inga reproduktionspåståenden görs. |
| ”Enhetstester bevisar inte att webben fungerar.” | Därför ingår faktisk interaktiv kontroll och ren start/publiceringskontroll. Ett par UI-tester är ett rimligt tillval; en API byggs inte för testverktygets skull. |
| ”Går det att ändra avgifter utan stor omskrivning?” | Ja: tariffdata ändras samlat med avsiktliga testuppdateringar. Ny kalenderregel ändrar kalendern. Nytt periodbeteende ändrar kalkylatorn. Ingen regelmotor eller framtida databas behövs för det. |
| ”Kan en kandidat förklara designen utan att gömma sig bakom mönsternamn?” | Det är ett acceptanskrav. Förklara med konkreta fall: 06:00/06:50/07:40, en vanlig fredag, 65→60 och varför inga fordon sparas. Om en klass inte går att motivera med sådant ansvar ska den tas bort. |

Slutlig bedömning: 7–10 dagar är en rimlig planeringsram under den angivna timbudgeten, med den lilla modellen, konsoliderade tester och enkel UI. Den är ingen garanti före faktisk implementation. Nya lagrings-, integrations- och administrationsfunktioner ligger utanför ramen. Periodtolkningen, kalendern och en korrekt redovisning prioriteras före mönster och teknikbredd.

### 15.1 Slutliga arkitekturbeslut i denna revision

- Onion/Clean med tre produktionsprojekt: Domain för regler, Application för validerat användningsfall och Web för Blazor-presentation/composition root. Beroendena pekar inåt.
- `TollTariff` äger tidsavgifter. `SwedishTollCalendar` äger datumregler. `TollCalculator` äger fordonsundantag, förankrad periodisering och dagstak med privata namngivna värden.
- `VehicleType` ersätter `Vehicle`/`Car`/`Motorbike`. Inga interfaces utan en faktisk gräns mot extern resurs.
- Ett request-/valideringskontrakt och domänens resultat används direkt. Dag, passage och period är tre redovisningsnivåer, inte tre lager av DTO.
- Rekommenderat men ännu ej fastställt A03: endast passager med positiv avgift bildar perioder. Avgiftsfria passager redovisas med skäl och utan periodnummer.
- Ingen databas, EF Core, mediator, generell regelmotor eller mocking-dependency i MVP. xUnit och tidig CI verifierar relevanta beteenden.

### 15.2 Kort checklista för första implementationssteget

Detta steg får påbörjas **efter användarens godkännande av den reviderade planen**, och avslutas med en egen genomgång innan M2.

- [ ] Bekräfta arbetsantagandena A01–A04, särskilt A03:s 13 kontra 21 kr, och anteckna vilket alternativ som används.
- [ ] Bevara originalets sex filer under `original/` utan ändringar och lägg den godkända planen under `docs/`. README visar status och pekar på spårbarheten i 2.5.
- [ ] Skapa solutionen med Domain, Application, Web samt två xUnit-testprojekt. Lägg till minimala bygg-/nullable-/stilinställningar och verifiera beroenderiktningen.
- [ ] Verifiera restore, Release-build och start av Blazor-mallen; lägg upp CI med samma grundkommandon. En initial körning utan affärstester markeras uttryckligen som just ett skelett.
- [ ] Granska skelettets diff och körinstruktioner före nästa milstolpe. Första riktiga domäntestet i M2 blir T02: 09:00 ska ge 8 kr. Därefter kommer gränsfamiljen och senare periodregressionerna P02–P04.

Ingen SQL-installation, lagerimplementation eller applikationslogik skapas i denna planrevision. Eventuella commits och push hanteras separat enligt den överenskomna godkännandeprocessen.
