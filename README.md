# TollFeeCalculator

Ett C#/.NET-kodprov för att beräkna trängselskatt i Göteborg enligt den medföljande kravspecifikationen. Fokus är korrekt affärslogik, testbarhet och en liten Onion/Clean Architecture med tydliga ansvar.

## Status

Utvecklingsplan version 2 är godkänd. M0 har bevarat originalmaterialet och dokumenterat arbetsantagandena. M1 förbereder solution, Blazor-grund och CI. Ingen avgiftsberäkning är implementerad och M2 är ännu inte påbörjad.

Den planerade grunden är .NET 10, Blazor Web App med Interactive Server, tre produktionsprojekt och xUnit. Ingen databas, inloggning eller administration ingår i MVP.

## Underlag och beslut

- [Utvecklingsplan version 2](docs/IMPLEMENTATION_PLAN.md), inklusive spårbarhet från original till nya ansvar i avsnitt 2.5.
- [Godkända arbetsantaganden A01–A04](docs/WORKING_ASSUMPTIONS.md). Dessa är våra arbetsantaganden, inte bekräftade förtydliganden från företaget.
- [Original och SHA-256-kontroll](docs/ORIGINAL_INTEGRITY.md). Alla sex originalfiler finns oförändrade i `original/` och ska inte kompileras i den nya lösningen.

`original/Krav.txt` styr kodprovets regler och belopp. Verkliga aktuella skatteregler ersätter inte uppgiftens krav. Ursprungskoden är statiskt granskad; dess beteende har inte verifierats genom körning.

Körinstruktioner och verifieringsresultat kompletteras när M1 är klart. Inget har publicerats eller pushats till GitHub.
