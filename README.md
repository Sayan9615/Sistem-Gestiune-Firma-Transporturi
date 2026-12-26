# TransLog ERP — Sistem de Gestiune pentru Firme de Transport

Proiect realizat pentru disciplina **Aplicații Baze de Date** (Grupa **C-113-B**), dezvoltat în **C# (.NET 10 WPF)** folosind arhitectura **MVVM**, **Entity Framework Core (Database-First)** și **Microsoft SQL Server**.

---

## 1. Echipa și Împărțirea Muncii

| Membru | Responsabilități principale | Module & Fișiere realizate |
|---|---|---|
| **Done Cristian** | **Arhitectură Bază de Date, Securitate (RBAC) & Modul Financiar/KPI** | Scriptul SQL complet (`Database/TransportManagementDB.sql` — cele 16 tabele, indecși, triggere, view-uri, proceduri stocate cu tranzacții), `TransportDbContext` și maparea EF Core, serviciul de autentificare (`AuthService`, SHA-256 + `FixedTimeEquals`, `LoginAuditLogs`), `UsersRbacView` (creare conturi, activare/dezactivare, audit log), `InvoicesView` (`sp_CreateInvoiceForOrder`), `ExpensesView`, `DashboardKpiView` (`vw_DriverPerformanceKPI`, `vw_OrderProfitability`) și suita de teste de securitate (`SecurityAndValidationTests.cs`). |
| **Ghiorghe Cosmin** | **Dispecerat, Operațiuni Transport, Documente & Comunicare** | Infrastructura MVVM (`ObservableObject`, `RelayCommand`, `AsyncRelayCommand`, `Converters`), fereastra de Login (`LoginWindow`) și shell-ul principal (`MainWindow` / `MainViewModel` cu meniu dinamic pe roluri), `OrdersClientsView` (clienți, comenzi, alocare prin `sp_AssignOrderToDriver`, blocare clienți cu restanțe), `RoutesView` (planificare rute, waypoints, estimări), `DocumentsView` (CMR, avize, POD + validare Dispecer) și `NotificationsView` (mesagerie internă și alerte prioritare). |
| **Rus Ștefan** | **Flotă, Monitorizare GPS Live, Combustibil, Mentenanță & Modul Șofer** | `FleetView` (gestionare flotă + alerte automate expirare ITP/RCA/CASCO/Rovinietă), `GpsMonitorView` (harta vizuală a României pe Canvas WPF + simulare GPS live la 3 secunde salvată în SQL Server), `FuelReportsView` (`vw_FuelConsumptionReport` + export CSV securizat), `MaintenanceView` (raportare defecțiuni, service automat prin `trg_Maintenance_SyncVehicleStatus`), `DriverHoursView` (pontaj tahograf + `trg_DriverTimeLogs_CheckViolation`), `IncidentsView` (incidente, accidente, amenzi) și testele de integrare (`IntegrationSmokeTests.cs`). |

---

## 2. Configurare Bază de Date (SQL Server)

1. Deschide **SQL Server Management Studio (SSMS)** conectat la `.\SQLEXPRESS` și rulează `Database\TransportManagementDB.sql`, **sau** execută din terminal:
   ```powershell
   sqlcmd -S ".\SQLEXPRESS" -E -i "Database\TransportManagementDB.sql"
   ```
2. Scriptul creează baza de date `TransportManagementDB` cu:
   - **16 tabele normalizate** cu `PRIMARY KEY`, `FOREIGN KEY`, `CHECK`, `UNIQUE` și coloane calculate `PERSISTED` (`TotalCost`, `TotalAmountRon`).
   - **5 indecși** de performanță.
   - **3 triggere:**
     - `trg_Maintenance_SyncVehicleStatus` — sincronizează automat statusul vehiculului (`InService` / `Disponibil`).
     - `trg_Invoices_SyncClientOverdue` — actualizează automat flag-ul `HasOverdueBalance` al clientului.
     - `trg_DriverTimeLogs_CheckViolation` — detectează automat abaterile de tahograf (`> 9h/zi` sau pauză `< 45 min` la peste `4.5h` conduse).
   - **3 view-uri:** `vw_FuelConsumptionReport`, `vw_DriverPerformanceKPI`, `vw_OrderProfitability`.
   - **2 proceduri stocate cu tranzacții (`BEGIN TRAN / COMMIT / ROLLBACK`):**
     - `sp_AssignOrderToDriver` — validează disponibilitatea vehiculului și limita zilnică de 9 ore a șoferului înainte de alocare.
     - `sp_CreateInvoiceForOrder` — emite factură cu TVA 19% și actualizează statusul comenzii atomic.

> Dacă folosești `(localdb)\MSSQLLocalDB` în loc de `.\SQLEXPRESS`, actualizează `DefaultConnection` în `TransportManagement.App\appsettings.json`.

---

## 3. Rulare Aplicație și Teste

### Pornire aplicație WPF
Deschide `TransportManagement.slnx` în Visual Studio 2022/2026 sau rulează din PowerShell:
```powershell
dotnet run --project TransportManagement.App\TransportManagement.App.csproj
```

### Rulare teste automate (Integrare + Securitate)
```powershell
dotnet test TransportManagement.Tests\TransportManagement.Tests.csproj
```

---

## 4. Conturi Demo și Creare Conturi Noi

Aplicația include 3 conturi demo pre-populate (cu butoane de completare rapidă în fereastra de Login):

| Rol | Utilizator | Parolă |
|---|---|---|
| **Manager** | `manager` | `manager123` |
| **Dispecer** | `dispecer` | `dispecer123` |
| **Șofer** | `sofer1` (sau `sofer2`, `sofer3`) | `sofer123` |

### Pot crea conturi noi?
**DA.** Autentificat ca **Manager**, accesează tab-ul **Conturi & Audit (RBAC)** → formularul **„Creare Cont Utilizator Nou”**, completează datele și alege rolul (`Manager`, `Dispecer` sau `Șofer`). Contul este salvat direct în SQL Server cu parola criptată SHA-256 și poate fi folosit imediat la autentificare. Orice utilizator își poate schimba propria parolă din același modul.

---

## 5. Funcționalități Implementate (4 de Bază + 10 Bonus)

### Funcționalități de bază (cerința temei)
1. **Planificarea rutelor de transport** (`RoutesView`)
2. **Gestionarea flotei de vehicule** (`FleetView`)
3. **Monitorizarea în timp real a vehiculelor cu GPS** (`GpsMonitorView` — hartă România + simulare live în BD)
4. **Generarea de rapoarte pentru consumul de combustibil** (`FuelReportsView` — `vw_FuelConsumptionReport` + export CSV)

### Cele 10 funcționalități bonus (diferențiate pe roluri)
1. **Autentificare, conturi, RBAC și Audit Log** (`UsersRbacView`)
2. **Gestionarea clienților și comenzilor de transport** (`OrdersClientsView`)
3. **Mentenanță, revizii și alerte expirare acte ITP/RCA/CASCO/Rovinietă** (`MaintenanceView`, `FleetView`)
4. **Documente de transport (CMR, Avize, POD)** (`DocumentsView`)
5. **Timpi de conducere, odihnă și pontaj (Tahograf)** (`DriverHoursView`)
6. **Incidente, accidente și amenzi rutiere** (`IncidentsView`)
7. **Cheltuieli de cursă și deconturi** (`ExpensesView`)
8. **Facturare automată și evidența încasărilor** (`InvoicesView` — ascuns pentru Șofer)
9. **Notificări, alerte și mesagerie internă** (`NotificationsView`)
10. **Evaluarea performanței șoferilor și Dashboard KPI** (`DashboardKpiView`)

---

## 6. Măsuri de Securitate și Validare

- **Protecție Anti-SQL Injection:** toate interogările EF Core (LINQ și `ExecuteSqlInterpolatedAsync` pentru procedurile stocate) folosesc exclusiv **parametri SQL (`SqlParameter`)**, fără concatenare de string-uri în SQL.
- **Hashing parole & comparare constant-time:** parolele nu sunt stocate niciodată în clar (SHA-256), iar verificarea folosește `CryptographicOperations.FixedTimeEquals` (protecție împotriva timing attacks).
- **Control acces pe roluri (RBAC) Defense-in-Depth:** restricțiile sunt aplicate atât în interfață (tab-uri ascunse/dezactivate), cât și în `CanExecute` și în metodele `ViewModel`.
- **Audit Log autentificări:** toate încercările reușite și eșuate de autentificare sunt logate în tabelul `LoginAuditLogs`.
- **Protecție CSV Formula Injection (CWE-1236):** exportul CSV neutralizează prefixele periculoase (`=`, `+`, `-`, `@`).
- **Validări de integritate și unicitate:** verificări pentru duplicate (`Username`, `Email`, `PlateNumber`, `Cui`), coordonate GPS, lungime minimă parolă (`>= 6` caractere) și reguli tranzacționale în SQL Server.
