# M5 – Application, validering och dependency injection

Datum: 2026-11-10. M0–M4 är granskade och godkända. M5 är genomförd och lokalt verifierad enligt utvecklingsplan version 2, och inväntar användarens granskning. **M6 har inte påbörjats.**

## Skapade och ändrade filer

| Fil | Ansvar eller ändring |
|---|---|
| `src/TollFee.Application/Calculations/DailyTollRequest.cs` | Ny, liten oföränderlig snapshot med nullable indata. |
| `src/TollFee.Application/Calculations/CalculateDailyToll.cs` | Nytt synkront användningsfall: fullständig validering, anpassning av giltig indata och ett domänanrop. |
| `src/TollFee.Application/Calculations/DailyTollResponse.cs` | Nytt svar med två ömsesidigt uteslutande tillstånd och skrivskyddade fel. |
| `tests/TollFee.Application.Tests/CalculateDailyTollTests.cs` | Ny, 16 fall för E01/E02 och request-snapshot. |
| `tests/TollFee.Application.Tests/DailyTollResponseTests.cs` | Ny, fem fall för identitet, giltiga svarstillstånd och felinkapsling. |
| `src/TollFee.Web/Program.cs` | Endast två using-direktiv och fyra konkreta DI-registreringar tillagda. |
| `.github/workflows/ci.yml` | Application-steget kräver nu minst ett test; kod-8-undantaget och dess gamla kommentarer borttagna. |
| `README.md` | Aktuell status, testkommandon, Application-kontrakt och DI-livstider. |
| `docs/IMPLEMENTATION_PLAN.md` | Endast aktuell status och nästa godkännandegräns uppdaterade. |
| `docs/WORKING_ASSUMPTIONS.md` | Aktuell auktoriserad omfattning uppdaterad till M5. |
| `docs/M5_VERIFICATION.md` | Denna rapport. |

Inga domänfiler, domäntester, projektfiler, paketversioner, bygginställningar eller webbkomponenter har ändrats. Inga nya produktionsprojekt, paket, interfaces, mappers, managers, repositoryklasser eller valideringsramverk tillkom.

## Request, användningsfall och validering

`DailyTollRequest` bevarar `DateOnly? Date`, `VehicleType? VehicleType` och `IReadOnlyList<TimeOnly?>? PassageTimes`. En befintlig lista kopieras och kapslas med `Array.AsReadOnly`. Datum och fordon är värdetyper och alla egenskaper är get-only. En saknad lista förblir null; tom lista och null-rader behålls som skilda tillstånd. Requesten innehåller inget Blazor-state och återanvänder befintliga domäntyper.

`CalculateDailyToll` får den konkreta, befintliga `TollCalculator` via constructor injection. `Execute(DailyTollRequest? request)` accepterar uttryckligen null och returnerar då ett fel under nyckeln `Request`. Null behandlas här som ogiltig förfrågan, inte som ett domänanrop eller ett lyckat nollresultat.

För en befintlig request valideras datum, fordonsvärde, listans existens och varje tidsrad. Alla relevanta fel samlas innan metoden returnerar; den stannar inte vid första fältfelet. Enumvalidering gäller även i juli. Radindex hämtas före någon sortering, så `PassageTimes[1]` betyder den ursprungliga andra raden.

| Fältnyckel | Betydelse och meddelande |
|---|---|
| `Request` | Saknad request: `Beräkningsunderlag saknas.` |
| `Date` | Saknat datum: `Ange datum.` |
| `VehicleType` | Saknad kategori: `Välj fordonstyp.`; odefinierad kategori: `Välj en giltig fordonstyp.` |
| `PassageTimes` | Saknad lista: `Passagelistan saknas.` |
| `PassageTimes[index]` | Ofullständig rad: `Ange tid för passagen.` Index är nollbaserat. |

En temporär `List<TimeOnly>` samlar värdena i ursprunglig ordning. Om något fel finns skickas den aldrig till domänen, även om delar av listan är giltiga. Först efter att felgrinden passerats packas de validerade nullable-värdena upp med `GetValueOrDefault` och hela tidslistan skickas till kalkylatorn. Det skapar inga standardvärden för saknade användarfält: en sådan request har redan returnerat fel. Den oföränderliga requesten hindrar att värden byts mellan kontroll och anrop.

En befintlig tom lista är giltig och ger domänens tomma nollresultat. Inga tariff-, kalender-, fordonsundantags-, period- eller takregler finns i Application. Ingen sortering eller beloppsberäkning görs där. Oförutsedda tekniska fel fångas inte och omvandlas inte till 0 kr.

## Svar och skydd mot mutation

`DailyTollResponse` är en förseglad klass med privat konstruktor och get-only-egenskaper:

- `Success(TollCalculation)` kräver ett verkligt resultat och skapar en tom skrivskyddad felsamling.
- `Invalid(IReadOnlyDictionary<string, string>)` kräver minst ett fel, avvisar tomma fältnycklar/meddelanden och kopierar dictionaryn med ordinal strängjämförelse före skrivskyddad exponering. Resultatet är null.
- `IsSuccess` härleds från `Calculation`; det finns ingen separat muterbar flagga. Normal publik användning kan inte skapa både resultat och fel, eller ett misslyckat svar utan fel.

Det ursprungliga `TollCalculation` lagras som samma referens. Domänresultatet och dess passage-/periodgraf kopieras inte. `Assert.Same` verifierar fabrikens identitetsbevarande; kodgranskningen verifierar att `Execute` skickar sin enda kalkylatorretur direkt till den fabriken. Ingen mock eller nytt interface har skapats för att observera anropet. Domänens redan verifierade oföränderlighet gäller fortsatt.

Felinkapslingen provas genom att ändra och tömma källdictionaryn samt försöka ändra den exponerade dictionaryn via `IDictionary`. Svaret behåller originalmeddelandet och mutationsförsöket ger `NotSupportedException`.

## DI och projektberoenden

`Program.cs` registrerar `TollTariff`, `SwedishTollCalendar`, `TollCalculator` och `CalculateDailyToll` med `AddSingleton`. Alla fyra saknar muterbart tillstånd mellan anrop. Tabeller och beroenden är skrivskyddade; request, fel, tidslistor och resultat skapas per anrop. Ingen singleton håller scoped-beroenden eller användar-/circuit-state. Valet undviker onödigt återskapande av identiska regelobjekt. Singleton kräver trådsäkerhet, i linje med [Microsofts DI-livstider](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/service-lifetimes).

En tillfällig kontroll utanför repot kompilerade den faktiska källtexten i `Program.cs` fram till och med `builder.Build()`, följd av kontrollkod. Registreringarna kopierades inte manuellt till en alternativ konfiguration. Kontrollkörningen i Development:

- Löste alla fyra registrerade typer utan fel.
- Verifierade med referensjämförelse att instanserna var samma över två olika DI-scopes.
- Anropade det lösta användningsfallet: giltig request gav 31 kr och inga fel; ogiltig request gav tre fältfel och inget resultat.
- Returnerade exitkod 0. Ingen webbserver eller ny UI-funktion startades av kontrollen.

Kontrollen är en tillfällig verifieringsharness under `work/`, inte ett levererat projekt, testpaket eller extra arkitekturlager. Den räknas inte som xUnit-testfall.

Projektfilerna granskades direkt och är oförändrade:

| Projekt | Projektreferenser |
|---|---|
| Domain | Inga. |
| Application | Domain. |
| Web | Application och Domain. |
| Domain.Tests | Domain. |
| Application.Tests | Application; Domain nås via den befintliga transitiva referensen. |

## Testfall och observerad Red–Green

Application använder riktiga `TollCalculator`, `TollTariff` och `SwedishTollCalendar`. Standarddatum är 2026-11-09. Tester följer AAA och engelska beteendenamn. Förväntningar hämtas från godkänd plan/krav; inga skatteförväntningar räknas med produktionskod.

| Grupp | Upptäckta Application-fall | Kontroll |
|---|---:|---|
| E01 | 10 | Null request; tre saknade obligatoriska fält; enum 999 på vanlig dag/i juli; null-tid ensam/i osorterad blandad lista; två kombinationer av samtidiga fel. Rätta nycklar/meddelanden och inget delresultat. |
| E02 | 5 | Huvudfallet 06:00/06:50/07:40 ger 31 kr, tre passager, två perioder och maximum 13/18. Korta fall för tom lista, enbart avgiftsfria tider, motorcykel och dagstak. |
| Request-snapshot | 1 | Källistan ändras till en null-rad efter skapandet. Requesten beräknas ändå från originalet och behåller radindex. |
| Response-kontrakt | 5 | Samma resultatreferens; avvisat null-resultat; avvisade null/tomma fel; skrivskyddad kopia av muterbar feldictionary. |
| **Application totalt** | **21** | **21 körda och godkända, 0 fel, 0 överhoppade.** |
| **Domain totalt** | **121** | **121 upptäckta, körda och godkända, 0 fel, 0 överhoppade. Oförändrade från M4.** |

Application har 16 användningsfallsfall i åtta metoder och fem svarskontraktsfall i fem metoder. Native MTP:s separata `--list-tests` rapporterade 21 Application-tester och 121 Domain-tester. Ett direkt solution-test körde dessutom **142/142** och returnerade exitkod 0.

| TDD-steg | Faktiskt rött utfall i Application | Grönt efter implementation |
|---|---|---|
| Giltigt huvudflöde mot kompilerbar stub | 1 fel av 1, exitkod 2; svaret var misslyckat. | 1 godkänt, exitkod 0. |
| Null request och saknade fält | 4 fel av 5, exitkod 2. | 5 godkända, exitkod 0. |
| Odefinierad enum | 2 fel av 7, exitkod 2; domänens programmeringsfel läckte innan applikationsvalideringen fanns. | 7 godkända, exitkod 0. |
| Ofullständiga tidsrader | 2 fel av 9, exitkod 2; saknade tider ersattes tidigare med nollvärden och gav lyckat svar. | 9 godkända, exitkod 0. |
| Request-snapshot | 1 fel av 12, exitkod 2; ändrad källista påverkade requesten. | 12 godkända, exitkod 0. |

De två sammanställningstesterna för samtidiga fel var direkt gröna mot den fullständiga valideringen (11 totalt). De fyra kompletterande giltiga fallen och fem fabrikstesterna var också direkt gröna (21 totalt). Ingen separat röd cykel påstås för dem. Formatteringen begärde därefter primärkonstruktor för den lilla requestklassen; detta åtgärdades och slutbygge, samtliga tester och formattering kontrollerades igen.

## CI utan nolltestundantag

Workflowen behåller samma SDK, runner och två separata teststeg. Båda kör nu:

```text
dotnet test --project tests/TollFee.Domain.Tests/TollFee.Domain.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
dotnet test --project tests/TollFee.Application.Tests/TollFee.Application.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
```

Application-stegets tidigare `--ignore-exit-code 8` är borttaget. Det finns inget globalt undantag, `continue-on-error` eller nytt testframework.

Två typer av negativa kontroller gjordes med dessa exakta projektsteg:

| Negativ kontroll | Domain | Application |
|---|---|---|
| Avsiktligt fel, efter lyckat bygge | En tillfälligt felaktig expected-avgift i ett befintligt tarifftest gav **3 fel av 121, exitkod 2**. Domänlogiken ändrades inte. | En tillfälligt förbikopplad felgrind i use caset gav **9 fel av 21, exitkod 2**. |
| Noll matchande tester med extra `--filter-class TollFee.Tests.NoMatchingTests` | **0 körda, exitkod 8**, minimum-policy avvisade körningen. | **0 körda, exitkod 8**, samma avvisning. |

Båda tillfälligt ändrade filers bytes återställdes i `finally`. Korrekt kod byggdes om och de ordinarie stegen gav 121/121 respektive 21/21 godkända. Ingen felversion ingår i commits. Shellkontrollerna jämförde de observerade felkoderna med förväntade värden; workflowens egna kommandon har inga sådana undantag.

## Slutverifiering, integritet och granskning

Miljö: Windows x64, .NET SDK **10.0.401**, oförändrade paketversioner från M4.

| Kontroll | Faktiskt slutresultat |
|---|---|
| Restore av hela solutionen | Godkänd, exitkod 0. |
| Release-build av alla fem projekt | **0 fel och 0 varningar**, exitkod 0. |
| Domain.Tests | 121 upptäckta, 121 körda, 121 godkända. |
| Application.Tests | 21 upptäckta, 21 körda, 21 godkända. |
| Direkt solution-test | 142 godkända, 0 fel/överhoppade, exitkod 0. |
| `dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info` | Godkänd, exitkod 0; inga ändringar krävs. |
| DI och projektberoenden | Registreringarna lösta och kontrollerade; beroenden följer Onion, inga projektfiler ändrade. |
| Paketkontroll inklusive transitiva beroenden | Inga kända sårbara paket rapporterades av de aktuella NuGet-källorna. Inga nya paket. |
| Originalintegritet | Alla sex filer exakt byteidentiska med respektive zip-post. Arkivets SHA-256 oförändrad. |
| Diff och avgränsning | Endast de elva inledningsvis listade filerna. Domain, dess 121 testfall och Web-komponenterna är oförändrade. Inga genererade filer eller hemligheter tillagda. |

Originalarkivets SHA-256 är `39A2788A4929BE6879BB557726E4426147B90DD2752C1151D06425EE932E1827`, enligt det oförändrade [integritetsmanifestet](ORIGINAL_INTEGRITY.md). Domänkod och domäntester jämfördes med M4-commit `1ac5dcc`. Originalet har inte kompilerats eller körts.

Roslyn MCP:s diagnostik- och antipatternverktyg rapporterade att workspace inte var initialiserat. Ingen lyckad MCP-analys påstås. Kompilator-/SDK-/xUnit-analysatorer, formattering, riktad textsökning och manuell granskning användes. GitHub Actions har **inte körts på GitHub** och Linux-körning påstås inte. DI-kontrollen innebär ingen verifiering av ett Blazor-formulär eller webbinteraktion.

Den kritiska egna granskningen kontrollerade särskilt:

- Application tillför fullständig inmatningsvalidering och anpassning från nullable fält till domänens kontrakt. Det är mer än ett vidarebefordrande metodanrop.
- Endast tre produktionstyper behövs. Request är indata-snapshot; response skiljer fel från resultat; use case samordnar detta. Ingen parallell resultatgraf, servicekedja eller extra abstraktion finns.
- Stabil nyckel per fält/rad passar framtida fältnära felvisning. Index försvinner inte genom sortering eller filtrering. Flera fel visas samtidigt och ofullständiga listor når aldrig kalkylatorn.
- Publika fabriker håller svarstillstånden åtskilda. Egna kopior och skrivskyddad exponering hindrar normal mutation. Domänresultatet behålls direkt.
- Singleton-klasserna håller inga request-/resultatfält mellan anrop och fångar inga scoped-tjänster. Domänen innehåller fortsatt alla skatteregler och Web endast den nödvändiga nya DI-konfigurationen.
- Testerna granskar observerbart beteende, felkontrakt och inkapsling. Fem giltiga applikationsfall räcker som kopplingskontroll; hela domänmatrisen upprepas inte och inga rena regler mockas.

Inga kvarvarande konkreta kodproblem identifierades i egen granskning. Det är inte ett utlåtande från en separat granskare. Inga arkitekturavvikelser eller nya domänregler behövdes. Den uttryckligt nullable `Execute`-parametern och `Request`-nyckeln dokumenterar hur saknat request-objekt hanteras inom användarens föreslagna kontrakt.

A01–A04 är fortsatt våra godkända arbetsantaganden, inte bekräftade förtydliganden från företaget. Blazor-formulär, parsning, fältnycklarnas UI-koppling och resultatvy återstår i M6. Det arbetet har inte påbörjats här.

## Lokala commits

1. `97e3e27 feat: expose daily calculation use case with validation` – Application, tester, DI och strikt CI.
2. `docs: record M5 application verification` – denna rapport, README, planstatus och arbetsantagandenas aktuella omfattning. Dokumentationshashen hämtas med `git log -1 --oneline -- docs/M5_VERIFICATION.md` och redovisas i leveransmeddelandet.

Inget har pushats eller publicerats. M6 kräver användarens nästa uttryckliga godkännande.
