# Studieunderlag inför teknisk granskning

Faktabaserade förklaringar till koden, inte personliga erfarenhetspåståenden eller ett manus. Följ koden, kör exemplen och formulera egna svar. A01–A04 är [våra arbetsantaganden](WORKING_ASSUMPTIONS.md), inte företagsbesked.

## 1. Varför Onion Architecture för en liten räknare?

[Solutionen](../TollFeeCalculator.slnx) skiljer rena regler från validerat användningsfall och Blazor. Domain känner inte till de andra projekten, Application refererar bara Domain och Web sätter ihop dem. Beroenderiktningen kan kontrolleras av kompilatorn och reglerna testas utan webbserver. Ett enda projekt med mappar hade också varit rimligt. Tre projekt följer den godkända inriktningen; fler lager eller ett tomt Infrastructure skulle ge liten nytta.

## 2. Vad tillför Application jämfört med ett direkt kalkylatoranrop?

[CalculateDailyToll.Execute](../src/TollFee.Application/Calculations/CalculateDailyToll.cs) samlar alla fältfel för saknat datum, kategori, lista och ofullständiga tider. Odefinierade enumvärden avvisas även i juli. Först efter felgrinden sker ett komplett domänanrop. Tom lista är giltig, saknad lista är fel. `PassageTimes[1]` avser ursprunglig andra rad. Ingen partiell beräkning visas. Response återanvänder domänresultatet direkt utan DTO-mappning.

## 3. Varför inga interfaces för reglerna?

Tariff, kalender och kalkylator är små rena klasser utan externa resurser. [Testerna](../tests/TollFee.Domain.Tests/TollCalculatorTests.cs) använder de riktiga reglerna och kan upptäcka fel utan mocks. Ett interface skulle nu bara spegla samma metoder. SOLID betyder här tydliga ansvar och inåtriktade beroenden, inte en abstraktion per klass. En framtida lagringsgräns skulle däremot motivera ett smalt interface eftersom I/O behöver kunna bytas och fallera.

## 4. Hur flyttades ansvaret från originalet?

[Planens spårbarhetstabell, §2.5](IMPLEMENTATION_PLAN.md#25-spårbar-refaktorering-från-original-till-ny-lösning) visar flytten. Originalets kalkylator delades i tidsavgifter (`TollTariff`), datumundantag (`SwedishTollCalendar`) och dagsberäkning (`TollCalculator`). `Vehicle`, `Car` och `Motorbike` bar bara typsträngar och ersattes av `VehicleType`; `Motorbike` heter nu `Motorcycle`. Sex undantag finns kvar enligt A01. Ändringen rättar också buggar och ändrar kontraktet, så hela arbetet är inte en beteendebevarande refaktorering. Originalet är bevarat men har inte körts.

## 5. Hur fungerar 60-minutersregeln, och vad är osäkert?

[TollCalculator](../src/TollFee.Domain/TollCalculator.cs) sorterar en kopia stabilt och jämför hela tidsdifferensen med den senaste periodens första positiva passage. Ankaret flyttas bara när en ny period börjar; exakt 60 minuter ingår. 06:00/06:50/07:40 ger maximum 13 och 18, alltså 31 kr. En rullande kedja skulle ge 18 kr. Med A03-B startar inte 05:50 en period: 05:50/06:10/06:55 ger 13 kr. Om alla passager fick starta perioder skulle samma indata ge 21 kr. Kravtexten fastställer inte entydigt vilket alternativ som avses.

## 6. Hur blir 65 kr till 60 kr utan missvisande redovisning?

Periodmaximum fastställs först. `ApplyDailyCap` fördelar sedan återstående 60 kr kronologiskt. 06:00/07:01/08:02/09:03/15:30 ger maximum 8/18/13/8/18 och debiteringar 8/18/13/8/13. [TollCalculation](../src/TollFee.Domain/TollCalculation.cs) summerar perioderna och härleder reduktionen 5 kr. Även senare perioder finns kvar med debitering 0. `IsDailyCapReached` är true även vid exakt 60 kr utan reduktion. Samdebitering och takreduktion skiljs från passagespecifika avgiftsundantag.

## 7. Varför DateOnly/TimeOnly, och hur säker är kalendern?

Ett gemensamt `DateOnly` gör flera datum i samma request omöjliga. `TimeOnly` har tickprecision och uttrycker lokal klocktid utan underförstådd UTC-konvertering. UI parsar invariantformat och har minutprecision. [Kalendern](../src/TollFee.Domain/SwedishTollCalendar.cs) använder fasta datum, två lördagsregler och Oudins gregorianska påskalgoritm med dokumenterad golvdivisionskorrigering. Nästa dag kontrolleras som helgdag, inte generellt avgiftsfri dag. 31 december hanteras före datumaddition. År 1–9999 har moderna proleptiska regler, inte historisk svensk kalender eller skattelag. [M3](M3_VERIFICATION.md) och [M4](M4_VERIFICATION.md) beskriver oberoende datumfixturer och aritmetikkontrollen.

## 8. Är resultaten verkligen oföränderliga?

[TollCalculation](../src/TollFee.Domain/TollCalculation.cs), [ChargeWindow](../src/TollFee.Domain/ChargeWindow.cs) och [PassageAssessment](../src/TollFee.Domain/PassageAssessment.cs) är sealed med interna konstruktorer och get-only-egenskaper. Listor kopieras till egna arrayer och exponeras med `Array.AsReadOnly`; ett `IReadOnlyList` ovanpå anroparens lista hade inte räckt. Barnen kan inte ändras heller. Request och valideringsfel tar egna snapshots. Response har privat konstruktor och två fabriker som håller fel och resultat åtskilda. Tester ändrar källsamlingar och försöker mutera exponerade list-/dictionarygränssnitt.

## 9. Varför singleton när appen har användarstate?

[Program.cs](../src/TollFee.Web/Program.cs) registrerar fyra konkreta tjänster. De håller bara readonly-beroenden och privata skrivskyddade tabeller. Passage-, period- och fellistor skapas lokalt i varje anrop; inga användardata sparas i fält. Därför kan tjänsterna delas. [Home](../src/TollFee.Web/Components/Pages/Home.razor) äger däremot formuläret per komponent/circuit. Ett framtida muterbart fält i en singleton skulle behöva omprövas; samma livstid passar inte automatiskt en EF DbContext.

## 10. Vilka Blazor-fel måste UI-kontrollen fånga?

Prerendering visar HTML utan fungerande C#-händelser; `RendererInfo.IsInteractive` spärrar formuläret tills anslutningen är klar. Dynamiska rader har stabila Guid-nycklar och callbacks med radobjekt, medan index bara används för fältfel. Fokus flyttas efter rendering. Alla ändringsvägar anropar `ClearFeedback` och tar bort gamla resultat och fel. Native time-händelser kan innehålla `HH:mm:00`, vilket parsern accepterar utan att avrunda andra sekunder. Resultatkomponenten formaterar Domain-data och räknar ingen skatt. ErrorBoundary visar generisk feltext; full omladdning återställer komponenten. Bygge och enhetstester kan inte ensamma bevisa att de interaktiva vägarna fungerar.

## 11. Hur vet vi att testerna kan upptäcka fel?

Expected-belopp och datum är explicita förväntningar, inte anrop till samma produktionsalgoritm. Teorier konsoliderar relaterade gränser; assertions granskar perioder och summa före tak så att rätt slutbelopp inte maskerar fel. Exakt 60 minuter och +1 tick skiljer inklusiv gräns från avrundning. Oberoende påskfixturer testar vardagseffekter; enbart söndagar räcker inte. M2–M5-rapporterna beskriver observerade assertionsfel och tillfälliga felinjektioner i den nya koden samt nolltestkontroller. Slutkörningarnas separata evidens finns i M7-rapporten när den färdigställts. Ingen täckningsprocent eller automatisk UI-regressionssvit påstås, och originalet har inte körverifierats.

## 12. Varför ingen SQL Server, och hur kan lagring läggas till?

Uppgiften kräver inget passage-/fordonsregister eller beständig historik. En databas skulle öka installations- och verifieringsarbetet utan att förbättra beräkningen. Största produktbegränsningen är att separata anrop inte kan sammanföras för samma fordon; alla dagens tider måste anges tillsammans. Vid ett konkret historikkrav kan ett nytt Application-use-case spara ett beräknat snapshot via ett smalt lagringsinterface i Infrastructure. EF, migrations och integrationstester tillkommer då, tillsammans med regelversion och constraints för periodkopplingar. Kalkylatorn behöver inte känna databasen. [Planens §8](IMPLEMENTATION_PLAN.md#8-databasbeslut-och-eventuell-datamodell) är en framtidsskiss, inte implementerad funktion.
