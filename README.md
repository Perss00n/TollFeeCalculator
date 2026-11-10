# TollFeeCalculator

[![CI](https://github.com/Perss00n/TollFeeCalculator/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Perss00n/TollFeeCalculator/actions/workflows/ci.yml)

En webbapplikation som beräknar Göteborgs trängselskatt enligt [kodprovets krav](original/Krav.txt). Ange ett fordon, ett datum och dagens passagetider. Resultatet förklarar avgiftsfria passager, samdebitering i 60-minutersperioder och dagstaket på 60 kr.

Exempel: personbil den 9 november 2026, kl. 06:00, 06:50 och 07:40 ger **31 kr**: två perioder med maximum 13 respektive 18 kr. Appen är ett kodprov, ingen aktuell skattetjänst.

## Kör lokalt

Förutsättning: **.NET 10 SDK**. Lokalt testad version är **10.0.401** och GitHub CI har verifierats med **10.0.403** på Ubuntu; `global.json` tillåter stabila patchuppdateringar inom samma featureband. Ingen databas eller extern tjänst behövs.

Kör från repositoryroten:

```text
dotnet restore TollFeeCalculator.slnx
dotnet build TollFeeCalculator.slnx --configuration Release --no-restore
dotnet run --project src/TollFee.Web --configuration Release --no-build --launch-profile http
```

Öppna [http://127.0.0.1:5128](http://127.0.0.1:5128). Stoppa med Ctrl+C. Profilen använder Development och HTTP på loopback. Produktionskontrollen använder i stället publicerad Release-utmatning; detta är ingen driftsättningsguide.

## Tester och kodstil

Efter bygget ovan:

```text
dotnet test --solution TollFeeCalculator.slnx --configuration Release --no-build
dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info
```

De **142 xUnit-fallen** omfattar tariffgränser, kalender, förankrad periodisering, dagstak, oföränderliga resultat och Application-validering. CI kör testprojekten separat med krav på minst ett kört test:

```text
dotnet test --project tests/TollFee.Domain.Tests/TollFee.Domain.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
dotnet test --project tests/TollFee.Application.Tests/TollFee.Application.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1
```

Runnern är native Microsoft.Testing.Platform. Nullable, byggvarningar som fel och klammerparenteser aktiveras gemensamt. Formatteringssteget kontrollerar även oanvända using-direktiv.

## Arkitektur och val

.NET 10, C#, Blazor Web App med Interactive Server och xUnit.net v3. Tre produktionsprojekt ger kompileringsstyrda gränser enligt en liten Onion/Clean Architecture:

| Projekt | Ansvar | Projektreferenser |
|---|---|---|
| `src/TollFee.Domain` | Tariff, svensk kalender, fordon, periodisering, dagstak och resultat. | Inga |
| `src/TollFee.Application` | Validerar hela förfrågan och returnerar fältfel eller domänresultatet direkt. | Domain |
| `src/TollFee.Web` | Inmatning, presentation och DI. | Application, Domain |
| `tests/TollFee.Domain.Tests` | 121 fall för domänens kontrakt och regler. | Domain |
| `tests/TollFee.Application.Tests` | 21 fall för användningsfall och svarskontrakt. | Application |

`TollTariff` äger enbart tidsavgifter; `SwedishTollCalendar` datumregler; `TollCalculator` fordonsundantag, perioder och tak. `DateOnly`/`TimeOnly` uttrycker svenska lokala värden utan UTC-konvertering. Resultaten har get-only-egenskaper och egna skrivskyddade samlingar. Application bygger ingen parallell resultatgraf.

Konkreta tillståndslösa tjänster registreras som singleton; formulärstate tillhör varje Blazor-komponent. Inga interfaces behövs för rena regler. SQL Server, EF Core, repositories och Infrastructure saknar uppgift när ingen beständighet efterfrågas. En enklare app med mappar hade också varit möjlig; projektgränserna följer den valda arkitekturinriktningen.

## Antaganden och begränsningar

**A01–A04 är användarens godkända arbetsantaganden, inte bekräftade företagsförtydliganden:** originalets sex fordonsundantag; förankrade perioder inklusive exakt 60 minuter; endast positiva grundavgifter bildar perioder (A03-B); svenska allmänna helgdagar och kalenderdagen före. [Beslut och exempel](docs/WORKING_ASSUMPTIONS.md).

Varje beräkning gäller ett fordon och en dag. Alla dagens relevanta passager måste anges; separata körningar slås inte ihop. UI har minutprecision, domänen bevarar ticks. Kalendern använder samma moderna gregorianska regler för år 1–9999 och simulerar ingen historisk lagstiftning. Inga passager lagras. Omladdning eller förlorad circuit kan nollställa formuläret; Interactive Server kräver en anslutning och JavaScript.

Workflowen gör restore, Release-build, tester och formattering på Ubuntu med läsbehörighet. [GitHub CI har körts och passerat med 142 tester](https://github.com/Perss00n/TollFeeCalculator/actions/runs/42848294960). En separat avsiktlig felkontroll har verifierat att testfel gör workflowen röd. Ingen deployment ingår. [Publicering och verifiering](docs/GITHUB_PUBLICATION.md).

## Dokumentation och bilder

- [Utvecklingsplan v2 och original → nytt, §2.5](docs/IMPLEMENTATION_PLAN.md).
- [Originalens integritet](docs/ORIGINAL_INTEGRITY.md): alla sex originalfiler bevaras byteidentiskt. Originalkoden har analyserats statiskt, inte körts.
- [M7: slutgranskning, ren klon, Production och Definition of Done](docs/M7_FINAL_REVIEW.md).
- [Tekniskt studieunderlag inför granskningen](docs/TECHNICAL_REVIEW_GUIDE.md).
- [M6: interaktiva scenarier och bilder](docs/M6_VERIFICATION.md), [datorvy](docs/images/m6-desktop.jpg), [mobilvy](docs/images/m6-mobile.jpg).

M0–M7 är granskade och godkända. Källkoden finns i ett privat GitHub-repository med bevarad historik och verifierad Ubuntu-CI. Granskare behöver tilldelas åtkomst till repot. Äldre rapporter beskriver läget vid respektive milstolpe, inklusive M7:s lokala kontroll av publicerad Production-utmatning. Ingen applikation har driftsatts.

## AI-användning

Codex har använts för planering, kod och tester, kodgranskning, dokumentation och verktygsstödd lokal verifiering. Användaren har granskat och godkänt milstolpar stegvis. AI-granskningen är ingen oberoende mänsklig kvalitetsgaranti; kandidaten behöver själv förstå och kunna förklara lösningen och dess begränsningar.
