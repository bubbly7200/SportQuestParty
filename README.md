# ⚽ SportQuest Party

BIE33103 DotNet Programming – Project (S.P.O.R.T.S theme), Sem 1 2026/2027
**Projek 1:** ASP.NET Core MVC (.NET 8) · C# · Entity Framework Core · SQL Server · SignalR
**Projek 2:** .NET MAUI mobile app (Android) – guna database yang sama melalui Web API

```
SportQuestParty.sln
├─ SportQuestParty/          ← Projek 1: Web app (MVC)  – run ini dulu
└─ SportQuestParty.Mobile/   ← Projek 2: Mobile app (.NET MAUI, Android emulator)
```

Game sukan multiplayer **Finger Soccer** (bergilir, tarik dan lepas keping macam lastik). Main dengan kawan guna 2 device (phone/laptop), atau 1 device berkongsi. Menang match untuk dapat XP, coins dan naik leaderboard.

---

## 1. Apa yang perlu ada

| Benda | Versi |
|---|---|
| Visual Studio 2022 | workload **ASP.NET and web development** |
| .NET SDK | 8.0 |
| SQL Server | Express / Developer / LocalDB (tengok guna **SSMS 22**) |
| Internet | **sekali je**, masa first build, untuk VS download package NuGet (EF Core) |

---

## 2. Run kali pertama (± 5 minit)

1. Extract zip, buka **`SportQuestParty.sln`** dalam Visual Studio.
2. **Set connection string.** Buka SSMS, dan tengok **Server name** dalam dialog *Connect*:
   - `localhost\SQLEXPRESS` atau `.\SQLEXPRESS` → biarkan je, memang dah set macam ni
   - `localhost` atau nama PC (SQL Developer) → tukar jadi `Server=localhost;...`
   - `(localdb)\MSSQLLocalDB` → tukar jadi `Server=(localdb)\\MSSQLLocalDB;...`

   Edit dalam **`SportQuestParty/appsettings.json`**:
   ```json
   "DefaultConnection": "Server=.\\SQLEXPRESS;Database=SportQuestPartyDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
   ```
   > Dalam JSON, `\` kena tulis dua kali (`\\`).
3. Tekan **F5** (profile `http`). VS akan restore NuGet secara automatik.
4. Bila app start, **database `SportQuestPartyDb` + semua table + data demo dibuat sendiri** (`EnsureCreated` + `DbSeeder`). Refresh SSMS → *Databases* untuk tengok.

### Akaun demo
| Role | Username | Password |
|---|---|---|
| Admin | `admin` | `admin123` |
| Player | `ali`, `abu`, `siti`, `meiling`, `raj` | `123456` |

> Nak reset data? Delete database `SportQuestPartyDb` dalam SSMS, lepas tu run semula app.
> Kalau korang tukar **Model** (tambah kolum), database lama kena delete dulu sebab projek ni guna `EnsureCreated` (bukan Migrations).

---

## 3. Main dengan 2 device (phone + laptop) 📱💻

1. Laptop dan phone kena dalam **WiFi / hotspot yang sama** (hotspot phone paling selamat, sebab WiFi kampus selalu block).
2. Dalam VS, pilih profile **`LAN (phones can join)`** (sebelah butang ▶), lepas tu run. App dengar kat port **5080**.
3. Cari IP laptop: buka CMD → `ipconfig` → **IPv4 Address** (contoh `192.168.43.120`).
4. **Windows Firewall:** bila popup keluar, tekan *Allow*. Atau buka CMD sebagai Administrator:
   ```
   netsh advfirewall firewall add rule name="SportQuest 5080" dir=in action=allow protocol=TCP localport=5080
   ```
5. Kat laptop, buka **`http://<IP-laptop>:5080`** (jangan guna `localhost`, supaya QR code dalam room betul). Kat phone, buka link yang sama atau scan QR dalam page room.
6. Login akaun berbeza (contoh `ali` kat laptop, `abu` kat phone) → masuk room yang sama. Dalam **Lobby Plaza**, tekan padang untuk jalan-jalan → dua-dua tekan **I'm ready** → main!

Orang ke-3 yang join room jadi **spectator**. Sesuai untuk projector masa presentation.

**Same device:** masa Create room, pilih *Same device*. Satu device kawal Red dan Blue bergilir-gilir (reward separuh).

---

## 4. Deploy ke IIS (arahan projek no. 4) 🖥️

1. **Windows Features** (Control Panel → Turn Windows features on/off):
   - ✅ Internet Information Services
   - ✅ IIS → World Wide Web Services → Application Development Features → **WebSocket Protocol** ← wajib untuk SignalR (game)
2. Install **ASP.NET Core 8 Hosting Bundle** (dari laman dotnet.microsoft.com), lepas tu restart PC (atau `iisreset`).
3. Dalam VS: klik kanan projek → **Publish** → *Folder* → contoh `C:\inetpub\SportQuestParty` → Publish.
4. IIS Manager → *Application Pools* → **Add**: nama `SportQuestParty`, .NET CLR = **No Managed Code**.
5. *Sites* → **Add Website**: nama `SportQuestParty`, physical path = folder publish, app pool = `SportQuestParty`, port contoh **8080** (binding *All Unassigned* supaya phone boleh masuk).
6. **Beri app pool akses ke database.** Dalam SSMS → New Query:
   ```sql
   CREATE LOGIN [IIS APPPOOL\SportQuestParty] FROM WINDOWS;
   GO
   USE SportQuestPartyDb;  -- run app sekali dalam VS dulu supaya DB wujud
   CREATE USER [IIS APPPOOL\SportQuestParty] FOR LOGIN [IIS APPPOOL\SportQuestParty];
   ALTER ROLE db_owner ADD MEMBER [IIS APPPOOL\SportQuestParty];
   ```
7. Buka `http://localhost:8080`. Untuk phone guna `http://<IP-laptop>:8080` (firewall: allow port 8080 macam langkah 3.4).

---

## 5. Modul (ikut rubric: 4 modul × CRUD)

| # | Modul | Controller | Create | Read | Update | Delete |
|---|---|---|---|---|---|---|
| 1 | **Player Management** (admin) + Avatar (player) | `PlayersController`, `AvatarController`, `AccountController` | ✅ | ✅ | ✅ | ✅ |
| 2 | **Room Management** | `RoomsController` (+ Join, Play) | ✅ | ✅ | ✅ | ✅ |
| 3 | **Game Mode Management** (admin) | `GameModesController` | ✅ | ✅ | ✅ | ✅ |
| 4 | **Match History & Leaderboard** | `MatchesController`, `LeaderboardController` | ✅ (auto dari game + admin rekod manual) | ✅ | ✅ (admin betulkan score) | ✅ |

**Value added:** multiplayer real-time (SignalR), **Lobby Plaza** (semua avatar dalam room boleh jalan-jalan dan dilihat secara live), server jadi "pengadil" fizik, spectator, emote, QR join, panduan tendangan animasi, XP/level/coins, leaderboard mingguan, view phone diterbalikkan untuk pemain Blue.

---

## 6. Projek 2: Mobile app (.NET MAUI) 📱

App mobile ni "transform" Projek 1. Ia guna **database yang sama**: semua yang dibuat dalam app nampak kat website, dan sebaliknya.

### 6.1 Setup (sekali je)
1. **Visual Studio Installer → Modify** → tanda **.NET Multi-platform App UI development** → Install.
2. VS → **Tools → Android → Android Device Manager** → **+ New** → *Pixel 7*, *Android 14 (API 34)* → Create.
   > Kalau emulator tak mahu start, BIOS mungkin belum on *Virtualization* (Intel VT-x / AMD-V), atau perlu on Windows Feature *Windows Hypervisor Platform*.

### 6.2 Run web + mobile serentak
1. **Run web dulu tanpa debug:** klik kanan projek **SportQuestParty** → *Debug* → **Start Without Debugging** (atau Ctrl+F5). Biarkan tetingkap tu terbuka.
2. Klik kanan **SportQuestParty.Mobile** → **Set as Startup Project**.
3. Kat toolbar, pilih target **Android Emulators → Pixel 7…**, lepas tu tekan **F5**. Kali pertama ambil masa beberapa minit (build + install app dalam emulator).
4. App buka → login `admin` / `admin123` (untuk demo semua CRUD) atau `ali` / `123456`.

> Emulator cari laptop guna alamat khas **`http://10.0.2.2:5296`** (dah set by default). Tak perlu WiFi, IP atau firewall.
> Boleh tukar dalam app: **Login → ⚙ Server settings** → *Test connection*.
> **Pelan B:** kalau emulator bermasalah, pilih target **Windows Machine** – app yang sama jalan sebagai app Windows (alamat `http://localhost:5296`).

### 6.3 Menu & modul dalam app (ikut rubric mobile)

| Tab | Isi | CRUD |
|---|---|---|
| **Home** | Level, XP, coins, top 5 leaderboard, Create room / Join code | – |
| **Rooms** | Senarai room, + New, Edit, Delete, Join guna kod, ▶ Play | ✅ C R U D |
| **Modes** | Senarai game mode; admin: + New, Edit, Delete | ✅ C R U D |
| **Matches** | Sejarah match; admin: + Record, Edit, Delete; detail match | ✅ C R U D |
| **Profile** | Statistik, Edit avatar, Leaderboard, Server settings, Log out | U (avatar) |

**3 modul dengan CRUD penuh = 4/4** dalam rubric mobile. Butang ▶ **Play** buka game Finger Soccer yang sama (WebView). Kali pertama, login sekali dalam skrin game tu.

### 6.4 Demo mobile (± 2 minit)
1. Login `admin` dalam emulator → tunjuk tab Home.
2. **Modes:** + New game mode → simpan → edit → delete.
3. **Rooms:** + New → dapat kod → edit nama → buka website, room yang sama muncul ✨ → delete.
4. **Matches:** + Record a match → buka detail → edit score → delete.
5. **Play:** buka room, tunjuk game jalan dalam app.

## 7. API untuk app mobile

Base URL: `http://<IP-laptop>:5080/api`

| Method | Endpoint | Guna |
|---|---|---|
| POST | `/auth/login`, `/auth/register` | Login / daftar (pulang data user) |
| GET / PUT | `/players`, `/players/{id}`, `/players/{id}/avatar` | Profile & avatar |
| GET POST PUT DELETE | `/gamemodes`, `/gamemodes/{id}` | CRUD game mode |
| GET POST PUT DELETE | `/rooms`, `/rooms/{id}`, `/rooms/code/{code}` | CRUD room |
| GET POST PUT DELETE | `/matches`, `/matches/{id}`, `/matches?userId=` | CRUD match |
| GET | `/leaderboard?top=20` | Ranking |

Game dalam app mobile: buka `http://<IP>:5080/Rooms/Play?code=XXXX` dalam **WebView**.

---

## 8. Struktur projek

```
SportQuestParty/                 (WEB)
├─ Controllers/        MVC controllers (4 modul) + Api/ApiControllers.cs (mobile)
├─ Data/               ApplicationDbContext (EF Core) + DbSeeder (data demo)
├─ Hubs/GameHub.cs     SignalR – lobby, ready, flick, emote, keputusan
├─ Models/             User, Avatar, Room, GameMode, Match, MatchPlayer, Enums, ViewModels
├─ Services/
│  ├─ Game/            SoccerEngine (fizik), GameSession, GameRoomManager (memory)
│  └─ MatchResultService.cs   simpan keputusan + beri XP/coins
├─ Views/              Razor views (Bootstrap 5)
└─ wwwroot/js/game.js  client game (canvas, drag-to-shoot, animasi)

SportQuestParty.Mobile/          (MOBILE – .NET MAUI)
├─ AppShell.xaml       menu: Login → 5 tab (Home, Rooms, Modes, Matches, Profile)
├─ Pages/              LoginPage, RegisterPage, HomePage, Rooms*, GameMode*, Match*, ProfilePage, AvatarPage, PlayPage, SettingsPage
├─ Services/ApiClient.cs   semua panggilan ke /api (CRUD)
├─ Models/Dtos.cs      bentuk data dari API
└─ Platforms/Android   AndroidManifest (benarkan http untuk demo)
```

**Aliran satu tendangan:** player tarik dan lepas keping → `game.js` hantar `Flick` → `GameHub` semak giliran → `SoccerEngine.Shoot()` kira fizik sampai semua berhenti → hantar `ShotPlayed` (frames) ke semua device → masing-masing main animasi → bila menang, `MatchResultService` simpan dalam `Matches` + `MatchPlayers` dan update XP user.

---

## 9. Masalah biasa

| Masalah | Penyelesaian |
|---|---|
| `A network-related or instance-specific error` | Server name dalam connection string salah. Samakan dengan SSMS (langkah 2). |
| `Login failed for user 'IIS APPPOOL\...'` | Run SQL kat langkah 4.6. |
| Phone tak boleh buka page | WiFi lain / firewall. Guna hotspot dan allow port. |
| Game tersekat "Connecting…" dalam IIS | WebSocket Protocol belum on (langkah 4.1). |
| QR tunjuk `localhost` | Buka page guna IP laptop, bukan localhost. |
| Tukar model, keluar error kolum | Delete DB dalam SSMS, lepas tu run semula. |
| App mobile: "Can't reach the server" | Web app belum running (langkah 6.2.1), atau alamat salah dalam Server settings. |
| Emulator tak start / sangat perlahan | On *Virtualization* dalam BIOS + Windows Feature *Windows Hypervisor Platform*; tutup app lain. Atau guna target **Windows Machine**. |
| Projek Mobile tak boleh load dalam VS | Workload *.NET Multi-platform App UI development* belum install (6.1). Projek web tetap boleh run. |
