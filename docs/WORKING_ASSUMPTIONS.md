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

M0–M6 är genomförda, granskade och godkända av användaren. M7 omfattar slutgranskning, motiverade rättningar, verifiering från ren lokal klon, lokal publish/Production-kontroll och leveransdokumentation. M7 är genomförd med dokumenterade begränsningar och inväntar användarens slutgranskning. Se [slutrapporten](M7_FINAL_REVIEW.md). A01–A04 har inte ändrats.

Endast en Blazor-uppstartsbrist har rättats; Domain, Application och deras 142 tester är oförändrade. Inga nya regler, databas, Infrastructure, historik, API eller andra funktioner har tillkommit. Originalet är oförändrat och har inte körts. Testservrar är stoppade; katalogstädning blockerades av automatisk godkännandegranskning och återstår enligt slutrapporten.

Lokala Git-commits är tillåtna. Publicering, push, deployment, GitHub-repository och inlämning ingår inte. Arbetet stannar efter M7 tills användaren ger nästa instruktion.
