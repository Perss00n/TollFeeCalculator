# Originalmaterial och integritet

Referens: användarens `Kodprov.zip`. Arkivets sex filer har kopierats som bytes till `original/`, med samma relativa filnamn efter arkivets omslutande `Kodprov/`-mapp. Inga textomkodningar eller radslutsändringar har gjorts.

Zip-arkivets SHA-256:

```text
39A2788A4929BE6879BB557726E4426147B90DD2752C1151D06425EE932E1827
```

| Sökväg under `original/` | Bytes | SHA-256 för uppackat innehåll |
|---|---:|---|
| `Krav.txt` | 802 | `DD931A172A19DDD9762AC7F5B21123633CD493F767425B260F76EB6E752E8BAC` |
| `Readme.txt` | 666 | `E2A5E67C42B94B1665179B656027F4EC7E0530B378C4A515CB8E10BB301306E2` |
| `source/Car.cs` | 294 | `E41A7831964D3C883E095CA271AE97F69841AF8AB07289633B2C058C74C16120` |
| `source/Motorbike.cs` | 308 | `B5836381339A514BF41B37A0060F4CC0ECF7C8B68DBFB8AD748D4EEC0D505B52` |
| `source/TollCalculator.cs` | 3748 | `152205B8C85EB0E49098A7A0C1CC6D267B9360AFB6C1065B5BBA9E94B8EDFC09` |
| `source/Vehicle.cs` | 237 | `9284F6F340A02224081A773E77140C2EB9C268392FBF38CA0C009A57A4EF04D0` |

Varje destinationsfil har jämförts med motsvarande zip-post med SHA-256. `.gitattributes` har `-text` för `original/**` så att Git inte normaliserar filernas radslut. Filerna ligger utanför de kompilerade projekten och ska behållas som referens även när nya implementationer tillkommer i `src/`.

Innehållet i originalets `TollCalculator` beskriver inte en verifierat korrekt algoritm. Dokumentationen av dess fel är statisk analys; bevarade bytes innebär inte att originalkoden har körts eller godkänts.
