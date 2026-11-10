# M7 – slutgranskning och leveransberedskap

Datum: 2026-11-10. M0–M6 är granskade och godkända av användaren. M7:s kodgranskning och lokala verifiering är genomförda med begränsningarna nedan. Användarens slutgranskning, GitHub-publicering och första GitHub CI-körning återstår. **Inget har pushats, driftsatts eller lämnats in.**

## 1. Sammanfattning och bedömning

Lösningen är tekniskt redo för användarens slutgranskning och ett separat publiceringsbeslut. Inga kända beloppsfel, röda ordinarie tester, Critical- eller High-fynd återstår. En Medium-brist i Blazors prerendering har rättats. Domain, Application, samtliga 142 tester, projekt-/paketfiler och CI är oförändrade från M6.

En ny lokal klon av commit **36625a2c3554298467703edd476172c41c41aa36** byggdes och testades utan befintliga byggartefakter. Restore, Release-build, 121 Domain-fall, 21 Application-fall, solution-test, formattering, paket-/beroendekontroll och publish gav exitkod 0. Bygget hade 0 varningar och 0 fel. Publicerad utmatning kördes i Production med riktig Chrome-interaktion och fungerande WebSocket.

Granskningen utfördes på nytt av samma Codex-agent som medverkat i implementationen. Den är inte ett oberoende mänskligt utlåtande eller en annan granskares godkännande. Kandidatens egen förståelse och företagets seniorgranskning ersätts inte av rapporten.

Git-författaridentitet behöver beaktas inför delning. Tillfälliga kataloger ligger kvar eftersom automatisk godkännandegranskning blockerade raderingen; samtliga testservrar är stoppade. Dessa begränsningar innebär att M7 inte betecknas som en villkorslöst klar extern leverans.

## 2. Underlag och metod

Originalets sex filer, hela plan v2, arbetsantaganden, M0/M1–M6-rapporter, README, all produktionskod inklusive Razor/CSS/återanslutnings-JavaScript, alla tester, projekt-/bygginställningar, workflow och Git-historiken granskades.

`original/Krav.txt` styr belopp och uttryckliga regler. Blazor, Onion, valideringskontrakt och passageförklaringar följer användarens godkända lösning, inte explicita företagskrav. A01–A04 är arbetsantaganden, inte företagsförtydliganden. **Originalkoden har analyserats statiskt, inte kompilerats eller körts.**

Roslyn MCP:s diagnostik, antipattern-, projektgraf- och cykelverktyg svarade `NotStarted / Workspace has not been initialized`. Ingen lyckad MCP-analys påstås. SDK-/kompilator-/xUnit-analyser, formattering, utvärderade MSBuild-referenser, textsökning och manuell läsning användes i stället.

## 3. Klassificerade fynd

| ID | Prioritet / plats | Problem och konsekvens | Evidens | Åtgärd/status |
|---|---|---|---|---|
| R01 | **Medium**, [Home.razor](../src/TollFee.Web/Components/Pages/Home.razor), formuläret rad 23–84 | Aktiva kontroller i prerenderad HTML trots att C#-händelser ännu inte kan hanteras. Tidig inmatning/klick kan sakna verkan eller behöva göras om när interaktiviteten tar över. | **Verifierad markupbrist:** HTTP mot M6-bygget visade aktiva kontroller. Förlust av ett visst inmatat värde har inte reproducerats och anges som risk. | **Rättad i cbc9aae:** RendererInfo.IsInteractive styr disabled på fordon, datum, passage-fieldset och submit. Initial anslutningstext. Publicerad HTML/browser-DOM visade spärrade kontroller, som sedan aktiverades och fungerade. |
| R02 | **Low**, [README](../README.md), tidigare status och arkitekturtext | M6 beskrevs fortfarande som väntande. Lång utvecklingshistorik gjorde ingången svårare att överblicka. | **Verifierat dokumentations-/underhållsproblem** mot M7-instruktionen. | **Rättat:** kortare ingång, körkommandon, ansvar/beroenden, antaganden och AI-redovisning. Historiken finns i milstolpsrapporterna. |
| R03 | **Low**, Git-författarmetadata i historiken | Konfigurerat personnamn och personlig e-postadress blir tillgängliga för repositoryts läsare vid framtida delning. | **Verifierad metadata**, ingen upptäckt kodhemlighet. Själva adressen återges inte här. | **Kvar inför publiceringsbeslutet.** Historiken/identiteten har inte ändrats. Önskad noreply-identitet för äldre commits kräver ett separat godkänt historikingrepp. |

Inga Critical- eller High-fynd identifierades. Inga konkreta kvarvarande kodfel hittades i Domain eller Application. Webs redigering, radidentitet, felnycklar och resultatpresentation gav inga ytterligare bekräftade fel. Inga kosmetiska refaktoreringar eller nya mönster/paket infördes.

R01 följer [Microsofts dokumentation om RendererInfo.IsInteractive](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes?view=aspnetcore-10.0#detect-rendering-location-interactivity-and-assigned-render-mode-at-runtime). Den inbyggda API:n kräver ingen extra stateflagga eller tjänst.

## 4. Arkitektur- och kodgranskning

| Område | Bedömning |
|---|---|
| Tariff | Nio positiva halvöppna intervall stämmer med kravet, utan sekund-/tickluckor. Tariffen känner inte till datum, fordon eller tak. Privat skrivskyddad tabell exponeras inte för mutation. |
| Kalender | Prioriteten juli → helg → helgdag → dagen före är konsekvent. Söndagsregeln omfattar påsk/pingst. Nästa dag prövas som helgdag, aldrig som generellt avgiftsfri. 31 december kortsluts före AddDays. Påskförskjutningarna håller sig inom året; heltalen är säkra för år 1–9999. M4:s golvdivisionskorrigering är kvar. Proleptiskt kontrakt är inte historisk svensk lag. |
| Kalkylator | Argument valideras före undantag. Stabil sorteringskopia bevarar index/dubbletter. Bara positiva avgifter påverkar perioderna. Ankaret flyttas endast vid ny period; full TimeSpan jämförs med inkluderad 60-minutersgräns. Maximum fastställs före takfördelning. Senare passager/perioder redovisas även efter taket. |
| Resultat | Dag, passage och period har konkreta ansvar. Interna konstruktorer, sealed/get-only-barn och egna skrivskyddade arraykopior skyddar normal extern användning. Summorna kommer från perioderna. Inga publika init/with-vägar eller godtyckliga parallella totalsummor. |
| Application | Samlar alla fältfel med ursprungliga radindex. Null request/lista/tid och okänd enum är separata fall. Tom lista är giltig. Felgrinden föregår domänanropet; oföränderlig request gör nullable-uppackning säker. Response håller resultat och fel åtskilda och återanvänder domänresultatet utan mappningsgraf. Ingen skatteregel dupliceras. |
| Web | Home är begriplig som cirka 200-raders stateägare. Guid/@key och radobjekt skiljer identitet från visningsindex. Invariant parsning utan UTC-konvertering; HH:mm och normaliserat HH:mm:00 stöds. Alla ändringsvägar rensar resultat/fel. Resultatkomponenten formaterar domänvärden och räknar ingen skatt. Ingen dold standardkategori eller parallell valideringsmotor. |
| Singleton | Fyra tjänster håller readonly-beroenden/privata skrivskyddade tabeller. Arbetslistor och fel skapas per anrop. Inga request-/resultatfält, scoped-beroenden eller användardata i tjänsterna. Två samtidiga browser-circuits hade separata resultat. Ingen last-/stresstestning påstås. |
| Fel | Tekniska undantag blir inte 0 kr. ErrorBoundary och Production-felsida visar generisk text. Detaljer kan standardloggas på servern; de visas inte i gränssnittet. Full omladdning återställer komponenten. |

Faktiska beroenden kontrollerades i klonen med `dotnet msbuild <projekt> -getProperty:TargetFramework,Nullable,TreatWarningsAsErrors -getItem:ProjectReference` för fem projekt, exitkod 0 per projekt:

```text
Web ─────────→ Application ───→ Domain
 └───────────────────────────→ Domain
Domain.Tests ────────────────→ Domain
Application.Tests ──────────→ Application (Domain transitivt)
```

Domain har inga projekt-/paketberoenden, Application bara Domain. Grafen är acyklisk. Inga EF-, Blazor-, HTTP- eller lagringstyper läcker in i kärnan. Direkt Web→Domain används för DI, enum och resultat enligt planen. Samtliga projekt utvärderar net10.0, nullable=enable och TreatWarningsAsErrors=true.

Ett enda webbprojekt med mappar eller Razor Pages hade varit enklare alternativ. Den nuvarande tredelningen ger verkliga kompileringsgränser och Application tillför validering. Omstrukturering i M7 skulle ge mer churn än nytta. Inga interfaces, repositories, mediatorer, mappers eller Infrastructure behövs. Scope är fortsatt rimligt för planens 7–10 dagar; Git-tidstämplar är inte ett mått på kandidatens arbetstimmar.

## 5. Testkvalitet

| Grupp | Fall | Bedömning |
|---|---:|---|
| TollTariffTests | 15 | Gränsteori med före/exakt/efter i ticks, tre riktade 8-kronorsregressioner och två dygnsändpunkter. |
| SwedishTollCalendarTests | 64 | Explicita datum, vardagseffekter, negativa kontroller och prioritet. Två påskår, sällsynta epakt-/sekelår, alla helgons dag i båda månaderna och datumändpunkter. Söndagar är inte enda påskbeviset. |
| TollCalculatorTests | 42 | Exakt 60/+1 tick/+1 minut, förankring, A03-B, nya ankare, sortering/dubbletter, tom/null-indata, kategorier, tak 47/60/65 och redovisning efter tak. Assertions på periodmaximum/uncapped-belopp hindrar taket från att maskera fel. Snapshots och oberoende anrop skyddar state. |
| CalculateDailyTollTests | 16 | Samlade fältfel, radindex, okänd enum även i juli, request-snapshot och representativa lyckade flöden. Domänsviten dubbleras inte. |
| DailyTollResponseTests | 5 | Samma resultatreferens, avvisade ogiltiga svarstillstånd och skrivskyddade fel. |

Alla tester lästes. Beteendenamnen är tydliga, AAA används och riktiga regelklasser testas. Expected-belopp/datum är explicita och räknas inte med produktionsalgoritmen. Relaterade assertions beskriver samma kontrakt. Inga meningslösa tester eller motiverade konsolideringar identifierades. Antalet ändrades inte som ett mål i sig.

Typade DateOnly/TimeOnly-data, avsaknad av klocka/slump/nätverk/tidszon och invariant parsning ger deterministiska beräkningar. Web formaterar explicit svenskt. Annan OS-/serverkultur eller tidszon har ändå inte körverifierats i M7.

M2–M5 dokumenterar faktiskt observerade röda cykler/felinjektioner i den nya koden, bland annat epaktkorrigering och exakt 60 minuter. De ersätter inte M7-körningarna och bevisar inget exekverat originalbeteende. Ingen täckningsprocent eller fullständig mutationstestning påstås.

Ett fokuserat bUnit-test av ClearFeedback skulle skydda en verklig UI-risk, men kräver nytt paket/projekt och verifierar inte ensamt prerendering, native-tider eller SignalR. M7 inför därför inget UI-ramverk. Alla ändringsvägar provades i browsern. Avsaknad av automatisk UI-regressionssvit kvarstår som medveten begränsning och lämpligt testområde vid fortsatt UI-utveckling.

## 6. Ren lokal klon

Klonen skapades med `git clone --no-local <lokalt-repo> <tillfällig-klon>` av committat material på 36625a2. Före restore fanns **0 bin/obj/TestResults-kataloger**. Ingen byggutmatning kopierades över. Installerad SDK och gemensam NuGet-cache användes; detta är inte en ny maskin med tom paketcache. Miljö: Windows x64, SDK 10.0.401. Kommandona kördes faktiskt från klonroten.

| Kommando/kontroll | Exitkod | Observerat resultat |
|---|---:|---|
| `dotnet --version` | 0 | 10.0.401 |
| `dotnet restore TollFeeCalculator.slnx` | 0 | Fem projekt; inga paketvarningar. |
| `dotnet build TollFeeCalculator.slnx --configuration Release --no-restore` | 0 | Fem projekt; **0 varningar, 0 fel**. |
| `dotnet test --project tests/TollFee.Domain.Tests/TollFee.Domain.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1` | 0 | **121 körda/godkända, 0 fel/överhoppade**. |
| `dotnet test --project tests/TollFee.Application.Tests/TollFee.Application.Tests.csproj --configuration Release --no-build --minimum-expected-tests 1` | 0 | **21 körda/godkända, 0 fel/överhoppade**. |
| `dotnet test --solution TollFeeCalculator.slnx --configuration Release --no-build` | 0 | **142 körda/godkända**, två moduler, 0 fel/överhoppade. |
| `dotnet format TollFeeCalculator.slnx --verify-no-changes --no-restore --severity info` | 0 | Inga ändringar krävs; även using-/analysatorförslag. |
| MSBuild-egenskaper/referenser, fem projekt | 0 per projekt | Enligt §4. |
| `dotnet list TollFeeCalculator.slnx package --vulnerable --include-transitive --no-restore` | 0 | Inga kända sårbara paket enligt aktuella NuGet-källor; ingen garanti mot okända sårbarheter. |
| `dotnet list TollFeeCalculator.slnx package --include-transitive --no-restore` | 0 | xUnit/MTP som testberoende. Inga externa produktionspaket eller oanvända direktpaket. |
| `dotnet publish src/TollFee.Web/TollFee.Web.csproj --configuration Release --no-restore --output <publish-dir>` | 0 | Release-utmatning utanför klonen/projekten; inga oväntade varningar. |
| README:s `dotnet run --project src/TollFee.Web --configuration Release --no-build --launch-profile http` | Start lyckad | Development på 127.0.0.1:5128. Browserberäkning 09:00→8 kr. Stoppad med Ctrl+C. |

Båda strikta testkommandona kördes även med `--filter-class TollFee.Tests.NoMatchingTests`: **0 tester och exitkod 8 per projekt**. Minimikravet avvisade båda. Dessa avsiktliga negativa kontroller är inte oförklarade röda tester. Workflowen ignorerar inga felkoder. Tidigare assertionsfel med exitkod 2 är historisk evidens i M2–M5, inte nya M7-körningar.

Efter separat UI-felinjektion återställdes klonens Home-fil byteexakt i finally; git diff/status var rena. Ett nytt korrekt Release-build gav 0 fel/varningar före README-starten. Ordinarie publicerad katalog ersattes aldrig med felversionen.

## 7. Publicerad Production och verklig UI

DLL-filen startades från publiceringskatalogen, inte källträdet:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Production'
dotnet TollFee.Web.dll --urls http://127.0.0.1:5297
```

Loggen bekräftade Production och rätt content root. Chrome på Windows användes för riktiga formulärhändelser, knappar, tangentbord och navigation. Inga dolda C#-metoder eller privata komponentfält anropades.

| Kontroll | Observerat resultat |
|---|---|
| Statiska resurser | Fingerprintad app.css **200 / 9 465 bytes**, scoped CSS **200 / 5 015 bytes**, återanslutningsmodul **200 / 2 385 bytes**, Blazor JS **200 / 200 645 bytes**. Rätt content types och synlig styling. |
| Anslutning | Browserloggen bekräftade **WebSocket connected** till `/_blazor`. Serverhändelser och beräkningar fungerade. |
| Prerendering | HTTP och initial DOM hade spärrade kontroller/anslutningstext; därefter aktiverades formuläret. |
| P05 | 06:00/06:50/07:40 → **31 kr**, tre passager, två perioder med maximum 13/18, slutgränser 07:00/08:40. |
| A03-B | 05:50/06:10/06:55 → **13 kr**, period 06:10–07:10. 05:50 hade 0 kr, skäl och streck i periodkolumn. |
| Dagstak | 06:00/07:01/08:02/09:03/15:30 → **65 före, 60 efter, 5 i reduktion**; debiteringar **8/18/13/8/13**. Sista tiden 17:00 gav exakt 60, reduktion 0 och uppnått tak. |
| Undantag/isolation | Juli gav 0 med kalenderorsak och inga perioder. Motorcykel i en separat samtidig circuit gav 0 medan första circuitens 13-kronorsresultat låg kvar. |
| Validering | Saknat datum/kategori/tid gav tre fältfel och sammanfattning. aria-invalid/aria-describedby fanns. Tom/partiell tid avvisades utan resultat. |
| Rader/fokus | Nya rader fokuserades. Första, mellan- och sista rad togs bort. Kvarvarande objekt behöll id/värden. Fokus flyttades till kvarvarande rad eller Lägg till vid tom lista. Slutkontroller av borttagning inväntade serverrenderingen. |
| Tom lista | Giltigt **0 kr, 0 passager/perioder**, med tomtexter. Tom tillagd rad gav i stället fältfel. |
| Inaktuellt resultat | Tid, datum, kategori, tillägg och borttagning rensade resultat. Misslyckad beräkning visade inget tidigare belopp. Redigering rensade fel. |
| Tangentbord | Enter på Lägg till/Beräkna fungerade. Tab från borttagnings-/tilläggsknappar nådde nästa åtgärd med synlig fokusram. Partiell native-tid gav fältfel. |
| Lokala värden | Datum återgavs som 9 november 2026 och minutvärden oförändrade. Ingen UTC-/datumförskjutning observerades. |
| Okänd route | HTTP **404**, svensk Sidan hittades inte i browsern och fungerande Till startsidan. |
| Fel | `/Error` gav generisk text utan stack trace. Komponentens ErrorBoundary testades separat med kontrollerad felinjektion nedan. |
| Konsol/server | Inga oväntade JavaScript-varningar/fel i ordinarie sessioner. Inga serverfel om saknade statiska filer. |

**M6:s statiska resursproblem förekom inte i publicerad Production.** Ingen genväg för opublicerade utvecklingsresurser infördes i produktionskonfigurationen.

### Teknisk felväg

Endast i tillfälliga klonen injicerades ett undantag med intern markör i Home.Calculate för ett bestämt datum. En **separat** publicering kördes i Production på 127.0.0.1:5299. Browsern visade generisk Något gick fel-text; varken intern markör, undantagsklass eller stack trace syntes. Omladdningslänkens target var `_top`. Klick gav ett nytt tomt fungerande formulär. Servern loggade det avsiktliga undantaget, vilket är förväntat.

Ingen skattealgoritm ändrades, ingen felinjektion committades och källfilen återställdes byteexakt. Kontrollen täcker komponentfel, inte varje middleware-/driftfelsväg.

### Responsivitet och tillgänglighet

DOM-mått vid **1440, 768, 390 och 320 px** visade ingen dokument-scrollbredd utöver klientbredden. Smala vyer har en kolumn. Vid 320 px rymdes passagetabellens 327 px innehåll i en 245 px rullregion; pil höger ändrade scrollLeft till 40 med synlig fokusram. Tabeller har captions och scope på rad-/kolumnrubriker. Alla input/select har etiketter. Fel visas med text/ARIA. Takstatus och reduktion är skilda värden; avgiftsfrihet skiljs från samdebitering.

Bilder: [Production datorvy](images/m7-production-desktop.jpg), [Production mobilvy, utsnitt vid 390 px](images/m7-production-mobile.jpg). Fullsidesskärmbilder fick tidsgränsfel i verktyget vid vissa smala vyer; viewportbilder och DOM-mått användes då. Detta var bildfångstproblem, inte observerat appfel.

Detta är Chrome-emulering, inte fysisk mobil/surfplatta. Alternativa webbläsare, skärmläsare och interaktiv host i annan lokal tidszon är inte testade. Ingen fullständig WCAG-revision, belastningskontroll eller återanslutnings-/nätverksfelmatris påstås.

## 8. GitHub Actions

[Workflowen](../.github/workflows/ci.yml) är oförändrad: restore → Release-build utan restore → separata teststeg utan build → format på info-nivå. global.json styr SDK/runner. Varje testprojekt kräver minst ett kört test. Inga felkoder ignoreras och ingen continue-on-error finns. Behörighet `contents: read`, timeout 10 minuter, inga hemligheter/databaser/deploysteg.

Versionerna finns: [checkout v7.0.0](https://github.com/actions/checkout/releases/tag/v7.0.0) och [setup-dotnet v6.0.0](https://github.com/actions/setup-dotnet/releases/tag/v6.0.0). `git ls-remote --tags` verifierade även de använda major-taggarna: checkout v7 → `3d3c42e5aac5ba805825da76410c181273ba90b1`, setup-dotnet v6 → `0f4a354dd5547a28c70b7853dbd95d5b67886e73`. Giltiga taggar innebär inte att workflowen har körts.

**GitHub CI har inte körts. Linux är inte verifierat.** Första Ubuntu-körningen återstår efter separat publiceringsgodkännande. Lokal Windows-körning och TZ=UTC i YAML bevisar inte Linux-/tidszonsbeteende.

## 9. Git-hygien, dokumentation och städning

Historiken är kronologisk: originalimport, skelett, tariff, kalender, separat kalenderkorrigering, kalkylator, Application och Web. Regelimplementationer har tester i samma commits; rapporter visar faktiska steg. Ingen squash, reset, rebase eller fabricerad tidsstämpel har gjorts.

Historikskanning vid 36625a2 omfattade **15 commits och 91 unika textblobbar**. Inga privata nycklar, vanliga tokenformat, tilldelade hemligheter, personliga lokala sökvägar eller historiska bin/obj/TestResults/tempfiler hittades. Källor/konfiguration granskades även manuellt. En mönsterskanning är ingen garanti mot alla hemligheter. Personlig Git-identitet redovisas i R03.

`.gitignore` verifierades med git check-ignore för bin, obj, nästlade TestResults och .vs. Inga sådana filer är versionshanterade. Dokumentationsbilder är avsiktliga artefakter.

Samtliga sex originalfiler jämfördes **byte för byte** med zip-posterna och via Git-blobhashar med **varje commit**. Alla överensstämde. Arkivhashen stämmer med [manifestet](ORIGINAL_INTEGRITY.md). `.gitattributes` hindrar normalisering; originalen ligger utanför projekten.

Lokala Markdown-länkar/ankare kontrollerades maskinellt utan brutna länkar. Dokumentationen kräver inga privata absoluta sökvägar. Alla externa länkar har inte slutvaliderats; relevanta Blazor-/actionkällor kontrollerades online.

README är en kort ingång med öppen AI-redovisning. Planstatus/arbetsantagandenas omfattning uppdateras. Äldre rapporter behåller sin historiska lydelse. [Studieguiden](TECHNICAL_REVIEW_GUIDE.md) har tolv konkreta frågor med kodlänkar, inga påhittade erfarenhetspåståenden.

Slutleveransens kod/tester/byggkonfiguration är identiska med testade 36625a2. Senare M7-ändringar är enbart rapport, dokumentationsstatus/länkar och bilder. Den sista dokumentationsdiffen kontrolleras separat; den påstås inte ha ingått i tidigare byggd commit.

### Stopp och blockerad katalogstädning

Browserflikar stängdes och viewport-override återställdes. Production-, felinjektions- och README-servrar stoppades. Portkontroll visade **inga lyssnare på 5128, 5297 eller 5299**. Ctrl+C gav process-exit 1; det är avsiktligt stopp, inte misslyckat bygge/test.

Automatisk godkännandegranskning blockerade rekursiv radering av de kontrollerade tillfälliga katalogerna med **blocked by policy**, även med fullständiga LiteralPath-mål. Ingen mer detaljerad orsak angavs. Inga andra raderingsmekanismer användes.

Följande finns därför kvar utanför repot under arbetsytans `work/m7/`: **clean-clone**, **published**, **fault-published**. De innehåller bygg-/testutmatning. fault-published innehåller avsiktlig felversion och är inte leveransen. Städning behöver göras senare. Kontrollskript/loggar ligger också under work och aldrig i Git. Ingen server använder katalogerna längre.

## 10. Definition of Done – planens §14

Alla 15 ordinarie DoD-punkter i samma ordning:

| Nr | Punkt | Status | Evidens/begränsning |
|---:|---|---|---|
| 1 | Original och antaganden | **Verifierad** | Bytejämförelse, historiska blobbar, A01–A04 dokumenterade. |
| 2 | F01–F13 inom MVP | **Verifierad med begränsning** | F01–F12: kodgranskning/tester/UI. F13: lokal start/test/historik verifierade; GitHub återstår. |
| 3 | T01–T03, V01–V02, K01–K06, P01–P10, E01–E02 | **Verifierad** | 121+21 godkända från ny klon. Ingen oförklarad lucka i beställd regelmatris identifierad. |
| 4 | Oberoende påskår och alla helgons dag i båda månader | **Verifierad** | Explicita datumfixturer och gröna kalenderfall, även sällsynta påskår. |
| 5 | Slutkod, ren CI, restore/build/test/format, upptäckt | **Verifierad med begränsning** | Ren Windows-klon, 142 körda, nolltester avvisas med 8. GitHub/Linux-CI **återstår**. |
| 6 | Publicerad start och U01–U04 | **Verifierad med begränsning** | Production-publish och interaktiv Chrome. Alternativ host/tidszon/fysiska enheter saknas. |
| 7 | Inåtriktade referenser | **Verifierad** | Fem utvärderade MSBuild-projekt och kodgranskning. |
| 8 | Ansvarsfördelning/direkt domänresultat | **Verifierad** | Tariff/kalender/kalkylator/Application enligt §4. |
| 9 | Inga UI-regler, onödiga paket/using, delad användarstate eller överabstraktion | **Verifierad** | Kod/paket/format och två samtidiga circuits. Ingen lastgaranti påstås. |
| 10 | Indatafel ≠ tom lista; tekniskt fel ≠ 0 kr | **Verifierad** | Application-tester, browserkontroll och separat teknisk felinjektion. |
| 11 | Konsekventa summor/tak/perioder; gammalt resultat rensas | **Verifierad** | P08 och samtliga UI-ändringsvägar. |
| 12 | README från ren klon, SDK, kommandon, antaganden/begränsningar | **Verifierad** | Dokumenterade kommandon körda; start och 8-kronorsberäkning. |
| 13 | Original→nytt och ärlig exekveringsevidens | **Verifierad** | Plan §2.5/historik skiljer statiskt original från körd ny lösning. |
| 14 | Historik och tillgänglig GitHub-leverans efter godkännande | **Återstår** | Lokal historik granskad. Inget remote/repository/push/inlämning. R03 ska beaktas före delning. |
| 15 | Inga kända fel/röda tester; kandidaten kan förklara | **Verifierad med begränsning** | Kod/tester godkända lokalt och studieguide finns. Kandidatens muntliga förståelse är inte verifierad av dokumentet. |
| Villkor | SQL-start, migrations, DB-integrationer och anslutningskonfiguration | **Inte tillämplig** | Databas/historik har inte beställts eller implementerats. |

Katalogstädning **återstår** enligt §9. Det är ett krav i M7-instruktionen även om det inte är en separat punkt i planens ursprungliga DoD.

## 11. Kvarvarande antaganden och beslut

A01:s kategorier, A02:s förankring/inkluderade gräns, A03-B:s positiva periodunderlag och A04:s kalenderdefinition är godkända av användaren, inte bekräftade av företaget. Beloppen följer kodprovet, inte dagens verkliga skattelagstiftning.

Begränsningarna är avsiktliga: ett fordon/en dag per komplett beräkning, ingen fordonsidentitet/sammanslagning mellan anrop, ingen beständighet, minutprecision i UI, proleptisk kalender och serveransluten Blazor. Inga nya funktioner behövs för att förklara lösningen. Första GitHub/Linux-körningen, egen granskning, Git-identitet och blockerad städning återstår. Ingen annan känd kodåtgärd föreslås inför företagets granskning.

## 12. Nya lokala commits

1. **cbc9aae** `fix: disable calculator input until Blazor is interactive` – begränsad uppstartsfix i Home.
2. **36625a2** `docs: prepare concise reviewer entry point and technical study guide` – README/studieguide; ren klon byggdes från denna revision.
3. **docs: record M7 final review and delivery readiness** – denna rapport, slutstatus/länkar och två Production-bilder. Commitens hash kan inte skrivas i sitt eget innehåll. Hämta den med `git log -1 --oneline -- docs/M7_FINAL_REVIEW.md`; den redovisas också i leveransmeddelandet.

Inget remote är konfigurerat i leveransrepot. Ingen tidigare commit ändrades. Nästa steg är användarens granskning och eventuellt separat godkännande av GitHub-leverans. Ingen M8 eller ytterligare implementation startas automatiskt.
