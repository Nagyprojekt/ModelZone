# MODELZONE API (ASP.NET Core)

Rétegek: `MODELZONE.Domain` (entitások), `MODELZONE.Application` (DTO-k, szolgáltatások), `MODELZONE.Infrastructure` (EF Core, Identity, repository-k), `MODELZONE` (API: kontrollerek, `Program.cs`).

## Indítás

1. **Adatbázis (MySQL):** írd be a kapcsolatot az `appsettings.json` `ConnectionStrings:DefaultConnection` értékébe (vagy user-secretsbe).
2. **Admin fiók** (user-secrets, a `MODELZONE` mappában):

```bash
dotnet user-secrets set "AdminAccount:UserName" "admin"
dotnet user-secrets set "AdminAccount:Email" "admin@modelzone.hu"
dotnet user-secrets set "AdminAccount:Password" "Valami-Eros1!"
```

3. **Migráció** – az összekötéshez új mezők és táblák kerültek az adatbázisba (termékkép, kuponok, beállítások, szállítási adatok a rendelésen, felhasználó neve). A solution mappájából:

```bash
Add-Migration AddShopFeatures -Project MODELZONE.Infrastructure -StartupProject MODELZONE.API   
Update-Database -Project MODELZONE.Infrastructure -StartupProject MODELZONE.API
```

Ha az `AddShopFeatures` migrációt az előző csomag alapján már létrehoztad, a kategória új mezőjéhez készíts egy másikat is (`AddFeaturedCategories`), ugyanezzel a paranccsal. Ha még nem futtattad, elég egyszer, mert az már ezt is tartalmazza.

(Visual Studio Package Manager Console: `Add-Migration AddShopFeatures`, majd `Update-Database`; Default project: `MODELZONE.Infrastructure`, Startup project: `MODELZONE.API`.) A meglévő termékek, rendelések és felhasználók megmaradnak.

4. **Futtatás:** a `http` profil a `http://localhost:5175` címen indul (a frontend alapból ide csatlakozik). Swagger: `/swagger`.

Első indításkor, ha a táblák üresek, létrejön két kategória (LEGO, F1 modellek; mindkettő megjelenik a főoldalon), egy márka (LEGO) és a webshop alapbeállításai. Ezek az admin felületen szerkeszthetők.

**Főoldali kategóriák:** a kategóriák új `IsFeatured` mezője dönti el, melyik jelenik meg a főoldal „Legnépszerűbb kategóriák” részében. Legfeljebb 2 kategória emelhető ki (a backend ellenőrzi). A már meglévő kategóriák a migráció után nincsenek kiemelve, ezeket az admin „Kategóriák és márkák” oldalán kell kiválasztani.

## Beállítások (`appsettings.json`)

- `Cors:AllowedOrigins`: a frontend címei (alapból `http://localhost:5173`). Éles környezetben ide kell a frontend tényleges címe.
- `Uploads:Path` (nem kötelező): a feltöltött képek mappája. Alapértelmezés: `MODELZONE/wwwroot/uploads`. A képek a `/uploads/products/...` címen érhetők el. Ezt a mappát ne verziókezeld.

## Végpontok

| Végpont | Jogosultság |
| --- | --- |
| `POST /api/Auth/register`, `POST /api/Auth/login` | nyilvános |
| `GET /api/Auth/me`, `PUT /api/Auth/change-password`, `PUT /api/Auth/change-email` | bejelentkezett |
| `GET /api/Products`, `/api/Categories`, `/api/Brands` (és `/{id}`) | nyilvános (a kikapcsolt termékeket csak az admin látja) |
| `POST/PUT/DELETE /api/Products`, `/api/Categories`, `/api/Brands` | Admin (kategóriánál az `isFeatured` mező a főoldali kiemelés, legfeljebb 2) |
| `GET/POST/PUT/DELETE /api/Cart`, `/api/Cart/items` | bejelentkezett |
| `GET /api/Orders/quote?couponCode=` – a kosár árazása | bejelentkezett |
| `POST /api/Orders`, `GET /api/Orders/my-orders`, `GET /api/Orders/{id}` | bejelentkezett |
| `GET /api/Orders/all`, `PUT /api/Orders/{id}/status`, `DELETE /api/Orders/{id}` | Admin |
| `GET/POST /api/Coupons`, `PUT/DELETE /api/Coupons/{id}` | Admin |
| `GET /api/Settings` | nyilvános |
| `PUT /api/Settings` | Admin |
| `GET /api/admin/users`, `PUT /api/admin/users/{id}/status`, `DELETE /api/admin/users/{id}` | Admin |
| `POST /api/Uploads/product-image` (multipart, mező: `file`; JPG/PNG/WebP, max. 2 MB) | Admin |

## Változások a korábbi API-hoz képest

- **Regisztráció:** a `RegisterDto.UserName` helyett `FullName` van (a teljes név, szóközzel és ékezettel). A belépés e-mail-címmel történik; a fiók felhasználóneve az e-mail-cím, így két vásárlónak lehet azonos neve.
- **Rendelés (`CreateOrderDto`):** a pénztár adatai kötelezőek (név, telefonszám, szállítási cím, szállítási és fizetési mód), opcionális a kuponkód és a megjegyzés. A `TotalPrice` a fizetendő végösszeg (tételek − kedvezmény + szállítás). A szállítás díját és az ingyenes határt a `Settings` adja.
- **Termék:** új mezők: `ImageUrl`, `Badge`, `OldPrice`, `Pieces`, `Age`, `IsAvailable`. Egy rendelt termék nem törölhető (409), ilyenkor kapcsold ki.
- **Kosár:** nem rendelhető vagy a készletet meghaladó mennyiség 400-as hibát ad érthető üzenettel.
- **Tiltott fiók:** nem tud belépni, és a `GET /api/Auth/me` 401-et ad rá. Admin fiók nem tiltható és nem törölhető.
- **Törlés:** rendelés csak `Cancelled` vagy `Delivered` állapotban törölhető. A kategória és a márka csak akkor törölhető, ha nincs hozzá termék (409).
- **Fejlesztői mód:** HTTPS-átirányítás nincs (a böngésző a CORS előzetes kérést nem követi átirányításon át), így a `http` és a `https` profil is működik.
- A jelszó-szabályok az Identity alapértelmezettjei (legalább 6 karakter, kis- és nagybetű, szám, speciális karakter), a hibaüzenetek magyarul jelennek meg.
