-- ============================================================
--  ИС «Гостиница» — скрипт создания базы данных SQL Server
--  Схема соответствует модели Entity Framework (Model1.edmx)
--  и финальной версии дипломного проекта.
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
    Наименование NVARCHAR(100) NOT NULL
);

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
    CONSTRAINT FK_Сотрудники_Должности FOREIGN KEY (PositionId) REFERENCES dbo.Должности (Id)
);

IF OBJECT_ID(N'dbo.Комнаты', N'U') IS NULL
CREATE TABLE dbo.Комнаты (
    Id          INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    RoomNumber  NVARCHAR(10) NOT NULL,
    Floor       INT NOT NULL,
    StatusId    INT NOT NULL,
    Capacity    INT NULL,
    Description NVARCHAR(MAX) NULL,
    CONSTRAINT FK_Комнаты_Статусы FOREIGN KEY (StatusId) REFERENCES dbo.СтатусыКомнат (Id)
);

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

-- ============================================================
--  Демонстрационные данные (вымышленные)
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Должности)
BEGIN
    SET IDENTITY_INSERT dbo.Должности ON;
    INSERT INTO dbo.Должности (Id, Наименование) VALUES
        (1, N'Администратор'),
        (2, N'Горничная'),
        (3, N'Менеджер по бронированию'),
        (4, N'Техник'),
        (5, N'Кладовщик');
    SET IDENTITY_INSERT dbo.Должности OFF;
END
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

-- Пароли в демо-базе хранятся как UTF-8-байты (так их проверяет LoginWindow):
--   admin      -> admin123     (0x61646D696E313233)
--   manager    -> manager123   (0x6D616E61676572313233)
--   housekeep  -> clean123     (0x636C65616E313233)
--   tech       -> tech123      (0x74656368313233)
--   booking    -> booking123   (0x626F6F6B696E67313233)
IF NOT EXISTS (SELECT 1 FROM dbo.Сотрудники)
BEGIN
    SET IDENTITY_INSERT dbo.Сотрудники ON;
    INSERT INTO dbo.Сотрудники (Id, ФИО, PositionId, Login, PasswordHash, HireDate, FireDate) VALUES
        (1, N'Иванова Анна Сергеевна',     1, N'admin',    0x61646D696E313233,   '2024-03-01', NULL),
        (2, N'Петров Дмитрий Алексеевич',  1, N'manager',  0x6D616E61676572313233, '2023-09-15', NULL),
        (3, N'Смирнова Елена Викторовна',  2, N'housekeep',0x636C65616E313233,  '2024-06-10', NULL),
        (4, N'Кузнецов Игорь Павлович',    4, N'tech',     0x74656368313233,    '2022-11-21', NULL),
        (5, N'Соколова Мария Андреевна',   3, N'booking',  0x626F6F6B696E67313233, '2025-01-13', NULL),
        (6, N'Морозов Павел Олегович',     5, N'sklad',    0x736B6C6164313233,  '2024-02-05', NULL);
    SET IDENTITY_INSERT dbo.Сотрудники OFF;
END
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
        (1, 1, 3, '2026-12-14T10:30:00', 1, N'Плановая уборка после выезда гостя'),
        (2, 3, 3, '2026-12-15T09:10:00', 5, N'Генеральная уборка, замена белья'),
        (3, 5, 4, '2026-12-13T14:00:00', 2, N'Замена смесителя, проверка санузла'),
        (4, 1, 3, '2026-12-12T11:00:00', 3, N'Замена полотенец и постельного белья'),
        (5, 4, 3, '2026-12-15T08:40:00', 1, N'Подготовка номера к заселению'),
        (6, 8, 4, '2026-12-11T16:20:00', 4, N'Чистка кондиционера');
    SET IDENTITY_INSERT dbo.Обслуживание OFF;
END
GO

PRINT N'База данных [Тест] готова. Демо-вход: admin / admin123';
GO
