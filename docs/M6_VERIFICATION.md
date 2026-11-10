# M6 – fungerande Blazor-gränssnitt

Datum: 2026-11-10. M0–M5 är granskade och godkända. M6 är genomförd och lokalt verifierad enligt utvecklingsplan version 2, och inväntar användarens granskning. **M7 har inte påbörjats.**

## Funktionalitet och filer

Startsidan är nu en fungerande räknare för ett fordon och en dag. Den har svenska fordonsnamn, nullable fordonsval, datum, dynamiska tidsrader och fältnära fel. Resultatet visar total, datum/kategori, passage- och periodantal, belopp före tak, reduktion och takstatus. Alla passagebedömningar och perioder visas direkt från Domain.

| Fil | Ändring |
|---|---|
| `src/TollFee.Web/Components/Pages/Home.razor` | Ersatt platshållaren med formulärstate, tidsrader, strikt parsning, Application-anrop och återkoppling. Ensam ägare till `/`. |
| `src/TollFee.Web/Components/Calculations/CalculationResult.razor` | Ny ren resultatpresentation med sammanfattning, passage-/periodtabeller och svenska avgiftsfria orsaker. |
| `src/TollFee.Web/Components/Calculations/VehicleLabels.cs` | Ny liten statisk namnöversättning, gemensam för dropdown och resultat. Ingen registrerad presentationsservice. |
| `src/TollFee.Web/Components/Layout/MainLayout.razor` | Sidhuvud, sidfot, hopplänk, standard-`ErrorBoundary` med generisk feltext och tillgänglig stängningsknapp för befintligt fel-UI. |
| `src/TollFee.Web/Components/Layout/MainLayout.razor.css` | Mindre anpassning av det befintliga felmeddelandets färg och knapp. |
| `src/TollFee.Web/wwwroot/app.css` | Sammanhängande responsiv design, fokus/hover, fältfel, sammanfattning och rullbara tabeller. |
| `docs/images/m6-desktop.jpg` | Faktisk Chrome-bild av scenario C vid 1440 px bredd. |
| `docs/images/m6-mobile.jpg` | Faktisk Chrome-bild av samma scenario vid 390 px emulerad bredd. |
| `README.md` | Status, användning, verifieringsbilder och begränsningar. |
| `docs/IMPLEMENTATION_PLAN.md` | Endast aktuell status och nästa godkännandegräns uppdaterade. |
| `docs/WORKING_ASSUMPTIONS.md` | Aktuell auktoriserad omfattning uppdaterad till M6. A01–A04 är oförändrade. |
| `docs/M6_VERIFICATION.md` | Denna rapport. |

Inga paket, testprojekt, UI-bibliotek, JavaScript-bibliotek eller externa typsnitt tillkom. Domain, Application, deras 142 testfall, projektfiler, DI, startkonfiguration och CI är oförändrade från M5-commit `b397173`.

## Komponentansvar, state och validering

`Home` behölls för att undvika ett onödigt namnbyte och en andra rot-route. Komponenten äger datumtext, `VehicleType?`, en lista av privata UI-rader samt aktuellt domänresultat och fältfel. `PassageEditor` och code-behind behövdes inte; state och dess få händelser hålls samlade.

Varje tidsrad har ett oföränderligt `Guid`, rå tidsinmatning och sin `ElementReference`. Raden har `@key="row.Id"`; index används enbart för visningsnummer och Application-nyckeln `PassageTimes[index]`. Callbacken arbetar med radobjektet, inte en föränderlig loopvariabel. Nya rader får fokus efter rendering. Efter borttagning flyttas fokus till en kvarvarande rad eller till Lägg till-knappen.

Datum parsas exakt som `yyyy-MM-dd` med invariant kultur till `DateOnly?`. Tider har native `type="time"`, minutsteget 60 sekunder och strikt nullable-parsning. Ingen UTC-konvertering, systemklocka eller avrundning införs. En tom/ofullständig tid blir null. Ett verkligt inmatat midnattsvärde kan däremot representera `00:00`.

Vid beräkning skapas en enda `DailyTollRequest` från aktuella fält och rader. `CalculateDailyToll.Execute` anropas via befintlig DI. `DailyTollResponse.Errors` visas vid fälten med stabila nycklar, `aria-invalid` och koppling via `aria-describedby`. En `role="alert"`-sammanfattning ber användaren rätta fälten. `novalidate` hindrar en parallell uppsättning webbläsarmeddelanden från att blockera Application-valideringen.

Alla datum-/tidsändringar använder `oninput`; fordonsvalet använder `onchange`. Samma `ClearFeedback` körs vid dessa händelser samt vid tillägg, borttagning och innan nytt beräkningsförsök. Både gammalt resultat och gamla fältfel försvinner. Kvarvarande fel beräknas på nytt vid nästa Beräkna. Inga asynkrona beräkningssvar kan skriva över nyare state eftersom användningsfallet är synkront. Användarstate ligger enbart i komponenten.

`CalculationResult` tar emot befintligt `TollCalculation`. Belopp, periodgränser, maximum, takreduktion och takstatus läses direkt; inga skatteregler räknas om. En passage inom en period benämns samdebiterad, inte avgiftsfri. Slutgränsen märks som inkluderad tidsgräns och skiljs uttryckligen från sista registrerade passage. Förklaringen av A03-B anger att detta är vårt arbetsantagande, inte ett bekräftat företagsförtydligande.

`ErrorBoundary`, Blazors befintliga generiska fel-UI, serverloggning, återanslutningsmodal och antiforgery behålls/används. Tekniska fel ersätts inte med lyckat 0 kr. Råa undantagsmeddelanden eller `MarkupString` renderas inte. Egen granskning ändrade felvyns omladdningslänk till `target="_top"` för en full sidladdning som återställer felstate; [Blazors router fångar länkar utan target eller med `_self`](https://github.com/dotnet/aspnetcore/blob/v10.0.0/src/Components/Web.JS/src/Services/NavigationUtils.ts#L111-L115). Denna återhämtning är kodgranskad, men ingen separat teknisk felinjektion mot boundaryn har gjorts.

## Faktiskt upptäckt och korrigerat UI-fel

Det första interaktiva försöket med scenario A gav felaktigt tre meddelanden om saknade tider trots synliga minutvärden. Detta upptäcktes i Chrome, inte genom HTTP-status eller enhetsbygge.

Orsaken är att [Blazors input-händelser normaliserar `HH:mm` till `HH:mm:00`](https://github.com/dotnet/aspnetcore/blob/v10.0.0/src/Components/Web.JS/src/Rendering/Events/EventTypes.ts#L317-L327). Den första parsern accepterade endast `HH:mm`. Web-adaptern accepterar nu båda representationerna med exakta format `HH:mm` och `HH:mm':00'`. Den andra formen tillåter just de tillagda nollsekunderna; ofullständiga eller andra sekundvärden ersätts inte med ett avrundat minutvärde.

Efter korrigering och ombyggnad kördes scenario A igen och gav **31 kr**, tre passager och två perioder med maximum **13/18**. Även tangentbordsinmatad `06:00` och flera avgiftsgränser fungerade därefter. Ofullständigt tangentbordsinmatat klockslag gav fortfarande ett fältfel och inget resultat. Ingen ändring behövdes i Domain eller Application. Detta är en observerad före-/efterkontroll i UI; ingen ny automatiserad xUnit-cykel påstås.

## Verklig webbläsarverifiering U01–U04

Miljö: Google Chrome på Windows, lokal .NET 10 Release-build i Development och Interactive Server över loopback. Webbläsarverktyget användes för riktiga formulärhändelser, knapptryckningar, tangentbord, DOM-avläsning och visuella skärmbilder. Ingen C#-metod eller dold komponentstate anropades direkt från webbläsartesterna.

| Kontroll | Faktiskt observerat |
|---|---|
| U01: initialt fordonsval | Välj fordonstyp är markerat; vanlig bil väljs inte automatiskt. Alla sju svenska kategorinamn finns. |
| U01: lägga till/redigera | Flera rader skapades och fylldes; ny rad fick fokus. Ändring gav nytt korrekt resultat efter beräkning. |
| U01: första/mellan/sista rad | Var och en togs bort. Kvarvarande DOM-id och tidsvärden jämfördes före/efter och behölls. Efter borttagning återstod 07:01/09:03, vilket gav 26 kr. |
| U01: fordonsbyte | Motorcykel och personbil valdes och beräknades. Ändringen rensade föregående resultat. |
| U01/U04: tangentbord | Enter på Lägg till skapade/fokuserade rad; timmar och minuter skrevs med tangenter. Tab nådde Ta bort, Lägg till och Beräkna med synligt fokus; Enter beräknade 06:00 till 8 kr. |
| U02 A | 2026-11-09, personbil, 06:00/06:50/07:40: **31 kr**, tre passager, två perioder, maximum 13/18, slutgränser 07:00/08:40. |
| U02 B | 05:50/06:10/06:55: **13 kr**. 05:50 fick Utanför avgiftsbelagd tid, 0 kr och streck som period. Perioden var 06:10–07:10. |
| U02 C | 06:00/07:01/08:02/09:03/15:30: **65 kr före tak, 60 efter, 5 i reduktion**. Debiteringar 8/18/13/8/13. |
| U02: exakt tak | Sista tiden ändrades till 17:00: **60 före/efter, 0 reduktion**, och uppnått tak visades. |
| U02 D: fordon | Motorcykel på vanlig vardag gav **0 kr**, inga perioder och Avgiftsbefriat fordon. |
| U02 D: kalender | Personbil på 2026-07-08, 11-14, 04-03 och 06-05 gav **0 kr** med Juli, Helg, Allmän helgdag respektive Dagen före allmän helgdag som svenska förklaringar. |
| U03: flera fel | Saknat fordon, datum och tid gav samtidigt tre fältnära meddelanden samt sammanfattning. Inget gammalt resultat visades. |
| U03: rättning och borttagen felrad | Fältredigering rensade fel. En tom mellanrad fick fel; efter borttagning var felet och sammanfattningen borta och övriga värden låg kvar. |
| U03: tom lista | Alla rader togs bort: **0 kr, 0 passager, 0 perioder**, med Inga passager angivna. |
| U03: inaktuellt resultat | Ändring av tid, datum, fordon samt tillägg/borttagning tog omedelbart bort resultatregionen. Ett efterföljande ogiltigt försök lämnade inget tidigare belopp kvar. |
| U03/U04: partiell tid | Endast timmar skrevs med tangentbord. Native-fältets värde var tomt/`badInput`; beräkning gav Ange tid för passagen och inget resultat. Rättning rensade felet. |
| U04: avgiftsgränser | En passage på samma vardag gav 05:59→0, 06:00→8, 06:29→8, 06:30→13, 09:00→8, 18:29→8 och 18:30→0 kr. |
| U04: lokal kalender/tid | Inmatat datum förblev 2026-11-09; tidsfält och resultat återgav angivna klockslag. Ingen datumförskjutning observerades. |
| U04: responsivitet | **1440, 768, 390 och 320 px** granskades. Mobil/surfplatta fick en kolumn. Dokumentets scrollbredd höll sig inom klientbredden; breda tabeller rullade i egna regioner. |
| U04: etiketter/tabeller/fokus | Alla input/select hade etiketter. Tabellen hade captions och kolumnrubriker med `scope="col"`. Tabellregion fick synlig fokusram och pil höger ändrade dess scrollposition. Fel visades som text och färg. |

Tre textkontraster kontrollerades från webbläsarens beräknade färger vid kontrolltillfället: hjälptext mot formulärkort **5,81:1**, primärknappens text **9,82:1**, och resultatsammanfattningens kontext **9,07:1**. Detta är stickprov, inte en fullständig WCAG-granskning.

[Datorbild, scenario C](images/m6-desktop.jpg) · [Mobilbild, samma scenario](images/m6-mobile.jpg)

### Begränsningar och teststart

- Skärmbredderna är Chrome-emulering på Windows, inte fysiska mobiler eller surfplattor. Safari/Firefox, skärmläsare och en host med annan lokal tidszon är inte verifierade.
- Befintliga domäntester täcker högre tidsupplösning. UI-verifieringen gäller minutprecision. Inga nya UI-paket eller duplicerade regeltester tillkom.
- Första teststarten använde Production mot opublicerat källträd. SDK:ns statiska webbresurser var då inte aktiverade; CSS/Blazor laddades inte korrekt och servern rapporterade saknade filer. Starten ändrades till Development enligt README:s lokala profil. Ingen produktionskonfiguration ändrades för att dölja detta. Publicerad utmatning verifieras i M7.
- När servern avsiktligt stoppades för parserkorrigering rapporterade den gamla fliken SignalR-förhandlingsfel. Efter omstart och full omladdning genomfördes de lyckade interaktiva fallen ovan. De gamla anslutningsfelen räknas inte som lyckade UI-kontroller.

Den slutliga teststarten använde en separat port för att undvika kollision med normalprofilen:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/TollFee.Web --configuration Release --no-build --no-launch-profile --urls http://127.0.0.1:5286
```

Fliken stängdes, tillfälligt viewport-override återställdes och servern stoppades efter verifieringen. En kontroll av port 5286 visade **ingen lyssnande process**.

## Slutkontroller

| Kontroll | Faktiskt resultat |
|---|---|
| Restore av hela solutionen | Godkänd, exitkod 0. |
| Slutlig Release-build av fem projekt | Godkänd, **0 fel och 0 varningar**, exitkod 0. |
| Domain.Tests, strikt steg | **121 körda/godkända, 0 fel, 0 överhoppade**, exitkod 0. |
| Application.Tests, strikt steg | **21 körda/godkända, 0 fel, 0 överhoppade**, exitkod 0. |
| Formatteringskontroll, `--verify-no-changes --no-restore --severity info` | Godkänd, exitkod 0. |
| Projektberoenden | Domain→inga, Application→Domain, Web→Application/Domain. Testprojekten behåller sina referenser. Alla projektfiler oförändrade. |
| Paketkontroll inklusive transitiva beroenden | Inga kända sårbara paket rapporterades av aktuella NuGet-källor; inga paket ändrade eller tillagda. |
| Originalintegritet | Alla sex filer exakt byteidentiska med motsvarande zip-post; zip-arkivets SHA-256 oförändrad. |
| Scope och Git-diff | Endast de tolv listade filerna. Inga byggartefakter eller hemligheter tillagda. De två JPEG-filerna är avsiktliga dokumentationsbilder. |
| Webbstart och U01–U04 | Verklig Interactive Server-session verifierad enligt tabellen, inte bara HTTP 200. Testservern är avstängd. |

Miljö: Windows x64 och .NET SDK **10.0.401**. Originalarkivets SHA-256 är fortsatt `39A2788A4929BE6879BB557726E4426147B90DD2752C1151D06425EE932E1827`, enligt [integritetsmanifestet](ORIGINAL_INTEGRITY.md). Originalet har inte körts.

CI-konfigurationen är oförändrad från M5. Både Domain och Application använder separata `dotnet test --project ... --configuration Release --no-build --minimum-expected-tests 1` utan ignorerade felkoder. Båda stegen kördes och passerade. M5:s observerade fel-/nolltestkontroller finns kvar som evidens; ingen ny felinjektion gjordes i M6 när workflow, runner och testkällor är oförändrade. GitHub Actions har **inte körts på GitHub** och Linux-körning påstås inte.

Roslyn MCP svarade åter att dess workspace inte var initialiserat. Ingen lyckad MCP-analys påstås. Kompilator-/SDK-/xUnit-analysatorer, formattering, kod-/diffgranskning och verklig webbläsarverifiering användes.

## Kritisk egen granskning och avvikelser

- Formuläret har en tydlig stateägare, nullable fordonsval och en lokal privat radtyp. `@key` och objektbaserade callbacks förhindrar att indexförskjutning flyttar fel värden. De konkreta borttagningsfallen verifierades i browsern.
- En enda väg bygger requesten och anropar Application. Parsing är anpassning av native HTML-värden, inte skatteberäkning. Application är fortsatt ensam fältvalidator; Domain äger alla regler.
- Inaktuella resultat/fel rensas av samma metod i alla ändringsvägar och före varje beräkningsförsök. Ingen global statecontainer eller ny tjänst införs.
- Resultatkomponenten räknar inte om perioder eller belopp. Takstatus läses direkt, inklusive exakt 60. Samdebitering och avgiftsfrihet hålls isär.
- Två funktionella komponenter räcker. Den statiska namnöversättningen återanvänds i båda, utan hierarki eller DI-registrering. Ingen komplett formulär-ViewModel eller parallell resultatgraf behövs.
- Native etiketter, knapptext, feltext, ARIA-kopplingar, fokus och tabellrubriker stödjer tillgängligheten. Layout och kontrast har verifierats inom de uttryckliga begränsningarna ovan.
- Den faktiska parserbristen åtgärdades före leverans och verifierades genom omkörda UI-scenarier. Inga kvarvarande konkreta kodproblem identifierades i egen granskning. Detta är inte en separat oberoende granskares utlåtande.

Inga arkitekturavvikelser eller ändringar av domän-/applikationskontrakten behövdes. `Home` behålls enligt användarens tillåtna alternativ; någon extra editor-komponent behövdes inte. A01–A04 är fortsatt våra arbetsantaganden, inte bekräftade företagsförtydliganden. M7:s rena klon och publiceringskontroll återstår.

## Lokala commits

1. `b8fd7af feat: add Blazor calculator and passage breakdown` – gränssnitt, presentation, styling och två faktiska verifieringsbilder.
2. `ba41ccc fix: fully reload the calculator from the error view` – säkerställ full navigation vid återhämtning från komponentfel.
3. `docs: record M6 browser verification` – denna rapport, README, planstatus och arbetsantagandenas aktuella omfattning. Dokumentationshashen hämtas med `git log -1 --oneline -- docs/M6_VERIFICATION.md` och redovisas i leveransmeddelandet.

Inget har pushats eller publicerats. Arbetet avslutas efter M6. M7 kräver användarens nästa uttryckliga godkännande.
