-- =============================================================================
-- Proiect Aplicatii Baze de Date
-- Tema: Sistem de gestiune pentru firme de transport
-- Roluri: Manager, Dispecer, Sofer
-- Include: 4 functionalitati de baza + 10 functionalitati bonus
-- SGBD: Microsoft SQL Server (SQLEXPRESS / LocalDB)
-- =============================================================================

USE master;
GO

IF DB_ID(N'TransportManagementDB') IS NOT NULL
BEGIN
    ALTER DATABASE TransportManagementDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE TransportManagementDB;
END
GO

CREATE DATABASE TransportManagementDB;
GO

USE TransportManagementDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- =============================================================================
-- 1. TABELE PRINCIPALE
-- =============================================================================

-- 1.1 Roluri (RBAC)
CREATE TABLE Roles (
    RoleId INT IDENTITY(1,1) PRIMARY KEY,
    RoleName NVARCHAR(50) NOT NULL UNIQUE
);

-- 1.2 Utilizatori (Manager, Dispecer, Sofer)
CREATE TABLE Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash VARCHAR(64) NOT NULL,
    FullName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(100) NOT NULL UNIQUE,
    Phone NVARCHAR(25) NULL,
    RoleId INT NOT NULL FOREIGN KEY REFERENCES Roles(RoleId),
    IsActive BIT NOT NULL DEFAULT 1,
    LicenseNumber NVARCHAR(30) NULL,
    LicenseExpiry DATE NULL,
    AvailabilityStatus NVARCHAR(20) NOT NULL DEFAULT N'Liber'
        CHECK (AvailabilityStatus IN (N'Liber', N'InCursa', N'Concediu', N'Indisponibil')),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);

-- 1.3 Jurnal autentificari (Audit Log)
CREATE TABLE LoginAuditLogs (
    LogId INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NULL FOREIGN KEY REFERENCES Users(UserId),
    Username NVARCHAR(50) NOT NULL,
    LoginTime DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    IsSuccess BIT NOT NULL,
    Notes NVARCHAR(200) NULL
);

-- 1.4 Vehicule (Flota + Acte legale: ITP, RCA, CASCO, Rovinieta)
CREATE TABLE Vehicles (
    VehicleId INT IDENTITY(1,1) PRIMARY KEY,
    PlateNumber NVARCHAR(20) NOT NULL UNIQUE,
    Brand NVARCHAR(50) NOT NULL,
    Model NVARCHAR(50) NOT NULL,
    ManufactureYear INT NOT NULL CHECK (ManufactureYear BETWEEN 1995 AND 2035),
    CapacityKg DECIMAL(10,2) NOT NULL CHECK (CapacityKg > 0),
    FuelType NVARCHAR(20) NOT NULL CHECK (FuelType IN (N'Motorina', N'Benzina', N'GPL', N'Electric', N'Hibrid')),
    Status NVARCHAR(20) NOT NULL DEFAULT N'Disponibil'
        CHECK (Status IN (N'Disponibil', N'InCursa', N'InService', N'Inactiv')),
    CurrentOdometerKm DECIMAL(12,1) NOT NULL DEFAULT 0 CHECK (CurrentOdometerKm >= 0),
    ItpExpiry DATE NOT NULL,
    RcaExpiry DATE NOT NULL,
    CascoExpiry DATE NULL,
    RovinietaExpiry DATE NOT NULL
);

-- 1.5 Clienti
CREATE TABLE Clients (
    ClientId INT IDENTITY(1,1) PRIMARY KEY,
    CompanyName NVARCHAR(120) NOT NULL,
    Cui NVARCHAR(25) NOT NULL UNIQUE,
    ContactPerson NVARCHAR(100) NOT NULL,
    Phone NVARCHAR(25) NOT NULL,
    Email NVARCHAR(100) NOT NULL,
    Address NVARCHAR(250) NOT NULL,
    HasOverdueBalance BIT NOT NULL DEFAULT 0
);

-- 1.6 Comenzi de transport
CREATE TABLE TransportOrders (
    OrderId INT IDENTITY(1,1) PRIMARY KEY,
    OrderCode NVARCHAR(30) NOT NULL UNIQUE,
    ClientId INT NOT NULL FOREIGN KEY REFERENCES Clients(ClientId),
    AssignedDriverId INT NULL FOREIGN KEY REFERENCES Users(UserId),
    AssignedVehicleId INT NULL FOREIGN KEY REFERENCES Vehicles(VehicleId),
    OriginAddress NVARCHAR(200) NOT NULL,
    DestinationAddress NVARCHAR(200) NOT NULL,
    CargoDescription NVARCHAR(200) NOT NULL,
    WeightKg DECIMAL(10,2) NOT NULL CHECK (WeightKg > 0),
    ScheduledPickup DATETIME2 NOT NULL,
    ScheduledDelivery DATETIME2 NOT NULL,
    ActualDelivery DATETIME2 NULL,
    Status NVARCHAR(25) NOT NULL DEFAULT N'Noua'
        CHECK (Status IN (N'Noua', N'Alocata', N'Incarcata', N'InTranzit', N'Livrata', N'GataDeFacturat', N'Facturata', N'Anulata')),
    AgreedPriceRon DECIMAL(12,2) NOT NULL CHECK (AgreedPriceRon >= 0),
    CreatedByUserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);

-- 1.7 Planificare rute
CREATE TABLE Routes (
    RouteId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL FOREIGN KEY REFERENCES TransportOrders(OrderId),
    RouteName NVARCHAR(120) NOT NULL,
    StartCity NVARCHAR(80) NOT NULL,
    EndCity NVARCHAR(80) NOT NULL,
    Waypoints NVARCHAR(300) NULL,
    EstimatedDistanceKm DECIMAL(10,2) NOT NULL CHECK (EstimatedDistanceKm > 0),
    EstimatedDurationHours DECIMAL(6,2) NOT NULL CHECK (EstimatedDurationHours > 0),
    PlannedDeparture DATETIME2 NOT NULL,
    PlannedArrival DATETIME2 NOT NULL,
    RouteStatus NVARCHAR(20) NOT NULL DEFAULT N'Planificata'
        CHECK (RouteStatus IN (N'Planificata', N'Activa', N'Finalizata', N'Anulata'))
);

-- 1.8 Monitorizare GPS in timp real
CREATE TABLE GpsTelemetry (
    TelemetryId INT IDENTITY(1,1) PRIMARY KEY,
    VehicleId INT NOT NULL FOREIGN KEY REFERENCES Vehicles(VehicleId),
    Latitude DECIMAL(9,6) NOT NULL,
    Longitude DECIMAL(9,6) NOT NULL,
    SpeedKmh DECIMAL(6,2) NOT NULL CHECK (SpeedKmh >= 0),
    HeadingDeg INT NOT NULL DEFAULT 0 CHECK (HeadingDeg BETWEEN 0 AND 360),
    LocationLabel NVARCHAR(150) NOT NULL,
    RecordedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);

-- 1.9 Alimentari si consum combustibil
CREATE TABLE FuelLogs (
    FuelLogId INT IDENTITY(1,1) PRIMARY KEY,
    VehicleId INT NOT NULL FOREIGN KEY REFERENCES Vehicles(VehicleId),
    DriverId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    OrderId INT NULL FOREIGN KEY REFERENCES TransportOrders(OrderId),
    RefuelDate DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Liters DECIMAL(8,2) NOT NULL CHECK (Liters > 0),
    PricePerLiter DECIMAL(8,2) NOT NULL CHECK (PricePerLiter > 0),
    TotalCost AS CAST(Liters * PricePerLiter AS DECIMAL(12,2)) PERSISTED,
    OdometerKm DECIMAL(12,1) NOT NULL CHECK (OdometerKm >= 0),
    DistanceSinceLastKm DECIMAL(10,1) NOT NULL CHECK (DistanceSinceLastKm > 0),
    StationName NVARCHAR(100) NOT NULL
);

-- 1.10 Mentenanta si revizii
CREATE TABLE MaintenanceRecords (
    MaintenanceId INT IDENTITY(1,1) PRIMARY KEY,
    VehicleId INT NOT NULL FOREIGN KEY REFERENCES Vehicles(VehicleId),
    ReportedByUserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    MaintenanceType NVARCHAR(30) NOT NULL
        CHECK (MaintenanceType IN (N'Revizie', N'Reparatie', N'DefectiuneTraseu', N'ITP')),
    Urgency NVARCHAR(20) NOT NULL DEFAULT N'Medie'
        CHECK (Urgency IN (N'Scazuta', N'Medie', N'Critica')),
    Description NVARCHAR(300) NOT NULL,
    ScheduledDate DATE NOT NULL,
    CompletedDate DATE NULL,
    CostRon DECIMAL(12,2) NOT NULL DEFAULT 0 CHECK (CostRon >= 0),
    Status NVARCHAR(20) NOT NULL DEFAULT N'Raportata'
        CHECK (Status IN (N'Raportata', N'Aprobata', N'InService', N'Finalizata', N'Respinsa')),
    ApprovedByUserId INT NULL FOREIGN KEY REFERENCES Users(UserId)
);

-- 1.11 Documente de transport (CMR, Avize, POD)
CREATE TABLE TransportDocuments (
    DocumentId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL FOREIGN KEY REFERENCES TransportOrders(OrderId),
    DocumentType NVARCHAR(25) NOT NULL CHECK (DocumentType IN (N'CMR', N'AvizInsotire', N'POD', N'Altele')),
    DocumentNumber NVARCHAR(50) NOT NULL,
    FilePath NVARCHAR(300) NULL,
    DeliveryNotes NVARCHAR(300) NULL,
    UploadedByUserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    UploadedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    IsValidated BIT NOT NULL DEFAULT 0,
    ValidatedByUserId INT NULL FOREIGN KEY REFERENCES Users(UserId)
);

-- 1.12 Timpi de conducere, odihna si pontaj (Tahograf)
CREATE TABLE DriverTimeLogs (
    TimeLogId INT IDENTITY(1,1) PRIMARY KEY,
    DriverId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    LogDate DATE NOT NULL,
    ShiftStart TIME NOT NULL,
    ShiftEnd TIME NULL,
    DrivingHours DECIMAL(4,2) NOT NULL CHECK (DrivingHours >= 0 AND DrivingHours <= 24),
    RestMinutes INT NOT NULL DEFAULT 0 CHECK (RestMinutes >= 0),
    Notes NVARCHAR(250) NULL,
    HasViolation BIT NOT NULL DEFAULT 0
);

-- 1.13 Incidente, accidente si amenzi
CREATE TABLE Incidents (
    IncidentId INT IDENTITY(1,1) PRIMARY KEY,
    VehicleId INT NOT NULL FOREIGN KEY REFERENCES Vehicles(VehicleId),
    DriverId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    OrderId INT NULL FOREIGN KEY REFERENCES TransportOrders(OrderId),
    IncidentType NVARCHAR(25) NOT NULL CHECK (IncidentType IN (N'Accident', N'Pana', N'Blocaj', N'Amenda')),
    IncidentDate DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Location NVARCHAR(150) NOT NULL,
    Description NVARCHAR(300) NOT NULL,
    FineOrDamageCostRon DECIMAL(12,2) NOT NULL DEFAULT 0 CHECK (FineOrDamageCostRon >= 0),
    InsuranceClaimStatus NVARCHAR(25) NOT NULL DEFAULT N'FaraDosar'
        CHECK (InsuranceClaimStatus IN (N'FaraDosar', N'Deschis', N'InEvaluare', N'Solutionat')),
    Status NVARCHAR(25) NOT NULL DEFAULT N'Nou'
        CHECK (Status IN (N'Nou', N'InInterventie', N'Rezolvat')),
    HandledByUserId INT NULL FOREIGN KEY REFERENCES Users(UserId)
);

-- 1.14 Cheltuieli de cursa si deconturi
CREATE TABLE TripExpenses (
    ExpenseId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL FOREIGN KEY REFERENCES TransportOrders(OrderId),
    DriverId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    ExpenseType NVARCHAR(25) NOT NULL CHECK (ExpenseType IN (N'TaxaDrum', N'Parcare', N'Diurna', N'Vigneta', N'Altele')),
    AmountRon DECIMAL(10,2) NOT NULL CHECK (AmountRon > 0),
    ReceiptNumber NVARCHAR(50) NOT NULL,
    ExpenseDate DATE NOT NULL,
    Status NVARCHAR(25) NOT NULL DEFAULT N'InAsteptare'
        CHECK (Status IN (N'InAsteptare', N'VerificatDispecer', N'Aprobat', N'Respins')),
    VerifiedByUserId INT NULL FOREIGN KEY REFERENCES Users(UserId),
    ApprovedByUserId INT NULL FOREIGN KEY REFERENCES Users(UserId)
);

-- 1.15 Facturi si incasari
CREATE TABLE Invoices (
    InvoiceId INT IDENTITY(1,1) PRIMARY KEY,
    InvoiceNumber NVARCHAR(30) NOT NULL UNIQUE,
    OrderId INT NOT NULL FOREIGN KEY REFERENCES TransportOrders(OrderId),
    ClientId INT NOT NULL FOREIGN KEY REFERENCES Clients(ClientId),
    IssueDate DATE NOT NULL,
    DueDate DATE NOT NULL,
    SubtotalRon DECIMAL(12,2) NOT NULL CHECK (SubtotalRon >= 0),
    VatAmountRon DECIMAL(12,2) NOT NULL CHECK (VatAmountRon >= 0),
    TotalAmountRon AS CAST(SubtotalRon + VatAmountRon AS DECIMAL(12,2)) PERSISTED,
    PaidAmountRon DECIMAL(12,2) NOT NULL DEFAULT 0 CHECK (PaidAmountRon >= 0),
    PaymentStatus NVARCHAR(25) NOT NULL DEFAULT N'Emisa'
        CHECK (PaymentStatus IN (N'Emisa', N'AchitataPartial', N'Achitata', N'Restanta')),
    IssuedByUserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId)
);

-- 1.16 Notificari si mesagerie interna
CREATE TABLE Notifications (
    NotificationId INT IDENTITY(1,1) PRIMARY KEY,
    SenderUserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    RecipientUserId INT NULL FOREIGN KEY REFERENCES Users(UserId),
    RecipientRoleId INT NULL FOREIGN KEY REFERENCES Roles(RoleId),
    Priority NVARCHAR(20) NOT NULL DEFAULT N'Normal'
        CHECK (Priority IN (N'Normal', N'Ridicata', N'Critica')),
    Title NVARCHAR(120) NOT NULL,
    Message NVARCHAR(500) NOT NULL,
    IsRead BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
GO

-- =============================================================================
-- 2. INDECSI PENTRU PERFORMANTA
-- =============================================================================
CREATE INDEX IX_TransportOrders_Status ON TransportOrders(Status);
CREATE INDEX IX_TransportOrders_Driver ON TransportOrders(AssignedDriverId);
CREATE INDEX IX_GpsTelemetry_VehicleTime ON GpsTelemetry(VehicleId, RecordedAt DESC);
CREATE INDEX IX_FuelLogs_VehicleDate ON FuelLogs(VehicleId, RefuelDate DESC);
CREATE INDEX IX_Notifications_Recipient ON Notifications(RecipientUserId, IsRead, CreatedAt DESC);
GO

-- =============================================================================
-- 3. TRIGGERE
-- =============================================================================

-- 3.1 Actualizare automata a statusului vehiculului la intrarea/iesirea din service
CREATE TRIGGER trg_Maintenance_SyncVehicleStatus
ON MaintenanceRecords
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE v
    SET v.Status = N'InService'
    FROM Vehicles v
    INNER JOIN inserted i ON v.VehicleId = i.VehicleId
    WHERE i.Status = N'InService';

    UPDATE v
    SET v.Status = N'Disponibil'
    FROM Vehicles v
    INNER JOIN inserted i ON v.VehicleId = i.VehicleId
    WHERE i.Status = N'Finalizata'
      AND v.Status = N'InService'
      AND NOT EXISTS (
          SELECT 1 FROM MaintenanceRecords m
          WHERE m.VehicleId = v.VehicleId AND m.Status = N'InService'
      );
END
GO

-- 3.2 Actualizare automata a flag-ului de restanta al clientului
CREATE TRIGGER trg_Invoices_SyncClientOverdue
ON Invoices
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH AffectedClients AS (
        SELECT ClientId FROM inserted
        UNION
        SELECT ClientId FROM deleted
    )
    UPDATE c
    SET c.HasOverdueBalance = CASE
        WHEN EXISTS (
            SELECT 1 FROM Invoices inv
            WHERE inv.ClientId = c.ClientId AND inv.PaymentStatus = N'Restanta'
        ) THEN 1 ELSE 0 END
    FROM Clients c
    INNER JOIN AffectedClients ac ON c.ClientId = ac.ClientId;
END
GO

-- 3.3 Detectie automata abateri tahograf (> 9h/zi sau pauza < 45 min la > 4.5h conduse)
CREATE TRIGGER trg_DriverTimeLogs_CheckViolation
ON DriverTimeLogs
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE d
    SET d.HasViolation = CASE
        WHEN d.DrivingHours > 9.0 OR (d.DrivingHours > 4.5 AND d.RestMinutes < 45) THEN 1
        ELSE 0
    END
    FROM DriverTimeLogs d
    INNER JOIN inserted i ON d.TimeLogId = i.TimeLogId;
END
GO

-- =============================================================================
-- 4. VIEW-URI PENTRU RAPORTARE SI KPI
-- =============================================================================

-- 4.1 Raport consum combustibil per vehicul
CREATE VIEW vw_FuelConsumptionReport
AS
SELECT
    v.VehicleId,
    v.PlateNumber,
    v.Brand + N' ' + v.Model AS VehicleName,
    v.FuelType,
    COUNT(f.FuelLogId) AS RefuelCount,
    ISNULL(SUM(f.Liters), 0) AS TotalLiters,
    ISNULL(SUM(f.DistanceSinceLastKm), 0) AS TotalDistanceKm,
    ISNULL(SUM(f.TotalCost), 0) AS TotalCostRon,
    CASE
        WHEN ISNULL(SUM(f.DistanceSinceLastKm), 0) > 0
        THEN CAST((SUM(f.Liters) / SUM(f.DistanceSinceLastKm)) * 100.0 AS DECIMAL(6,2))
        ELSE CAST(0 AS DECIMAL(6,2))
    END AS AvgConsumptionPer100Km
FROM Vehicles v
LEFT JOIN FuelLogs f ON v.VehicleId = f.VehicleId
GROUP BY v.VehicleId, v.PlateNumber, v.Brand, v.Model, v.FuelType;
GO

-- 4.2 Performanta soferi (KPI)
CREATE VIEW vw_DriverPerformanceKPI
AS
SELECT
    u.UserId AS DriverId,
    u.FullName AS DriverName,
    u.AvailabilityStatus,
    COUNT(DISTINCT o.OrderId) AS TotalOrders,
    COUNT(DISTINCT CASE WHEN o.Status IN (N'Livrata', N'GataDeFacturat', N'Facturata') THEN o.OrderId END) AS CompletedOrders,
    COUNT(DISTINCT CASE
        WHEN o.Status IN (N'Livrata', N'GataDeFacturat', N'Facturata')
         AND o.ActualDelivery IS NOT NULL
         AND o.ActualDelivery <= o.ScheduledDelivery
        THEN o.OrderId END) AS OnTimeOrders,
    (SELECT COUNT(*) FROM Incidents inc WHERE inc.DriverId = u.UserId) AS IncidentCount,
    ISNULL((SELECT SUM(dt.DrivingHours) FROM DriverTimeLogs dt WHERE dt.DriverId = u.UserId), 0) AS TotalDrivingHours,
    (SELECT COUNT(*) FROM DriverTimeLogs dt WHERE dt.DriverId = u.UserId AND dt.HasViolation = 1) AS TachographViolations
FROM Users u
INNER JOIN Roles r ON u.RoleId = r.RoleId
LEFT JOIN TransportOrders o ON o.AssignedDriverId = u.UserId
WHERE r.RoleName = N'Sofer'
GROUP BY u.UserId, u.FullName, u.AvailabilityStatus;
GO

-- 4.3 Profitabilitate per comanda
CREATE VIEW vw_OrderProfitability
AS
SELECT
    o.OrderId,
    o.OrderCode,
    c.CompanyName AS ClientName,
    o.Status,
    o.AgreedPriceRon AS RevenueRon,
    ISNULL((SELECT SUM(f.TotalCost) FROM FuelLogs f WHERE f.OrderId = o.OrderId), 0) AS FuelCostRon,
    ISNULL((SELECT SUM(e.AmountRon) FROM TripExpenses e WHERE e.OrderId = o.OrderId AND e.Status = N'Aprobat'), 0) AS ApprovedExpensesRon,
    o.AgreedPriceRon
        - ISNULL((SELECT SUM(f.TotalCost) FROM FuelLogs f WHERE f.OrderId = o.OrderId), 0)
        - ISNULL((SELECT SUM(e.AmountRon) FROM TripExpenses e WHERE e.OrderId = o.OrderId AND e.Status = N'Aprobat'), 0) AS NetProfitRon
FROM TransportOrders o
INNER JOIN Clients c ON o.ClientId = c.ClientId;
GO

-- =============================================================================
-- 5. PROCEDURI STOCATE CU TRANZACTII
-- =============================================================================

-- 5.1 Alocare comanda catre sofer si vehicul cu validari si tranzactie
CREATE PROCEDURE sp_AssignOrderToDriver
    @OrderId INT,
    @DriverId INT,
    @VehicleId INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM TransportOrders WHERE OrderId = @OrderId AND Status IN (N'Noua', N'Alocata'))
            THROW 50001, N'Comanda nu exista sau nu poate fi alocata in starea curenta.', 1;

        IF NOT EXISTS (SELECT 1 FROM Vehicles WHERE VehicleId = @VehicleId AND Status = N'Disponibil')
            THROW 50002, N'Vehiculul selectat nu este disponibil (este in cursa sau in service).', 1;

        DECLARE @HoursToday DECIMAL(4,2) = ISNULL((
            SELECT SUM(DrivingHours) FROM DriverTimeLogs
            WHERE DriverId = @DriverId AND LogDate = CAST(GETDATE() AS DATE)
        ), 0);

        IF @HoursToday >= 9.0
            THROW 50003, N'Soferul a atins limita legala de 9 ore conduse astazi.', 1;

        UPDATE TransportOrders
        SET AssignedDriverId = @DriverId,
            AssignedVehicleId = @VehicleId,
            Status = N'Alocata'
        WHERE OrderId = @OrderId;

        UPDATE Vehicles SET Status = N'InCursa' WHERE VehicleId = @VehicleId;
        UPDATE Users SET AvailabilityStatus = N'InCursa' WHERE UserId = @DriverId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- 5.2 Emitere factura cu TVA 19% intr-o tranzactie
CREATE PROCEDURE sp_CreateInvoiceForOrder
    @OrderId INT,
    @IssuedByUserId INT,
    @DueDays INT = 30
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @ClientId INT, @Price DECIMAL(12,2), @Status NVARCHAR(25);
        SELECT @ClientId = ClientId, @Price = AgreedPriceRon, @Status = Status
        FROM TransportOrders WHERE OrderId = @OrderId;

        IF @ClientId IS NULL
            THROW 50010, N'Comanda nu exista.', 1;

        IF EXISTS (SELECT 1 FROM Invoices WHERE OrderId = @OrderId)
            THROW 50011, N'Exista deja o factura emisa pentru aceasta comanda.', 1;

        DECLARE @NextNum INT = ISNULL((SELECT MAX(InvoiceId) FROM Invoices), 0) + 1;
        DECLARE @InvNo NVARCHAR(30) = CONCAT(N'FAC-2026-', RIGHT('0000' + CAST(@NextNum AS VARCHAR(10)), 4));
        DECLARE @Vat DECIMAL(12,2) = ROUND(@Price * 0.19, 2);

        INSERT INTO Invoices (InvoiceNumber, OrderId, ClientId, IssueDate, DueDate, SubtotalRon, VatAmountRon, PaidAmountRon, PaymentStatus, IssuedByUserId)
        VALUES (@InvNo, @OrderId, @ClientId, CAST(GETDATE() AS DATE), DATEADD(DAY, @DueDays, CAST(GETDATE() AS DATE)), @Price, @Vat, 0, N'Emisa', @IssuedByUserId);

        UPDATE TransportOrders SET Status = N'Facturata' WHERE OrderId = @OrderId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- =============================================================================
-- 6. DATE INITIALE (SEED DATA) PENTRU DEMO IMEDIAT
-- Parole demo:
--   manager  / manager123
--   dispecer / dispecer123
--   sofer1   / sofer123
--   sofer2   / sofer123
--   sofer3   / sofer123
-- =============================================================================

INSERT INTO Roles (RoleName) VALUES (N'Manager'), (N'Dispecer'), (N'Sofer');

INSERT INTO Users (Username, PasswordHash, FullName, Email, Phone, RoleId, IsActive, LicenseNumber, LicenseExpiry, AvailabilityStatus)
VALUES
(N'manager',  CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'manager123'), 2),  N'Done Cristian',   N'cristian.done@translog.ro',  N'0721000111', 1, 1, NULL, NULL, N'Liber'),
(N'dispecer', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'dispecer123'), 2), N'Ghiorghe Cosmin', N'cosmin.ghiorghe@translog.ro', N'0722000222', 2, 1, NULL, NULL, N'Liber'),
(N'sofer1',   CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'sofer123'), 2),    N'Rus Stefan',      N'stefan.rus@translog.ro',     N'0723000333', 3, 1, N'B-CE-991201', '2028-06-15', N'InCursa'),
(N'sofer2',   CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'sofer123'), 2),    N'Popescu Andrei',  N'andrei.popescu@translog.ro', N'0724000444', 3, 1, N'CJ-CE-445120', '2027-11-20', N'InCursa'),
(N'sofer3',   CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'sofer123'), 2),    N'Ionescu Mihai',   N'mihai.ionescu@translog.ro',  N'0725000555', 3, 1, N'TM-CE-778310', '2027-02-10', N'Liber');

INSERT INTO Vehicles (PlateNumber, Brand, Model, ManufactureYear, CapacityKg, FuelType, Status, CurrentOdometerKm, ItpExpiry, RcaExpiry, CascoExpiry, RovinietaExpiry)
VALUES
(N'B-101-TRN', N'Volvo',    N'FH 500',      2022, 22000, N'Motorina', N'InCursa',    184520.5, '2027-04-15', '2027-03-01', '2027-03-01', '2027-01-20'),
(N'B-202-TRN', N'Scania',   N'R450',        2021, 20000, N'Motorina', N'InCursa',    245110.0, '2027-01-12', '2027-05-10', '2027-05-10', '2027-02-15'),
(N'CJ-303-TRN', N'Mercedes', N'Actros 1848', 2023, 24000, N'Motorina', N'Disponibil',  92300.0, '2027-09-30', '2027-08-22', '2027-08-22', '2027-06-01'),
(N'TM-404-TRN', N'MAN',      N'TGX 18.510',  2020, 22000, N'Motorina', N'InService',  312800.0, '2027-01-05', '2027-01-10', NULL,         '2026-12-30');

INSERT INTO Clients (CompanyName, Cui, ContactPerson, Phone, Email, Address, HasOverdueBalance)
VALUES
(N'Dedeman Logistica SRL',   N'RO12345678', N'Marin Elena',   N'0731111222', N'logistica@dedeman-demo.ro',  N'Sos. Centura 45, Bucuresti', 0),
(N'Altex Distribution SA',   N'RO23456789', N'Stan Vlad',     N'0732222333', N'transport@altex-demo.ro',    N'Str. Industriala 12, Cluj-Napoca', 0),
(N'Carpathian Foods SRL',    N'RO34567890', N'Dumitru Ioana', N'0733333444', N'comenzi@carpathian-demo.ro', N'Calea Sagului 88, Timisoara', 1);

INSERT INTO TransportOrders (OrderCode, ClientId, AssignedDriverId, AssignedVehicleId, OriginAddress, DestinationAddress, CargoDescription, WeightKg, ScheduledPickup, ScheduledDelivery, ActualDelivery, Status, AgreedPriceRon, CreatedByUserId)
VALUES
(N'CMD-2026-001', 1, 3, 1, N'Bucuresti - Depozit Nord', N'Cluj-Napoca - Parc Industrial', N'Materiale de constructii paletizate', 18500, DATEADD(DAY, -1, SYSDATETIME()), DATEADD(HOUR, 6, SYSDATETIME()), NULL, N'InTranzit', 5400.00, 2),
(N'CMD-2026-002', 2, 4, 2, N'Cluj-Napoca - Hub Central', N'Timisoara - Depozit Vest',     N'Electrocasnice si IT',               12200, DATEADD(HOUR, -5, SYSDATETIME()), DATEADD(HOUR, 4, SYSDATETIME()), NULL, N'InTranzit', 4100.00, 2),
(N'CMD-2026-003', 3, 5, 3, N'Timisoara - Fabrica Sud',  N'Bucuresti - Centru Logistic',   N'Produse alimentare neperisabile',    16000, DATEADD(DAY, -5, SYSDATETIME()), DATEADD(DAY, -4, SYSDATETIME()), DATEADD(DAY, -4, SYSDATETIME()), N'Facturata', 6200.00, 2),
(N'CMD-2026-004', 1, 3, 1, N'Bucuresti - Depozit Sud',  N'Iasi - Zona Industriala',       N'Echipamente sanitare',               14000, DATEADD(DAY, -8, SYSDATETIME()), DATEADD(DAY, -7, SYSDATETIME()), DATEADD(DAY, -7, SYSDATETIME()), N'GataDeFacturat', 4850.00, 2),
(N'CMD-2026-005', 2, NULL, NULL, N'Brasov - Depozit Est', N'Constanta - Port Sud',        N'Componente electronice',              9500, DATEADD(DAY, 1, SYSDATETIME()),  DATEADD(DAY, 2, SYSDATETIME()),  NULL, N'Noua', 5100.00, 2);

INSERT INTO Routes (OrderId, RouteName, StartCity, EndCity, Waypoints, EstimatedDistanceKm, EstimatedDurationHours, PlannedDeparture, PlannedArrival, RouteStatus)
VALUES
(1, N'Bucuresti - Cluj (DN1 / A1)',     N'Bucuresti',   N'Cluj-Napoca', N'Ploiesti - Brasov - Sibiu - Sebes', 448.0, 7.5, DATEADD(DAY, -1, SYSDATETIME()), DATEADD(HOUR, 6, SYSDATETIME()), N'Activa'),
(2, N'Cluj - Timisoara (A1)',           N'Cluj-Napoca', N'Timisoara',   N'Alba Iulia - Deva - Lugoj',         318.0, 4.8, DATEADD(HOUR, -5, SYSDATETIME()), DATEADD(HOUR, 4, SYSDATETIME()), N'Activa'),
(3, N'Timisoara - Bucuresti (A1)',      N'Timisoara',   N'Bucuresti',   N'Deva - Sibiu - Pitesti',            545.0, 8.2, DATEADD(DAY, -5, SYSDATETIME()), DATEADD(DAY, -4, SYSDATETIME()), N'Finalizata'),
(5, N'Brasov - Constanta (DN1A / A2)',  N'Brasov',      N'Constanta',   N'Ploiesti - Bucuresti - Fetesti',    395.0, 6.0, DATEADD(DAY, 1, SYSDATETIME()),  DATEADD(DAY, 2, SYSDATETIME()),  N'Planificata');

INSERT INTO GpsTelemetry (VehicleId, Latitude, Longitude, SpeedKmh, HeadingDeg, LocationLabel, RecordedAt)
VALUES
(1, 45.798327, 24.125583, 82.5, 315, N'A1 Sibiu Vest - Km 245',          DATEADD(MINUTE, -3, SYSDATETIME())),
(2, 45.875120, 22.900830, 86.0, 260, N'A1 Deva - Directia Timisoara',    DATEADD(MINUTE, -2, SYSDATETIME())),
(3, 46.771210, 23.623635,  0.0,   0, N'Baza Cluj-Napoca (Stationat)',    DATEADD(MINUTE, -10, SYSDATETIME())),
(4, 45.748872, 21.208679,  0.0,   0, N'Service MAN Timisoara',           DATEADD(HOUR, -2, SYSDATETIME()));

INSERT INTO FuelLogs (VehicleId, DriverId, OrderId, RefuelDate, Liters, PricePerLiter, OdometerKm, DistanceSinceLastKm, StationName)
VALUES
(1, 3, 1, DATEADD(DAY, -1, SYSDATETIME()), 145.0, 7.45, 184100.0, 460.0, N'OMV Pitesti A1'),
(1, 3, 4, DATEADD(DAY, -8, SYSDATETIME()), 132.0, 7.39, 183640.0, 410.0, N'Petrom Buzau'),
(2, 4, 2, DATEADD(HOUR, -6, SYSDATETIME()), 110.0, 7.48, 244800.0, 350.0, N'MOL Turda'),
(3, 5, 3, DATEADD(DAY, -5, SYSDATETIME()), 168.0, 7.42,  92300.0, 545.0, N'Rompetrol Sibiu');

INSERT INTO MaintenanceRecords (VehicleId, ReportedByUserId, MaintenanceType, Urgency, Description, ScheduledDate, CompletedDate, CostRon, Status, ApprovedByUserId)
VALUES
(4, 5, N'Reparatie',        N'Critica', N'Inlocuire kit ambreiaj si verificare sistem franare', CAST(DATEADD(DAY, -2, GETDATE()) AS DATE), NULL, 4850.00, N'InService', 1),
(1, 3, N'Revizie',          N'Medie',   N'Revizie periodica 185.000 km (ulei + filtre)',        CAST(DATEADD(DAY, 5, GETDATE()) AS DATE),  NULL, 1950.00, N'Aprobata',  1),
(2, 4, N'DefectiuneTraseu', N'Medie',   N'Senzor presiune anvelopa punte spate stanga',         CAST(GETDATE() AS DATE),                   NULL,  620.00, N'Raportata', NULL);

INSERT INTO TransportDocuments (OrderId, DocumentType, DocumentNumber, FilePath, DeliveryNotes, UploadedByUserId, IsValidated, ValidatedByUserId)
VALUES
(1, N'CMR', N'CMR-2026-001', N'\\docs\cmr_001.pdf', N'Marfa sigilata conform avizului',             2, 1, 2),
(3, N'POD', N'POD-2026-003', N'\\docs\pod_003.pdf', N'Livrat integral, fara deteriorari, semnat',   5, 1, 2),
(4, N'POD', N'POD-2026-004', N'\\docs\pod_004.pdf', N'Predat la rampa 3, asteapta validare finala', 3, 0, NULL);

INSERT INTO DriverTimeLogs (DriverId, LogDate, ShiftStart, ShiftEnd, DrivingHours, RestMinutes, Notes)
VALUES
(3, CAST(GETDATE() AS DATE), '06:00', '13:30', 6.50, 60, N'Cursa CMD-2026-001 spre Cluj'),
(4, CAST(GETDATE() AS DATE), '07:00', '12:00', 4.50, 45, N'Cursa CMD-2026-002 spre Timisoara'),
(5, CAST(DATEADD(DAY, -1, GETDATE()) AS DATE), '05:30', '16:30', 9.50, 45, N'Depasire 30 min din cauza blocajului Valea Oltului');

INSERT INTO Incidents (VehicleId, DriverId, OrderId, IncidentType, IncidentDate, Location, Description, FineOrDamageCostRon, InsuranceClaimStatus, Status, HandledByUserId)
VALUES
(1, 3, 1, N'Blocaj', DATEADD(HOUR, -3, SYSDATETIME()), N'DN7 Valea Oltului - Calimanesti', N'Lucrari carosabil, intarziere estimata 40 minute', 0.00, N'FaraDosar', N'InInterventie', 2),
(2, 4, 2, N'Amenda', DATEADD(DAY, -3, SYSDATETIME()),  N'DN1 Sebes',                       N'Depasire viteza cu 12 km/h in localitate',         580.00, N'FaraDosar', N'Rezolvat', 1);

INSERT INTO TripExpenses (OrderId, DriverId, ExpenseType, AmountRon, ReceiptNumber, ExpenseDate, Status, VerifiedByUserId, ApprovedByUserId)
VALUES
(1, 3, N'Parcare',  85.00, N'BON-8821', CAST(GETDATE() AS DATE), N'VerificatDispecer', 2, NULL),
(1, 3, N'Diurna',  150.00, N'DIU-104',  CAST(GETDATE() AS DATE), N'InAsteptare',       NULL, NULL),
(3, 5, N'TaxaDrum', 120.00, N'TAX-550', CAST(DATEADD(DAY, -4, GETDATE()) AS DATE), N'Aprobat', 2, 1),
(4, 3, N'Parcare',  65.00, N'BON-7740', CAST(DATEADD(DAY, -7, GETDATE()) AS DATE), N'Aprobat', 2, 1);

INSERT INTO Invoices (InvoiceNumber, OrderId, ClientId, IssueDate, DueDate, SubtotalRon, VatAmountRon, PaidAmountRon, PaymentStatus, IssuedByUserId)
VALUES
(N'FAC-2026-0001', 3, 3, CAST(DATEADD(DAY, -35, GETDATE()) AS DATE), CAST(DATEADD(DAY, -5, GETDATE()) AS DATE), 6200.00, 1178.00, 2000.00, N'Restanta', 1);

INSERT INTO Notifications (SenderUserId, RecipientUserId, RecipientRoleId, Priority, Title, Message, IsRead)
VALUES
(2, 3, NULL, N'Ridicata', N'Actualizare ruta CMD-2026-001', N'Evita intrarea prin centrul Sibiului, foloseste centura A1.', 0),
(1, NULL, NULL, N'Normal', N'Anunt general flota', N'Toate deconturile lunii trebuie incarcate pana pe data de 28.', 0),
(2, 1, NULL, N'Critica',  N'Alerta documente TM-404-TRN', N'Rovinieta si ITP pentru TM-404-TRN expira in curand!', 0);
GO
