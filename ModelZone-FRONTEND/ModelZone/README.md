# MODELZONE – frontend (Vue 3 + Vite)

A webshop felülete. Minden adat (termékek, kosár, rendelések, felhasználók, kuponok, beállítások) a **MODELZONE backendből** (ASP.NET Core API) jön; a böngészőben csak a bejelentkezési token, a vendégkosár és a kedvencek maradnak.

## Indítás

1. Indítsd el a backendet (lásd a backend `README.md`-jét). Fejlesztésben a `http://localhost:5175` címen fut.
2. Ebben a mappában:

```bash
npm install
npm run dev
```

A frontend a `http://localhost:5173` címen nyílik meg. A backend CORS-beállítása erre a címre van engedve.

Ha a backend más címen fut, másold a `.env.example` fájlt `.env` néven, és írd át benne a `VITE_API_BASE_URL` értékét (pl. `https://localhost:7046/api`). Ha a backend és a frontend más címen fut, a backend `Cors:AllowedOrigins` beállítását is bővítsd.

## Mit hol kezel a backend?

| Funkció | Backend végpont |
| --- | --- |
| Termékek, kategóriák, márkák listázása | `GET /api/Products`, `/api/Categories`, `/api/Brands` |
| Regisztráció, belépés, saját adatok | `POST /api/Auth/register`, `/login`, `GET /api/Auth/me` |
| E-mail- és jelszómódosítás (Fiókom) | `PUT /api/Auth/change-email`, `/change-password` |
| Kosár (bejelentkezve) | `/api/Cart`, `/api/Cart/items` |
| Pénztár: árazás, kupon, szállítás | `GET /api/Orders/quote`, `POST /api/Orders` |
| Saját rendelések | `GET /api/Orders/my-orders` |
| Admin: rendelések | `GET /api/Orders/all`, `PUT /api/Orders/{id}/status`, `DELETE /api/Orders/{id}` |
| Admin: termékek, kategóriák, márkák | `POST/PUT/DELETE` a fenti végpontokon |
| Admin: termékkép feltöltése | `POST /api/Uploads/product-image` |
| Admin: felhasználók (tiltás, törlés) | `/api/admin/users` |
| Admin: kuponok | `/api/Coupons` |
| Beállítások (szállítási díj, e-mail) | `GET/PUT /api/Settings` |

## Hogyan működik?

- **Bejelentkezés:** a backend JWT tokent ad. Ez a böngésző `localStorage`-ában van (`mz-token`), és minden kéréshez automatikusan csatolódik (`src/services/api.js`). Ha a token lejár, a felhasználó kijelentkezik. A bejelentkezés e-mail-címmel történik.
- **Admin:** ugyanazzal a belépéssel (`/admin/belepes` vagy a sima belépés). Az admin fiók a backend indításakor jön létre (user-secrets: `AdminAccount`). Az admin oldalakat a frontend csak `Admin` szerepkörrel nyitja meg, a backend pedig minden admin végpontot külön is védi.
- **Kosár:** vendégként a böngészőben van, belépéskor automatikusan átkerül a backendre (a fiókhoz tartozó kosárba). Készletet és elérhetőséget a backend ellenőrzi.
- **Rendelés:** a végösszeget (kupon, szállítási díj) a backend számolja; a frontend csak megjeleníti. A rendelés leadása csökkenti a készletet, a lemondás visszaadja.
- **Termékképek:** az admin felületen feltöltött képet a backend tárolja (`/uploads/products/...`). Termékkép nélkül egy helyettesítő kép látszik (`public/images/termek-placeholder.svg`).
- **Főoldal:** a „Legnépszerűbb kategóriák” részben legfeljebb 2 kategória látszik, ezeket az admin választja ki a „Kategóriák és márkák” oldalon („Főoldalra” gomb). Ha egyiket sem jelöli ki, a rész nem jelenik meg. Az „Összes termék” gomb az `/termekek` oldalra visz, ahol az összes elérhető termék látszik.
- **Kategóriák:** a kategóriaoldal webcíme a kategória nevéből készül (pl. „F1 modellek” → `/kategoriak/f1-modellek`). Új kategória az admin „Kategóriák és márkák” oldalán vehető fel.

## Mappák

```
src/
  services/api.js      – axios kliens (token, hibaüzenetek, 401 kezelés)
  services/mappers.js  – backend adatok <-> a nézetek által használt alakok
  stores/auth.js       – belépés, munkamenet, fiókadatok
  stores/shop.js       – katalógus, kosár (vendég + backend), kedvencek, pénztár
  stores/admin.js      – admin műveletek (rendelések, termékek, felhasználók, kuponok, beállítások)
  stores/ui.js         – felugró üzenetek
  views/               – webshop oldalak
  views/admin/         – admin oldalak
  constants.js         – rendelési állapotok, fizetési és szállítási módok
```

## Tudnivalók

- A **kedvencek** csak az adott böngészőben tárolódnak (a backendnek nincs ilyen végpontja).
- A pénztár bemutató: valódi fizetés nem történik, a fizetési mód csak a rendelésen rögzítődik.
- A rendelések állapotai: Új, Feldolgozás alatt, Szállítás alatt, Teljesítve, Lemondva. A lemondott rendelés állapota nem módosítható; csak lemondott vagy teljesített rendelés törölhető.
- A korábbi bemutató verzió böngészőben tárolt mintaadatait az alkalmazás az első indításkor törli.
