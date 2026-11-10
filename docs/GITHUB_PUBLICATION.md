# GitHub-publicering och CI-verifiering

Datum: 2026-11-10. Användaren har granskat och godkänt M0–M7. Repositoryt skapades först publikt enligt den ursprungliga beställningen. Efter publiceringen ändrades synligheten till privat, och användaren bekräftade därefter uttryckligen att det ska behållas privat. Detta är ingen deployment och ingen inlämning till företaget.

## Repository och historik

- Repository: [Perss00n/TollFeeCalculator](https://github.com/Perss00n/TollFeeCalculator).
- Aktuell synlighet: **Private**, enligt användarens senaste beslut. Standardbranch: **main**. Företagets granskare behöver tilldelas åtkomst innan de kan läsa repot; inga inbjudningar har skickats.
- Beskrivning: A C#/.NET 10 toll fee calculator for Gothenburg, built with Blazor and Onion Architecture.
- Befintligt lokalt Git-repo användes utan ominitiering, squash, historikomskrivning eller force push.
- Alla **16 ursprungliga commits från M0–M7** publicerades oförändrade, till och med `b1c1533fb696715610679ed4931478138a5dd99e`. Efterföljande dokumentationscommits uppdaterar publiceringsstatusen och beslutet om privat synlighet.
- Ingen README, gitignore eller licens skapades av GitHub vid repositoryskapandet. Alla projektfiler kommer från den befintliga historiken.

Före första push var arbetskopian ren på main. GitHub-kontot Perss00n verifierades både via den anslutna integrationen och autentiserad GitHub CLI. Autentiseringen använde befintlig säker credential-hantering; inga tokens skrevs i filer, remote-URL eller dokumentation.

Samtliga 68 ursprungliga filer på GitHub jämfördes med lokala Git-blobhashar. Fem projekt, solution, workflow, README, planer, antaganden, M0–M7-rapporter, original och fyra skärmbilder fanns med. GitHubs commitlista matchade alla 16 ursprungliga SHA. Den nya rapporten är ytterligare en dokumentationsfil; slutligt filantal och HEAD jämförs på nytt efter dokumentationspushen.

## Riktig GitHub Actions-körning

[Första lyckade CI-körningen](https://github.com/Perss00n/TollFeeCalculator/actions/runs/42848294960) körde den oförändrade workflowen på main vid b1c1533:

| Kontroll | Faktiskt resultat |
|---|---|
| Runner | GitHub-hostad Ubuntu 24.04, inte användarens VM. |
| SDK | 10.0.403 enligt setup-loggen. Tillåten stabil patch inom 10.0.4xx med global.json:s latestPatch. Lokal M7-verifiering använde 10.0.401. |
| Restore | Godkänd. |
| Release-build | Godkänd, **0 varningar och 0 fel**. |
| Domain.Tests | **121 körda och godkända**, 0 fel/överhoppade. |
| Application.Tests | **21 körda och godkända**, 0 fel/överhoppade. |
| Totalt | **142 körda och godkända**. |
| Formatteringskontroll | Godkänd med --verify-no-changes --no-restore --severity info. |
| Slutsats | **success**, samtliga obligatoriska steg godkända. |

[Senaste main-körningarna](https://github.com/Perss00n/TollFeeCalculator/actions/workflows/ci.yml?query=branch%3Amain) visar även kontrollen av efterföljande dokumentationscommit. Dess exakta slutliga SHA och körningslänk redovisas i publiceringsmeddelandet efter att körningen är klar. Äldre milstolpsrapporter behåller sina då korrekta uppgifter om att GitHub/Linux ännu inte körts.

## Avsiktlig negativ kontroll på GitHub

För att verifiera att testfel faktiskt stoppar workflowen skapades en separat tillfällig branch `ci/verify-test-failure`. I två Application-assertions ändrades enbart förväntat belopp från 31 till avsiktligt felaktiga 32. Varken produktionskod eller workflow ändrades. Kontrollcommiten `025eadd0d972a0676b037e81595a7a43526ded8d` ingick **aldrig i main**.

[Negativ CI-kontroll](https://github.com/Perss00n/TollFeeCalculator/actions/runs/42848477431): restore/build och 121 domäntester passerade; Application körde 21 tester med **19 godkända och 2 avsiktliga assertionsfel**, Expected 32 / Actual 31. Testprocessen gav **exitkod 2**, Application-steget och hela jobbet fick **failure**, och formatteringen hoppades över. Detta är observerad GitHub-evidens, inte bara en slutsats från YAML.

Kontrollgrenen togs därefter bort från GitHub och den tillfälliga lokala worktreen togs bort. Felversionen har inte slagits ihop med main. Den förväntat röda kontrollkörningen finns kvar i Actions-historiken som evidens, medan main-körningarna är de relevanta leveranskontrollerna.

## Säkerhet, integritet och avgränsning

Före push granskades aktuella filer och hela den nåbara historiken, både med mönsterskanning och separat läsgranskning. Omfattning: 16 ursprungliga commits, 96 unika textblobbar och fyra JPEG-filer. Inga identifierade hemligheter, privata filer, anslutningsuppgifter eller oavsiktliga artefakter hittades. JPEG-filerna saknade EXIF/XMP/Photoshop-metadata; bilderna visar kodprovets exempeldata. Paketkontrollen rapporterade inga kända sårbara beroenden. Detta är statisk granskning, ingen garanti mot okända hemlighetsformat eller penetrationstestning.

**Integritetsanmärkning:** personnamn och personlig e-postadress finns kvar i commit-författarmetadata och är synliga i Git-historiken för dem som har åtkomst till repositoryt. Användaren informerades och instruerade att historiken skulle bevaras. Identiteten har inte ändrats och adressen kopieras inte till denna rapport.

Alla sex originalfiler är fortsatt byteidentiska med zip-underlaget och skyddade mot radslutskonvertering. Inga bin/obj/TestResults, lokala utvecklingshemligheter eller tillfälliga bygg-/publiceringskataloger finns i Git. Katalogerna under arbetsytans work/m7 ligger utanför repositoryt och publiceras inte; tidigare blockerad lokal städning påverkar inte GitHub-innehållet.

Workflowen har enbart de sju begärda stegen: checkout, SDK, restore, Release-build, Domain.Tests, Application.Tests och format. GitHubs automatiska setup/post/cleanup visas också i loggarna. Behörigheten är contents: read. Inga deploy-steg, SSH, GitHub Pages, Docker-drift, Azure, hosting eller annan molninfrastruktur har lagts till. Ingen server/VM har kontaktats och inget meddelande har skickats till företaget.

README:s Markdown, kodblock, tabell och dokumentationslänkar har kontrollerats i riktig webbläsare på GitHub. Full fil-/SHA-jämförelse kompletterar den visuella kontrollen. Tekniska kvarvarande begränsningar och A01–A04 finns i README och arbetsantagandena; de har inte ändrats genom publiceringen.
