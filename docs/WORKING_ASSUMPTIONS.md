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

M0–M7 är genomförda, granskade och godkända av användaren. Därefter godkändes GitHub-publicering med hela historiken och verifiering av befintlig CI på GitHubs Ubuntu-runner. Repositoryt skapades ursprungligen publikt men ska enligt användarens senaste uttryckliga beslut behållas privat. Se [publiceringskontrollen](GITHUB_PUBLICATION.md). Detta är ingen deployment eller inlämning till företaget.

A01–A04 är oförändrade och inte bekräftade förtydliganden från företaget. Domain, Application och deras 142 tester på main har inte ändrats sedan M7. En tillfällig kontrollgren med avsiktligt felaktiga testförväntningar verifierade att CI misslyckas; den ingick aldrig i main och har tagits bort från GitHub. Originalfilerna är oförändrade och originalkoden har inte körts.

Inga nya regler, databas, Infrastructure, historik, API eller andra funktioner har tillkommit. Lokal städning som blockerades i M7 ligger fortsatt utanför Git-repot och påverkar inte publiceringen. Ingen server/VM, hosting, SSH eller driftkonfiguration ingår. Företagskontakt och ansökningsinlämning sköter användaren själv. Arbetet stannar efter publicerings- och CI-kontrollen.
