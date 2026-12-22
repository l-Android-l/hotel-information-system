-- ============================================================
--  ИС «Гостиница» — скрипт создания базы данных SQL Server
--  Версия 2.0: гости, брони, журнал действий, индексы, CHECK.
--
--  Скрипт идемпотентен: его можно запускать повторно на существующей
--  базе — недостающие таблицы, колонки и индексы будут добавлены,
--  демо-данные не продублируются.
--
--  Как запустить (SSMS или sqlcmd):
--    sqlcmd -S <имя_сервера> -E -f 65001 -i create_database.sql
--  или откройте файл в SQL Server Management Studio и нажмите F5.
--
--  База создаётся с именем [Тест] (см. строку подключения
--  «ТестEntities» в Гостиница/App.config).
--  Данные ниже — демонстрационные (вымышленные ФИО и пароли),
--  они нужны только для первого запуска и скриншотов.
-- ============================================================

IF DB_ID(N'Тест') IS NULL
BEGIN
    CREATE DATABASE [Тест];
END
GO

USE [Тест];
GO

-- ---------- Справочники ----------
IF OBJECT_ID(N'dbo.Должности', N'U') IS NULL
CREATE TABLE dbo.Должности (
    Id           INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Наименование NVARCHAR(100) NOT NULL,
    RoleCode     NVARCHAR(20) NULL
);
GO

-- Роль для разграничения доступа (v2). Добавляется и в существующую базу.
IF COL_LENGTH(N'dbo.Должности', N'RoleCode') IS NULL
    ALTER TABLE dbo.Должности ADD RoleCode NVARCHAR(20) NULL;
GO

IF OBJECT_ID(N'dbo.СтатусыКомнат', N'U') IS NULL
CREATE TABLE dbo.СтатусыКомнат (
    Id           INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Наименование NVARCHAR(100) NOT NULL
);

IF OBJECT_ID(N'dbo.Состояния', N'U') IS NULL
CREATE TABLE dbo.Состояния (
    Id           INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Наименование NVARCHAR(100) NOT NULL
);

IF OBJECT_ID(N'dbo.ТипыОбслуживания', N'U') IS NULL
CREATE TABLE dbo.ТипыОбслуживания (
    Id           INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Наименование NVARCHAR(100) NOT NULL
);
GO

-- ---------- Основные таблицы ----------
IF OBJECT_ID(N'dbo.Сотрудники', N'U') IS NULL
CREATE TABLE dbo.Сотрудники (
    Id           INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ФИО          NVARCHAR(200) NOT NULL,
    PositionId   INT NULL,
    Login        NVARCHAR(100) NOT NULL,
    PasswordHash VARBINARY(256) NOT NULL,
    HireDate     DATE NOT NULL,
    FireDate     DATE NULL,
    Фото         VARBINARY(MAX) NULL,
    CONSTRAINT FK_Сотрудники_Должности FOREIGN KEY (PositionId) REFERENCES dbo.Должности (Id)
);
GO

-- Аватар сотрудника (v2.0.2): добавляется и к уже существующим базам
IF COL_LENGTH(N'dbo.Сотрудники', N'Фото') IS NULL
    ALTER TABLE dbo.Сотрудники ADD Фото VARBINARY(MAX) NULL;
GO

IF OBJECT_ID(N'dbo.Комнаты', N'U') IS NULL
CREATE TABLE dbo.Комнаты (
    Id          INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    RoomNumber  NVARCHAR(10) NOT NULL,
    Floor       INT NOT NULL,
    StatusId    INT NOT NULL,
    Capacity    INT NULL,
    Description NVARCHAR(MAX) NULL,
    PricePerNight DECIMAL(10,2) NULL,
    CONSTRAINT FK_Комнаты_Статусы FOREIGN KEY (StatusId) REFERENCES dbo.СтатусыКомнат (Id)
);

-- Стоимость ночи в номере (v2, для отчётов о выручке)
IF COL_LENGTH(N'dbo.Комнаты', N'PricePerNight') IS NULL
    ALTER TABLE dbo.Комнаты ADD PricePerNight DECIMAL(10,2) NULL;
GO

IF OBJECT_ID(N'dbo.Обслуживание', N'U') IS NULL
CREATE TABLE dbo.Обслуживание (
    Id           INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    RoomId       INT NOT NULL,
    EmployeeId   INT NOT NULL,
    ServiceDate  DATETIME2(3) NOT NULL,
    TypeId       INT NOT NULL,
    Notes        NVARCHAR(MAX) NULL,
    CONSTRAINT FK_Обслуживание_Комнаты FOREIGN KEY (RoomId) REFERENCES dbo.Комнаты (Id),
    CONSTRAINT FK_Обслуживание_Сотрудники FOREIGN KEY (EmployeeId) REFERENCES dbo.Сотрудники (Id),
    CONSTRAINT FK_Обслуживание_Типы FOREIGN KEY (TypeId) REFERENCES dbo.ТипыОбслуживания (Id)
);

IF OBJECT_ID(N'dbo.Склад', N'U') IS NULL
CREATE TABLE dbo.Склад (
    Id           INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    RoomId       INT NULL,
    Наименование NVARCHAR(200) NOT NULL,
    ReceivedDate DATE NOT NULL,
    Тип          NVARCHAR(100) NOT NULL,
    Quantity     INT NOT NULL,
    ConditionId  INT NULL,
    Price        DECIMAL(10,2) NULL,
    CONSTRAINT FK_Склад_Комнаты FOREIGN KEY (RoomId) REFERENCES dbo.Комнаты (Id),
    CONSTRAINT FK_Склад_Состояния FOREIGN KEY (ConditionId) REFERENCES dbo.Состояния (Id)
);
GO

-- ---------- Гости и брони (v2) ----------
IF OBJECT_ID(N'dbo.Гости', N'U') IS NULL
CREATE TABLE dbo.Гости (
    Id              INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ФИО             NVARCHAR(200) NOT NULL,
    Phone           NVARCHAR(30) NULL,
    Email           NVARCHAR(120) NULL,
    Passport        NVARCHAR(30) NULL,
    BirthDate       DATE NULL,
    Notes           NVARCHAR(500) NULL,
    CreatedAt       DATETIME2(3) NOT NULL CONSTRAINT DF_Гости_CreatedAt DEFAULT SYSDATETIME()
);

IF OBJECT_ID(N'dbo.Брони', N'U') IS NULL
CREATE TABLE dbo.Брони (
    Id            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    GuestId       INT NOT NULL,
    RoomId        INT NOT NULL,
    CheckInDate   DATE NOT NULL,
    CheckOutDate  DATE NOT NULL,
    Status        NVARCHAR(20) NOT NULL,   -- booked / active / closed / cancelled
    GuestsCount   INT NOT NULL CONSTRAINT DF_Брони_GuestsCount DEFAULT 1,
    Notes         NVARCHAR(500) NULL,
    CreatedAt     DATETIME2(3) NOT NULL CONSTRAINT DF_Брони_CreatedAt DEFAULT SYSDATETIME(),
    CreatedBy     INT NULL,
    CONSTRAINT FK_Брони_Гости FOREIGN KEY (GuestId) REFERENCES dbo.Гости (Id),
    CONSTRAINT FK_Брони_Комнаты FOREIGN KEY (RoomId) REFERENCES dbo.Комнаты (Id),
    CONSTRAINT FK_Брони_Сотрудники FOREIGN KEY (CreatedBy) REFERENCES dbo.Сотрудники (Id),
    CONSTRAINT CK_Брони_Даты CHECK (CheckOutDate > CheckInDate),
    CONSTRAINT CK_Брони_Гостей CHECK (GuestsCount > 0),
    CONSTRAINT CK_Брони_Статус CHECK (Status IN (N'booked', N'active', N'closed', N'cancelled'))
);

IF OBJECT_ID(N'dbo.AuditLog', N'U') IS NULL
CREATE TABLE dbo.AuditLog (
    Id         BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    TableName  NVARCHAR(100) NOT NULL,
    RecordId   NVARCHAR(50) NULL,
    Action     NVARCHAR(20) NOT NULL,      -- INSERT / UPDATE / DELETE / LOGIN
    ChangedBy  NVARCHAR(200) NULL,
    ChangedAt  DATETIME2(3) NOT NULL CONSTRAINT DF_AuditLog_ChangedAt DEFAULT SYSDATETIME(),
    Details    NVARCHAR(1000) NULL
);

-- ---------- Настройки отеля (v2) ----------
IF OBJECT_ID(N'dbo.Настройки', N'U') IS NULL
CREATE TABLE dbo.Настройки (
    Ключ     NVARCHAR(50) NOT NULL PRIMARY KEY,
    Значение NVARCHAR(400) NULL
);
GO

-- ---------- Ограничения целостности (v2) ----------
IF OBJECT_ID(N'dbo.CK_Комнаты_Capacity', N'C') IS NULL
    ALTER TABLE dbo.Комнаты ADD CONSTRAINT CK_Комнаты_Capacity CHECK (Capacity IS NULL OR Capacity > 0);

IF OBJECT_ID(N'dbo.CK_Комнаты_Floor', N'C') IS NULL
    ALTER TABLE dbo.Комнаты ADD CONSTRAINT CK_Комнаты_Floor CHECK (Floor > 0);

IF OBJECT_ID(N'dbo.CK_Комнаты_Price', N'C') IS NULL
    ALTER TABLE dbo.Комнаты ADD CONSTRAINT CK_Комнаты_Price CHECK (PricePerNight IS NULL OR PricePerNight >= 0);

IF OBJECT_ID(N'dbo.CK_Склад_Quantity', N'C') IS NULL
    ALTER TABLE dbo.Склад ADD CONSTRAINT CK_Склад_Quantity CHECK (Quantity >= 0);

IF OBJECT_ID(N'dbo.CK_Склад_Price', N'C') IS NULL
    ALTER TABLE dbo.Склад ADD CONSTRAINT CK_Склад_Price CHECK (Price IS NULL OR Price >= 0);
GO

-- ---------- Индексы (v2) ----------
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Комнаты_RoomNumber' AND object_id = OBJECT_ID(N'dbo.Комнаты'))
    CREATE UNIQUE INDEX UX_Комнаты_RoomNumber ON dbo.Комнаты (RoomNumber);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Комнаты_StatusId' AND object_id = OBJECT_ID(N'dbo.Комнаты'))
    CREATE INDEX IX_Комнаты_StatusId ON dbo.Комнаты (StatusId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Сотрудники_Login' AND object_id = OBJECT_ID(N'dbo.Сотрудники'))
    CREATE UNIQUE INDEX UX_Сотрудники_Login ON dbo.Сотрудники (Login);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Обслуживание_RoomId' AND object_id = OBJECT_ID(N'dbo.Обслуживание'))
    CREATE INDEX IX_Обслуживание_RoomId ON dbo.Обслуживание (RoomId, ServiceDate DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Обслуживание_EmployeeId' AND object_id = OBJECT_ID(N'dbo.Обслуживание'))
    CREATE INDEX IX_Обслуживание_EmployeeId ON dbo.Обслуживание (EmployeeId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Обслуживание_TypeId' AND object_id = OBJECT_ID(N'dbo.Обслуживание'))
    CREATE INDEX IX_Обслуживание_TypeId ON dbo.Обслуживание (TypeId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Склад_RoomId' AND object_id = OBJECT_ID(N'dbo.Склад'))
    CREATE INDEX IX_Склад_RoomId ON dbo.Склад (RoomId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Склад_Наименование' AND object_id = OBJECT_ID(N'dbo.Склад'))
    CREATE INDEX IX_Склад_Наименование ON dbo.Склад (Наименование);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Брони_RoomId' AND object_id = OBJECT_ID(N'dbo.Брони'))
    CREATE INDEX IX_Брони_RoomId ON dbo.Брони (RoomId, CheckInDate, CheckOutDate);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Брони_GuestId' AND object_id = OBJECT_ID(N'dbo.Брони'))
    CREATE INDEX IX_Брони_GuestId ON dbo.Брони (GuestId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Брони_Status' AND object_id = OBJECT_ID(N'dbo.Брони'))
    CREATE INDEX IX_Брони_Status ON dbo.Брони (Status);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Гости_ФИО' AND object_id = OBJECT_ID(N'dbo.Гости'))
    CREATE INDEX IX_Гости_ФИО ON dbo.Гости (ФИО);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Гости_Phone' AND object_id = OBJECT_ID(N'dbo.Гости'))
    CREATE INDEX IX_Гости_Phone ON dbo.Гости (Phone);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLog_ChangedAt' AND object_id = OBJECT_ID(N'dbo.AuditLog'))
    CREATE INDEX IX_AuditLog_ChangedAt ON dbo.AuditLog (ChangedAt DESC);
GO

-- ============================================================
--  Демонстрационные данные (вымышленные)
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Должности)
BEGIN
    SET IDENTITY_INSERT dbo.Должности ON;
    INSERT INTO dbo.Должности (Id, Наименование, RoleCode) VALUES
        (1, N'Администратор',           N'admin'),
        (2, N'Горничная',               N'maid'),
        (3, N'Менеджер по бронированию',N'manager'),
        (4, N'Техник',                  N'tech'),
        (5, N'Кладовщик',               N'storekeeper');
    SET IDENTITY_INSERT dbo.Должности OFF;
END
GO

-- Роли для уже существующей базы
UPDATE dbo.Должности SET RoleCode = N'admin'       WHERE RoleCode IS NULL AND Наименование = N'Администратор';
UPDATE dbo.Должности SET RoleCode = N'maid'        WHERE RoleCode IS NULL AND Наименование = N'Горничная';
UPDATE dbo.Должности SET RoleCode = N'manager'     WHERE RoleCode IS NULL AND Наименование = N'Менеджер по бронированию';
UPDATE dbo.Должности SET RoleCode = N'tech'        WHERE RoleCode IS NULL AND Наименование = N'Техник';
UPDATE dbo.Должности SET RoleCode = N'storekeeper' WHERE RoleCode IS NULL AND Наименование = N'Кладовщик';
GO

IF NOT EXISTS (SELECT 1 FROM dbo.СтатусыКомнат)
BEGIN
    SET IDENTITY_INSERT dbo.СтатусыКомнат ON;
    INSERT INTO dbo.СтатусыКомнат (Id, Наименование) VALUES
        (1, N'Свободен'),
        (2, N'Занят'),
        (3, N'На уборке'),
        (4, N'Ремонт'),
        (5, N'Забронирован');
    SET IDENTITY_INSERT dbo.СтатусыКомнат OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Состояния)
BEGIN
    SET IDENTITY_INSERT dbo.Состояния ON;
    INSERT INTO dbo.Состояния (Id, Наименование) VALUES
        (1, N'Новое'),
        (2, N'Хорошее'),
        (3, N'Требует ремонта'),
        (4, N'Сломано');
    SET IDENTITY_INSERT dbo.Состояния OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.ТипыОбслуживания)
BEGIN
    SET IDENTITY_INSERT dbo.ТипыОбслуживания ON;
    INSERT INTO dbo.ТипыОбслуживания (Id, Наименование) VALUES
        (1, N'Уборка номера'),
        (2, N'Ремонт'),
        (3, N'Замена белья'),
        (4, N'Техническое обслуживание'),
        (5, N'Генеральная уборка');
    SET IDENTITY_INSERT dbo.ТипыОбслуживания OFF;
END
GO

-- Пароли хранятся как SHA-256 от пароля (v2). Демо-учётки:
--   admin      -> admin123
--   manager    -> manager123
--   housekeep  -> clean123
--   tech       -> tech123
--   booking    -> booking123
--   sklad      -> sklad123
IF NOT EXISTS (SELECT 1 FROM dbo.Сотрудники)
BEGIN
    SET IDENTITY_INSERT dbo.Сотрудники ON;
    INSERT INTO dbo.Сотрудники (Id, ФИО, PositionId, Login, PasswordHash, HireDate, FireDate) VALUES
        (1, N'Иванова Анна Сергеевна',     1, N'admin',    HASHBYTES('SHA2_256', CAST(N'admin123' AS VARCHAR(100))),   '2024-03-01', NULL),
        (2, N'Петров Дмитрий Алексеевич',  3, N'manager',  HASHBYTES('SHA2_256', CAST(N'manager123' AS VARCHAR(100))), '2023-09-15', NULL),
        (3, N'Смирнова Елена Викторовна',  2, N'housekeep',HASHBYTES('SHA2_256', CAST(N'clean123' AS VARCHAR(100))),   '2024-06-10', NULL),
        (4, N'Кузнецов Игорь Павлович',    4, N'tech',     HASHBYTES('SHA2_256', CAST(N'tech123' AS VARCHAR(100))),    '2022-11-21', NULL),
        (5, N'Соколова Мария Андреевна',   3, N'booking',  HASHBYTES('SHA2_256', CAST(N'booking123' AS VARCHAR(100))), '2025-01-13', NULL),
        (6, N'Морозов Павел Олегович',     5, N'sklad',    HASHBYTES('SHA2_256', CAST(N'sklad123' AS VARCHAR(100))),   '2024-02-05', NULL);
    SET IDENTITY_INSERT dbo.Сотрудники OFF;
END
GO

-- Обновление старых демо-паролей (UTF-8-байты) до SHA-256 от UTF-8.
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'admin123' AS VARCHAR(100)))   WHERE Login = N'admin'     AND PasswordHash = 0x61646D696E313233;
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'manager123' AS VARCHAR(100))) WHERE Login = N'manager'   AND PasswordHash = 0x6D616E61676572313233;
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'clean123' AS VARCHAR(100)))   WHERE Login = N'housekeep' AND PasswordHash = 0x636C65616E313233;
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'tech123' AS VARCHAR(100)))    WHERE Login = N'tech'      AND PasswordHash = 0x74656368313233;
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'booking123' AS VARCHAR(100))) WHERE Login = N'booking'   AND PasswordHash = 0x626F6F6B696E67313233;
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'sklad123' AS VARCHAR(100)))   WHERE Login = N'sklad'     AND PasswordHash = 0x736B6C6164313233;
-- Исправление ранней версии демо-данных: хеш считался от UTF-16 (nvarchar),
-- а приложение считает SHA-256 от UTF-8; менеджер был привязан к должности администратора.
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'admin123' AS VARCHAR(100)))   WHERE Login = N'admin'     AND PasswordHash = HASHBYTES('SHA2_256', N'admin123');
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'manager123' AS VARCHAR(100))) WHERE Login = N'manager'   AND PasswordHash = HASHBYTES('SHA2_256', N'manager123');
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'clean123' AS VARCHAR(100)))   WHERE Login = N'housekeep' AND PasswordHash = HASHBYTES('SHA2_256', N'clean123');
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'tech123' AS VARCHAR(100)))    WHERE Login = N'tech'      AND PasswordHash = HASHBYTES('SHA2_256', N'tech123');
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'booking123' AS VARCHAR(100))) WHERE Login = N'booking'   AND PasswordHash = HASHBYTES('SHA2_256', N'booking123');
UPDATE dbo.Сотрудники SET PasswordHash = HASHBYTES('SHA2_256', CAST(N'sklad123' AS VARCHAR(100)))   WHERE Login = N'sklad'     AND PasswordHash = HASHBYTES('SHA2_256', N'sklad123');
UPDATE dbo.Сотрудники SET PositionId = 3 WHERE Login = N'manager' AND PositionId = 1;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Комнаты)
BEGIN
    SET IDENTITY_INSERT dbo.Комнаты ON;
    INSERT INTO dbo.Комнаты (Id, RoomNumber, Floor, StatusId, Capacity, Description) VALUES
        (1, N'101', 1, 2, 2, N'Стандарт, двухместный, вид во двор'),
        (2, N'102', 1, 1, 2, N'Стандарт, двухместный'),
        (3, N'103', 1, 3, 1, N'Стандарт, одноместный'),
        (4, N'201', 2, 5, 2, N'Комфорт, двухместный, балкон'),
        (5, N'202', 2, 4, 2, N'Комфорт, двухместный (ремонт санузла)'),
        (6, N'203', 2, 1, 3, N'Комфорт, трёхместный'),
        (7, N'301', 3, 1, 2, N'Люкс, двухкомнатный'),
        (8, N'302', 3, 2, 2, N'Люкс, двухкомнатный, панорамный вид'),
        (9, N'303', 3, 2, 1, N'Апартаменты, одноместные');
    SET IDENTITY_INSERT dbo.Комнаты OFF;
END
GO

-- Цены за ночь для демо-номеров (заполняются один раз)
UPDATE dbo.Комнаты SET PricePerNight = CASE RoomNumber
        WHEN N'101' THEN 4200 WHEN N'102' THEN 4200 WHEN N'103' THEN 3500
        WHEN N'201' THEN 5900 WHEN N'202' THEN 5900 WHEN N'203' THEN 7400
        WHEN N'301' THEN 9500 WHEN N'302' THEN 9500 WHEN N'303' THEN 12000
        ELSE 5000 END
WHERE PricePerNight IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Настройки)
BEGIN
    INSERT INTO dbo.Настройки (Ключ, Значение) VALUES
        (N'HotelName', N'Гостиница «Урал-Комфорт»'),
        (N'City',      N'Челябинск'),
        (N'Address',   N'ул. Примерная, 15'),
        (N'Phone',     N'+7 (351) 000-00-00'),
        (N'Email',     N'booking@example-hotel.ru');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Склад)
BEGIN
    SET IDENTITY_INSERT dbo.Склад ON;
    INSERT INTO dbo.Склад (Id, RoomId, Наименование, ReceivedDate, Тип, Quantity, ConditionId, Price) VALUES
        (1,  1, N'Полотенце банное',       '2025-11-10', N'Текстиль',        40, 2, 650.00),
        (2,  1, N'Комплект постельного белья', '2025-11-10', N'Текстиль',    24, 2, 1800.00),
        (3,  4, N'Телевизор Samsung 43"',  '2025-10-02', N'Бытовая техника',  1, 1, 34990.00),
        (4,  5, N'Смеситель для раковины', '2026-01-18', N'Сантехника',       1, 3, 3200.00),
        (5,  7, N'Мини-бар',               '2025-12-05', N'Мебель',           1, 2, 12500.00),
        (6, NULL, N'Шампунь (мини)',       '2026-02-01', N'Расходники',     200, 1, 45.00),
        (7, NULL, N'Тапочки гостевые',     '2026-02-01', N'Расходники',     150, 1, 80.00),
        (8,  8, N'Кондиционер настенный',  '2025-07-14', N'Бытовая техника',  1, 2, 28900.00);
    SET IDENTITY_INSERT dbo.Склад OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Обслуживание)
BEGIN
    SET IDENTITY_INSERT dbo.Обслуживание ON;
    INSERT INTO dbo.Обслуживание (Id, RoomId, EmployeeId, ServiceDate, TypeId, Notes) VALUES
        (1, 1, 3, DATEADD(day, -5, CAST(GETDATE() AS date)), 1, N'Плановая уборка после выезда гостя'),
        (2, 3, 3, DATEADD(day, -4, CAST(GETDATE() AS date)), 5, N'Генеральная уборка, замена белья'),
        (3, 5, 4, DATEADD(day, -3, CAST(GETDATE() AS date)), 2, N'Замена смесителя, проверка санузла'),
        (4, 1, 3, DATEADD(day, -2, CAST(GETDATE() AS date)), 3, N'Замена полотенец и постельного белья'),
        (5, 4, 3, DATEADD(day, -1, CAST(GETDATE() AS date)), 1, N'Подготовка номера к заселению'),
        (6, 8, 4, DATEADD(day, -1, CAST(GETDATE() AS date)), 4, N'Чистка кондиционера');
    SET IDENTITY_INSERT dbo.Обслуживание OFF;
END
GO

-- ---------- Демо-гости и брони ----------
IF NOT EXISTS (SELECT 1 FROM dbo.Гости)
BEGIN
    SET IDENTITY_INSERT dbo.Гости ON;
    INSERT INTO dbo.Гости (Id, ФИО, Phone, Email, Passport, BirthDate, Notes) VALUES
        (1, N'Волков Сергей Игоревич',   N'+7 912 345-67-89', N's.volkov@example.com',  N'75 12 345678', '1987-04-12', N'Постоянный гость, поздний заезд'),
        (2, N'Никитина Ольга Павловна',  N'+7 922 111-22-33', N'o.nikitina@example.com',N'75 09 112233', '1992-09-30', NULL),
        (3, N'Громов Артём Дмитриевич',  N'+7 999 555-44-33', N'a.gromov@example.com',  N'74 15 998877', '1995-01-17', N'Нужна парковка'),
        (4, N'Лебедева Марина Викторовна',N'+7 904 777-88-99',NULL,                     N'75 18 445566', '1989-11-05', N'Оплата картой');
    SET IDENTITY_INSERT dbo.Гости OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Брони)
BEGIN
    SET IDENTITY_INSERT dbo.Брони ON;
    -- Даты броней считаются от текущего дня, чтобы демо-состояние оставалось актуальным:
    -- два активных проживания (101 и 302), бронь с заездом сегодня (201) и завершённая бронь (103).
    DECLARE @today DATE = CAST(GETDATE() AS date);
    INSERT INTO dbo.Брони (Id, GuestId, RoomId, CheckInDate, CheckOutDate, Status, GuestsCount, Notes, CreatedBy) VALUES
        (1, 1, 1, DATEADD(day, -2, @today), DATEADD(day, 2, @today), N'active',  1, N'Поздний заезд после 22:00', 1),
        (2, 2, 8, DATEADD(day, -1, @today), DATEADD(day, 1, @today), N'active',  2, NULL, 5),
        (3, 3, 4, @today,                   DATEADD(day, 4, @today), N'booked',  2, N'Парковка, второй этаж', 5),
        (4, 4, 3, DATEADD(day, -10, @today),DATEADD(day, -6, @today), N'closed', 1, N'Выехала раньше, номер на уборке', 1);
    SET IDENTITY_INSERT dbo.Брони OFF;
END
GO

-- Занятые номера без активной брони возвращаются в статус «Свободен».
UPDATE r SET StatusId = 1
FROM dbo.Комнаты r
WHERE r.StatusId = 2
  AND NOT EXISTS (SELECT 1 FROM dbo.Брони b WHERE b.RoomId = r.Id AND b.Status = N'active');
GO

PRINT N'База данных [Тест] готова. Демо-вход: admin / admin123';
GO
