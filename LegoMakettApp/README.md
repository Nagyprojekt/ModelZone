# LEGO & Makett Műhely — WPF Rendelés- és Készletkezelő

Modern, LEGO® építőkocka- és méretarányos makett-témájú WPF (.NET 10) asztali alkalmazás moduláris többablakos felépítéssel, helyi EF Core + SQLite perzisztenciával és opcionális REST API (`GET`, `POST`, `PUT`, `DELETE`) backend-kapcsolattal.

---

## Projekt felépítése

```text
LegoMakettApp/
├── LegoMakettApp.slnx
├── README.md
└── LegoMakettApp/
    ├── appsettings.json              # Backend kapcsolat és CRUD végpontok konfigurációja
    ├── App.xaml / App.xaml.cs        # Globális színpaletta és közös vezérlőstílusok
    ├── MainWindow.xaml / .cs         # Főablak (oldalsáv, felső állapotsáv, nézetváltó)
    ├── Data/                         # EF Core DbContext, SQLite factory és migrációk
    ├── Models/
    │   ├── AppModels.cs              # OrderItem, ProductItem, CustomerItem és készletállapot
    │   ├── User.cs                   # Felhasználó, szerepkör és bejelentkezett munkamenet modellek
    │   └── BackendSettings.cs        # appsettings.json deserializációs osztályok
    ├── Services/
    │   ├── BackendConfigService.cs   # appsettings.json beolvasása és mentése
    │   ├── IApiDataService.cs        # CRUD interfész (GET, POST, PUT, DELETE)
    │   ├── ApiDataService.cs         # HttpClient alapú REST kliens + kezdeti mintaadatok
    │   ├── AuthenticationService.cs  # PBKDF2 bejelentkezés és adminisztrátori felhasználókezelés
    │   ├── AuthorizationService.cs   # Üzleti műveletek jogosultság-ellenőrzése
    │   ├── WorkshopDataService.cs    # EF Core SQLite CRUD és tranzakciók
    │   └── WorkshopStore.cs          # Központi állapotkezelő (SQLite/API + ObservableCollection)
    ├── ViewModels/
    │   ├── LoginViewModel.cs         # Bejelentkezési állapot és műveletek
    │   ├── InitialAdminSetupViewModel.cs # Első adminisztrátor inicializálása
    │   ├── LegacyAdminEmailViewModel.cs # Régi adminfiók e-mailes átállítása
    │   ├── UserManagementViewModel.cs # Adminisztrátori felhasználókezelés
    │   ├── RelayCommand.cs           # ICommand / AsyncRelayCommand megvalósítások
    │   └── ProductsViewModel.cs      # Termékek modul MVVM állapot, szűrés és CRUD parancsok
    ├── Views/                        # Külön UserControl nézetek a főablakhoz
    │   ├── DashboardView.xaml / .cs  # Áttekintés (KPI-k, legutóbbi rendelések, készletfigyelő)
    │   ├── OrdersView.xaml / .cs     # Rendelések (szűrés, részletező kártya, státuszléptetés)
    │   ├── ProductsView.xaml / .cs   # Termékek (DataGrid, szűrők, adatlap, MVVM)
    │   ├── CustomersView.xaml / .cs  # Vásárlók és gyűjtők táblázata
    │   └── InventoryView.xaml / .cs  # Raktárkészlet és gyors +/- darabszám-állítás
    └── Windows/                      # Külön megnyíló párbeszédablakok (ShowDialog)
        ├── LoginWindow.xaml / .cs            # Bejelentkezés
        ├── AdminSetupWindow.xaml / .cs       # Első adminisztrátor biztonságos létrehozása
        ├── LegacyAdminEmailWindow.xaml / .cs # Meglévő admin e-mail-címének egyszeri beállítása
        ├── UserManagementWindow.xaml / .cs   # Felhasználók, szerepkörök, letiltás
        ├── UserEditorWindow.xaml / .cs       # Felhasználó létrehozása / módosítása
        ├── OrderEditorWindow.xaml / .cs      # Új rendelés felvétele / meglévő szerkesztése
        ├── ProductEditorWindow.xaml / .cs    # Új termék felvétele / meglévő szerkesztése
        ├── CustomerEditorWindow.xaml / .cs   # Új vásárló felvétele / meglévő szerkesztése
        └── BackendSettingsWindow.xaml / .cs  # Backend URL, hitelesítés és végpontok beállítása
```

Az integrációs tesztek a `LegoMakettApp.Tests/` projektben találhatók.

---

## Főbb funkciók

- **Több nézetre bontott főablak (`Views/`)**: Áttekintés, Rendelések, Termékek, Vásárlók, Készlet.
- **Külön megnyíló ablakok (`Windows/`)**:
  - Az alkalmazás induláskor migrálja az adatbázist, majd bejelentkezést kér; sikeres hitelesítés után nyílik meg a főablak.
  - Üres felhasználó-adatbázis esetén az első adminisztrátori fiókot e-mail-címmel hozza létre; nincs beégetett alapjelszó.
  - Bejelentkezés kizárólag e-mail-címmel lehetséges. Az adminisztrátor a **Felhasználók** ablakban hozhat létre, módosíthat vagy tilthat le fiókokat, és minden felhasználó e-mail-címét kezelheti.
  - Korábbi adatbázis frissítésekor az e-mailként használható régi azonosítók automatikusan megmaradnak. Ha a korábbi adminisztrátor azonosítója nem e-mail-cím volt, az alkalmazás egyszeri átállító ablakot nyit: a régi felhasználónév és jelszó igazolása után meg kell adni az admin e-mail-címét. A többi régi fiók e-mail-címét az adminisztrátor a felhasználókezelésben állíthatja be.
  - Új rendelés, új termék vagy új vásárló rögzítésekor, illetve meglévő rekord szerkesztésekor külön modális ablak nyílik meg.
  - A **Backend beállítások** ablakból közvetlenül tesztelhető (`GET /api/health`) és menthető a szerverkapcsolat.
- **Teljes CRUD előkészítés (`GET`, `POST`, `PUT`, `DELETE`)**:
  - **Helyi SQLite mód (`UseMockData: true`)**: a termékek, rendelések és vásárlók bezárás után is megmaradnak.
  - **API mód (`UseMockData: false`)**: a CRUD kérések továbbra is a konfigurált REST backendhez mennek.
  - A mintaadatok csak akkor töltődnek be, ha mindhárom SQLite-adattábla üres.

## Bejelentkezés és jogosultságok

- **Adminisztrátor**: minden modulhoz, beállításhoz és felhasználókezeléshez hozzáfér.
- **Ügyintéző**: rendeléseket és vásárlókat kezel; a rendelésfelvételhez a termékkatalógust csak olvashatja.
- **Raktáros**: termékeket és készletet kezel.
- A menüpontok láthatósága mellett a `WorkshopStore` üzleti műveletei és a felhasználókezelési szolgáltatás is ellenőrzi a jogosultságot. Letiltott vagy időközben módosított fiókkal a műveletek nem folytathatók.
- A jelszó legalább 12 karakteres; tárolása PBKDF2-HMAC-SHA256 (600 000 iteráció) hash-ként, minden fiókhoz külön, kriptográfiailag véletlen 128 bites salt-tal történik. Sikeres bejelentkezés után a jelszómezők kiürülnek; a hitelesített munkamenet nem tárol jelszót.
- A hitelesítés jelenleg a helyi WPF alkalmazás és SQLite adatbázis része. Az API-mód nem hitelesíti a felhasználót a távoli szerveren; későbbi ASP.NET Core integrációkor a szerveroldali autentikációt és jogosultság-ellenőrzést is meg kell valósítani.

## Helyi adatbázis

- Fájl: `%LOCALAPPDATA%\LegoMakettApp\legomakett.db`
- Az EF Core migrációk SQLite módú induláskor automatikusan lefutnak.
- A feldolgozás és csomagolás alatt álló rendelések foglalják a készletet; a teljesítés végleges készletcsökkenést rögzít. A fizetésre váró rendelés nem foglal, törölt foglalás pedig felszabadul.
- A szabad készlet ellenőrzése és a foglalás/felszabadítás egy SQLite-tranzakcióban történik.
- A Windows `winsqlite3` rendszerkönyvtára biztosítja az SQLite futtatókörnyezetet.
- API módban az adat- és készlettranzakciókért a konfigurált backend felel; a kliens a meglévő HTTP CRUD útvonalakat tartja meg.
- Új migráció: `dotnet ef migrations add <MigrationName> --project LegoMakettApp/LegoMakettApp.csproj`
- Tesztek: `dotnet test LegoMakettApp.slnx`

---

## Backend kapcsolat beállítása (`appsettings.json`)

A `LegoMakettApp/appsettings.json` fájl buildkor automatikusan átmásolódik a kimeneti mappába (`bin/.../appsettings.json`), és kézzel vagy az alkalmazás **Backend beállítások** ablakából is szerkeszthető:

```json
{
  "Backend": {
    "UseMockData": true,
    "BaseUrl": "https://localhost:5001",
    "TimeoutSeconds": 15,
    "ApiKey": "",
    "BearerToken": "",
    "Endpoints": {
      "Health": "/api/health",
      "Orders": "/api/orders",
      "Products": "/api/products",
      "Customers": "/api/customers"
    }
  }
}
```

### Mezők leírása
- `UseMockData`: `true` esetén helyi SQLite-adatbázist használ, és az első üres adatbázist mintaadatokkal tölti fel; `false` esetén HTTP-kéréseket küld a `BaseUrl` felé.
- `BaseUrl`: A backend API alapcíme (pl. `https://localhost:5001`).
- `TimeoutSeconds`: HTTP kérés időtúllépés másodpercben.
- `ApiKey`: Ha nem üres, `X-API-Key` fejlécben elküldi minden kérésnél.
- `BearerToken`: Ha nem üres, `Authorization: Bearer <token>` fejlécben küldi.
- `Endpoints`: A használt végpont útvonalak.

---

## Elvárt REST API végpontok (Backend integrációhoz)

Ha `UseMockData` értéke `false`, a kliens az alábbi JSON-alapú (camelCase) végpontokat hívja:

| Erőforrás | Művelet | HTTP metódus & útvonal | Leírás |
| --- | --- | --- | --- |
| Állapot | Kapcsolat teszt | `GET /api/health` | 2xx státuszkód jelzi az elérhetőséget |
| Rendelések | Listázás | `GET /api/orders` | `OrderItem[]` tömböt ad vissza |
| Rendelések | Létrehozás | `POST /api/orders` | Új `OrderItem` létrehozása |
| Rendelések | Módosítás | `PUT /api/orders/{orderId}` | Meglévő rendelés / státusz frissítése |
| Rendelések | Törlés | `DELETE /api/orders/{orderId}` | Rendelés törlése |
| Termékek | Listázás | `GET /api/products` | `ProductItem[]` tömböt ad vissza |
| Termékek | Létrehozás | `POST /api/products` | Új termék rögzítése |
| Termékek | Módosítás | `PUT /api/products/{sku}` | Termék vagy készletszám frissítése |
| Termékek | Törlés | `DELETE /api/products/{sku}` | Termék törlése |
| Vásárlók | Listázás | `GET /api/customers` | `CustomerItem[]` tömböt ad vissza |
| Vásárlók | Létrehozás | `POST /api/customers` | Új vásárló rögzítése |
| Vásárlók | Módosítás | `PUT /api/customers/{customerId}` | Vásárló adatainak frissítése |
| Vásárlók | Törlés | `DELETE /api/customers/{customerId}` | Vásárló törlése |

### Példa JSON payload (`OrderItem`)
```json
{
  "orderId": "REN-001",
  "customer": "Kovács Anna",
  "product": "LEGO Technic McLaren P1",
  "category": "LEGO",
  "setCode": "42172",
  "quantity": 1,
  "totalPriceHuf": 169990,
  "date": "2026.12.01.",
  "shippingMethod": "GLS Futár",
  "status": "Feldolgozás alatt"
}
```

---

## Fordítás és futtatás

- **Visual Studio-ból**: Nyisd meg a `LegoMakettApp.slnx` megoldást, majd indítsd el (`F5`).
- **Parancssorból**:
  ```powershell
  dotnet build
  dotnet run --project LegoMakettApp/LegoMakettApp.csproj
  ```
