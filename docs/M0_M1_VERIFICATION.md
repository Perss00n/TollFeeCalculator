# Verifiering av M0 och M1

Dokumenterat 2026-11-10. Omfattning: originalmaterial, godkänd plan, projektskelett och lokal webbstart. **M2 är inte påbörjad.**

## Skapat

- Alla sex originalfiler i `original/`, bevarade som bytes med SHA-256-manifest och skydd mot Gits radslutskonvertering.
- Godkänd plan version 2 på `docs/IMPLEMENTATION_PLAN.md` och separat beslut om våra arbetsantaganden A01–A04. Dessa har inte bekräftats av företaget.
- .NET 10-solution med Domain, Application, Blazor Web och två xUnit-testprojekt. Inga platshållarklasser eller testfall.
- Central pakethantering med en direkt paketversion: `xunit.v3.mtp-v2` 4.0.3, tillhörande xUnit.net v3-familjen. Inga mocking-, databas- eller UI-testpaket.
- Gemensamt target framework, nullable, byggvarningar som fel samt en liten `.editorconfig`.
- Svensk startsida samt mallens fel-/404-/återanslutningsstöd. Ingen beräkningslogik eller inmatningsfunktion.
- GitHub Actions för restore, build, test och formatteringskontroll. Ingen publicering eller deployment.

## Faktiska beroenden

Kontrollerat både i projektfilerna och genom utvärderade MSBuild-egenskaper/projektreferenser:

| Projekt | Direkta projektreferenser |
|---|---|
| `TollFee.Domain` | Inga |
| `TollFee.Application` | Domain |
| `TollFee.Web` | Application, Domain |
| `TollFee.Domain.Tests` | Domain |
| `TollFee.Application.Tests` | Application; Domain är transitivt tillgängligt |

Samtliga projekt har utvärderat `TargetFramework=net10.0`, `Nullable=enable` och `TreatWarningsAsErrors=true`. Varken Domain eller Application har externa paketberoenden. Originalfilerna ingår inte i något kompilerat projekt.

## Lokala kontroller

Miljö: Windows x64, .NET SDK 10.0.401 och ASP.NET Core-runtime 10.0.12. GitHubs Ubuntu-miljö är ännu inte verifierad.

| Kontroll | Faktiskt observerat resultat |
|---|---|
| `dotnet restore TollFeeCalculator.slnx` | Lyckades, exitkod 0. |
| `dotnet build TollFeeCalculator.slnx --configuration Release --no-restore` | Lyckades, 0 varningar, 0 fel. |
| `dotnet test TollFeeCalculator.slnx --configuration Release --no-build` | Båda testmodulerna kördes, 0 tester hittades, exitkod 8. Detta är det förväntade tomma M1-läget, inte en godkänd affärstestsuite. |
| Samma testkommando med `--ignore-exit-code 8` | Exitkod 0, fortfarande 0 tester. Endast nolltester-koden undantas tillfälligt i M1. |
| `dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info` | Lyckades utan begärda ändringar. |
| Webbstart med README:s kommando | Startade på `http://127.0.0.1:5128` i Development. Stoppad efter kontrollen. |
| HTTP och statiska resurser | Startsida 200, rätt svensk titel/rubrik och byggstatus. CSS och Blazor-skript gav 200. Okänd adress gav 404. |
| Blazor-anslutning | SignalR-negotiation fungerade, och webbläsarens logg bekräftade ansluten WebSocket. Inga varningar/fel observerades i webbläsarkonsolen vid kontrollen. |
| Visuell kontroll | Startsidan öppnad i den inbyggda webbläsaren och kontrollerad. Ingen formulärinteraktion finns ännu att verifiera. |
| Originalintegritet | Sex av sex filer matchar zip-posterna och de Git-lagrade filernas bytes. Se manifestet i `ORIGINAL_INTEGRITY.md`. |

Restore, Release-build, M1-testkommandot och formatteringskontrollen har också körts från en separat utcheckning av det staged innehållet utan befintliga `bin`/`obj`-mappar. Samtliga steg lyckades; bygget hade 0 varningar och 0 fel och testkörningen innehöll fortfarande 0 tester. Den gemensamma NuGet-cachen återanvändes. Detta är en lokal Windows-verifiering av en ren kodutcheckning, inte en körning på GitHub eller Linux.

## Tekniska anpassningar

1. **Test-runner:** det första försöket med VSTest stoppades av den aktuella xUnit/MTP-konfigurationen på .NET 10. Slutligt val är native Microsoft.Testing.Platform i `global.json` och ett explicit xUnit MTP v2-paket. VSTest-adapter och `Microsoft.NET.Test.Sdk` behövs därför inte. Det ryms i planens tillåtna runneralternativ. Se [xUnits MTP-dokumentation](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform).
2. **Tomma testprojekt:** MTP ger exitkod 8 när inga tester körs. Workflow och README har ett synligt undantag endast för denna kod under M1. Det tas bort för varje projekt när verkliga tester införs; ännu tomma projekt körs då separat. Ingen `continue-on-error`, generell felkodsmaskering eller tomt låtsastest används. Se [Microsofts CLI-dokumentation](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-mtp).
3. **Oanvända using:** `IDE0005` som byggvarning orsakade `EnableGenerateDocumentationFile` i det första bygget. I stället används suggestion-nivå i editorn och en obligatorisk formatteringskontroll med `--severity info`. Det kräver varken genererad XML-dokumentation eller undertryckning av dokumentationsvarningar. `IDE0011` för klammerparenteser förblir byggvarning och byggvarningar behandlas som fel. Se [formatteringskommandot](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-format).
4. **Lokal start:** HTTP på loopback valdes för att verifieringen inte ska kräva att utvecklingscertifikat installeras eller betros. HTTPS och produktionsdrift ingår inte i detta skelettsteg.

## Begränsningar och nästa granskningsgräns

Ingen avgiftsregel har implementerats eller verifierats genom tester. Originalkoden har inte körts. GitHub Actions-filen är lokalt granskad och dess kommandon har körts lokalt; någon fjärrkörning på GitHub har inte skett. Projektet har inget remote och inget är pushat.

Nästa steg efter användarens instruktion är M2, där T02 först ska verifiera att 09:00 ger 8 kr. Då ska Domain.Tests få strikt testkörning utan nolltester-undantaget. Detta steg påbörjas inte som del av M0/M1.
