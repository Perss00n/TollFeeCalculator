# Godkända arbetsantaganden

Dokumenterat 2026-11-10. Användaren har i chatten godkänt utvecklingsplan version 2 och följande arbetsantaganden som grund för implementationen. De är **inte bekräftade förtydliganden från företaget** och ändrar inte `original/Krav.txt`.

| ID | Godkänt arbetsantagande |
|---|---|
| A01 | Använd startkodens sex avgiftsbefriade kategorier: `Motorbike`, `Tractor`, `Emergency`, `Diplomat`, `Foreign` och `Military`. I den planerade typade modellen motsvaras `Motorbike` av `Motorcycle` och `Diplomat` av `Diplomatic`. Vanlig bil är skattepliktig. |
| A02 | Använd förankrade perioder. Den första ännu ej grupperade avgiftsbelagda passagen är ankare. Exakt 60 minuter inkluderas; nästa avgiftsbelagda passage utanför perioden startar en ny. Ankaret flyttas inte av senare passager inom perioden. |
| A03 | Alternativ B: endast passager med positiv grundavgift bildar debiteringsperioder. Avgiftsfria passager redovisas med skäl och utan periodnummer och ändrar inte perioderna. |
| A04 | Använd svenska allmänna helgdagar samt kalenderdagen före dessa. Dagen före en generellt avgiftsfri dag är inte i sig avgiftsfri. |

Exempel för A03 på en skattepliktig vardag: 05:50, 06:10 och 06:55 ska enligt det godkända arbetsantagandet ge 13 kr. Den första passagen är avgiftsfri och perioden börjar 06:10. Detta har verifierats mot den nya domänmotorn i M4, inte genom körning av originalet.

## Auktoriserad omfattning

M0–M4 har genomförts, granskats och godkänts av användaren. Den nya instruktionen auktoriserar endast M5: `CalculateDailyToll`, `DailyTollRequest`, `DailyTollResponse`, E01/E02, nödvändig DI-registrering i Web och strikt CI för båda testprojekten. M5 är implementerad och lokalt verifierad, och inväntar användarens granskning. A01–A04 gäller fortsatt som våra arbetsantaganden.

Blazor-formulär, resultatvy, databas, Infrastructure, historiklagring, API och nya domänregler ligger utanför M5. Application återanvänder den oförändrade domänmotorn. M6 påbörjas först efter användarens uttryckliga nästa godkännande.

Lokala Git-commits är tillåtna. Publicering, push och GitHub-repository skapas inte utan ett uttryckligt godkännande.
