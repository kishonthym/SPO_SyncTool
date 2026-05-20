# SPO Sync Tool – Copilot Instructions

## Főbb irányelvek és fejlesztési szabályok

- **Modern .NET 10 Worker Service**: Windows Service host, TickerQ időzítés, PnP.Core SDK (Entra App regisztrációval), CsvHelper, Serilog, `IOptions<T>` konfiguráció.
- **SharePoint Auth**: Csak Entra App Registration (Azure AD) – `TenantId`, `ClientId`, `ClientSecret` vagy tanúsítvány. Ne használj SharePointOnlineCredentials-t vagy legacy CSOM-ot.
- **Üzleti logika**: Napi egyszer futó TickerQ job, amely három szinkronizációs lépést hajt végre: termékek (`Cikkek`), vevők (`Vevok`), szállítók (`Szallitok`). Mindegyiknél: CSV beolvasás → SharePoint list create-or-update (kulcsmező alapján).
- **Modellek és mezők**: A pontos mezőneveket, típusokat, CSV–SharePoint megfeleltetést a `legacy/` és `examples/` mappák alapján kell karbantartani. Ha változik a mapping, ezt a fájlt is frissítsd.
- **Konfiguráció**: Minden beállítás `appsettings.json`-ból (`IOptions<T>`), érzékeny adatokat (pl. ClientSecret) ne committolj! Használj `appsettings.Production.json`-t vagy környezeti változót.
- **Hibakezelés**: Hiányzó CSV fájl esetén csak warning log, ne dobj kivételt. Minden SharePoint create/update műveletet logolj.
- **Kódminőség**: Minden async metódus fogadjon `CancellationToken`-t. Ne használj `Thread.Sleep`-et. Mindenhol `ILogger<T>`-t használj (Serilog).
- **Legacy/ példa kód**: A `legacy/` csak referencia, ne másolj át kódot, csak a mezőneveket, mappinget, edge case-eket vedd át.

## További fejlesztéshez, karbantartáshoz

- Ha új SharePoint lista vagy CSV mapping kerül be, először a `legacy/` és `examples/` alapján határozd meg a mezőket, majd frissítsd a modelleket és ezt a dokumentumot.
- Új szinkronizációs lépésnél kövesd a meglévő create-or-update mintát.
- Ha bővül a konfiguráció, minden új beállítás menjen az `appsettings.json`-ba, ne legyen hardcoded.
- Dokumentáld a fontosabb architekturális vagy üzleti logikai döntéseket ebben a fájlban.

## Tiltott minták

- Ne használj: Quartz.NET, SharePointOnlineCredentials, legacy CSOM, hardcoded titkok, Thread.Sleep.

## Ellenőrzőlista fejlesztéshez

- [ ] Új mező vagy mapping? → Frissítsd a modelleket, CsvHelper map-et, ezt a fájlt.
- [ ] Új konfiguráció? → `appsettings.json` + `IOptions<T>` + dokumentáció.
- [ ] Hibakezelés, logolás mindenhol rendben?
- [ ] Nincs titok a forráskódban?

---
