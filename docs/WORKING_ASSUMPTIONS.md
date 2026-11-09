# Godkända arbetsantaganden

Dokumenterat 2026-11-10. Användaren har i chatten godkänt utvecklingsplan version 2 och följande arbetsantaganden som grund för implementationen. De är **inte bekräftade förtydliganden från företaget** och ändrar inte `original/Krav.txt`.

| ID | Godkänt arbetsantagande |
|---|---|
| A01 | Använd startkodens sex avgiftsbefriade kategorier: `Motorbike`, `Tractor`, `Emergency`, `Diplomat`, `Foreign` och `Military`. I den planerade typade modellen motsvaras `Motorbike` av `Motorcycle` och `Diplomat` av `Diplomatic`. Vanlig bil är skattepliktig. |
| A02 | Använd förankrade perioder. Den första ännu ej grupperade avgiftsbelagda passagen är ankare. Exakt 60 minuter inkluderas; nästa avgiftsbelagda passage utanför perioden startar en ny. Ankaret flyttas inte av senare passager inom perioden. |
| A03 | Alternativ B: endast passager med positiv grundavgift bildar debiteringsperioder. Avgiftsfria passager redovisas med skäl och utan periodnummer och ändrar inte perioderna. |
| A04 | Använd svenska allmänna helgdagar samt kalenderdagen före dessa. Dagen före en generellt avgiftsfri dag är inte i sig avgiftsfri. |

Exempel för A03 på en skattepliktig vardag: 05:50, 06:10 och 06:55 ska enligt det godkända arbetsantagandet ge 13 kr. Den första passagen är avgiftsfri och perioden börjar 06:10. Detta är ett framtida acceptansfall, inte en redan implementerad eller körd beräkning.

## Auktoriserad omfattning

Endast M0 och M1 genomförs i detta steg: original, dokumentation, solution, projektreferenser, bygginställningar, Blazor-grund, testprojektskonfiguration och CI. Domänmodeller, tariff, fordonsundantagslogik, kalender och avgiftsberäkning väntar till senare milstolpar. M2 kräver nästa instruktion efter granskningen.

Lokala Git-commits är tillåtna. Publicering, push och GitHub-repository skapas inte utan ett uttryckligt godkännande.
