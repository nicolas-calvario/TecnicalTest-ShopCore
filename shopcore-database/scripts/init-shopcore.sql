/*
    ShopCoreDb - Inicialización de base de datos
    Motor: SQL Server 2022+
    Proyecto: ShopCore API

    El script es no destructivo:
    - Crea la base de datos si no existe.
    - Crea las tablas si no existen.
    - No elimina información existente.

    Los usuarios se crean mediante:
        POST /api/auth/register

    La contraseña debe almacenarse como hash generado por la aplicación.
*/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/* ============================================================
   1. CREAR BASE DE DATOS
   ============================================================ */

IF DB_ID(N'ShopCoreDb') IS NULL
BEGIN
    PRINT 'Creando base de datos ShopCoreDb...';
    CREATE DATABASE ShopCoreDb;
END
ELSE
BEGIN
    PRINT 'La base de datos ShopCoreDb ya existe.';
END
GO

USE ShopCoreDb;
GO

/* ============================================================
   2. TABLA USERS
   ============================================================ */

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    PRINT 'Creando tabla dbo.Users...';

    CREATE TABLE dbo.Users
    (
        Id UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT DF_Users_Id DEFAULT NEWSEQUENTIALID(),

        [Name] NVARCHAR(200) NOT NULL,

        Email NVARCHAR(256) NOT NULL,

        PasswordHash NVARCHAR(500) NOT NULL,

        [Role] NVARCHAR(20) NOT NULL,

        CONSTRAINT PK_Users
            PRIMARY KEY CLUSTERED (Id),

        CONSTRAINT CK_Users_Name_NotEmpty
            CHECK (LEN(LTRIM(RTRIM([Name]))) > 0),

        CONSTRAINT CK_Users_Email_NotEmpty
            CHECK (LEN(LTRIM(RTRIM(Email))) > 0),

        CONSTRAINT CK_Users_PasswordHash_NotEmpty
            CHECK (LEN(LTRIM(RTRIM(PasswordHash))) > 0),

        CONSTRAINT CK_Users_Role
            CHECK ([Role] IN (N'Admin', N'Customer'))
    );
END
GO

/* Agrega Name a instalaciones existentes sin perder usuarios. */
IF COL_LENGTH(N'dbo.Users', N'Name') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD [Name] NVARCHAR(200) NOT NULL
            CONSTRAINT DF_Users_Name DEFAULT N'Usuario';

    ALTER TABLE dbo.Users DROP CONSTRAINT DF_Users_Name;
END
GO

IF OBJECT_ID(N'dbo.CK_Users_Name_NotEmpty', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD CONSTRAINT CK_Users_Name_NotEmpty
            CHECK (LEN(LTRIM(RTRIM([Name]))) > 0);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_Users_Email'
      AND object_id = OBJECT_ID(N'dbo.Users')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_Users_Email
        ON dbo.Users (Email);
END
GO

/* ============================================================
   3. TABLA PRODUCTS
   ============================================================ */

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    PRINT 'Creando tabla dbo.Products...';

    CREATE TABLE dbo.Products
    (
        Id UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT DF_Products_Id DEFAULT NEWSEQUENTIALID(),

        Sku NVARCHAR(50) NOT NULL,

        [Name] NVARCHAR(200) NOT NULL,

        Price DECIMAL(18, 2) NOT NULL,

        Stock INT NOT NULL,

        Category NVARCHAR(100) NOT NULL,

        RowVersion ROWVERSION NOT NULL,

        CONSTRAINT PK_Products
            PRIMARY KEY CLUSTERED (Id),

        CONSTRAINT CK_Products_Sku_NotEmpty
            CHECK (LEN(LTRIM(RTRIM(Sku))) > 0),

        CONSTRAINT CK_Products_Name_NotEmpty
            CHECK (LEN(LTRIM(RTRIM([Name]))) > 0),

        CONSTRAINT CK_Products_Category_NotEmpty
            CHECK (LEN(LTRIM(RTRIM(Category))) > 0),

        CONSTRAINT CK_Products_Price_NonNegative
            CHECK (Price >= 0),

        CONSTRAINT CK_Products_Stock_NonNegative
            CHECK (Stock >= 0)
    );
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_Products_Sku'
      AND object_id = OBJECT_ID(N'dbo.Products')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_Products_Sku
        ON dbo.Products (Sku);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Products_Category'
      AND object_id = OBJECT_ID(N'dbo.Products')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Products_Category
        ON dbo.Products (Category)
        INCLUDE (Sku, [Name], Price, Stock);
END
GO

/* ============================================================
   4. TABLA ORDERS
   ============================================================ */

IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
BEGIN
    PRINT 'Creando tabla dbo.Orders...';

    CREATE TABLE dbo.Orders
    (
        Id UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT DF_Orders_Id DEFAULT NEWSEQUENTIALID(),

        CustomerId UNIQUEIDENTIFIER NOT NULL,

        [Status] NVARCHAR(20) NOT NULL
            CONSTRAINT DF_Orders_Status DEFAULT N'Confirmed',

        Total DECIMAL(18, 2) NOT NULL,

        CreatedAt DATETIME2 NOT NULL
            CONSTRAINT DF_Orders_CreatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_Orders
            PRIMARY KEY CLUSTERED (Id),

        CONSTRAINT FK_Orders_Users_CustomerId
            FOREIGN KEY (CustomerId)
            REFERENCES dbo.Users (Id),

        CONSTRAINT CK_Orders_Status
            CHECK ([Status] IN (N'Confirmed')),

        CONSTRAINT CK_Orders_Total_NonNegative
            CHECK (Total >= 0)
    );
END
GO

IF COL_LENGTH(N'dbo.Orders', N'CreatedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Orders
        ADD CreatedAt DATETIME2 NOT NULL
            CONSTRAINT DF_Orders_CreatedAt DEFAULT SYSUTCDATETIME();
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Orders_CustomerId'
      AND object_id = OBJECT_ID(N'dbo.Orders')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Orders_CustomerId
        ON dbo.Orders (CustomerId)
        INCLUDE ([Status], Total);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Orders_Status'
      AND object_id = OBJECT_ID(N'dbo.Orders')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Orders_Status
        ON dbo.Orders ([Status])
        INCLUDE (CustomerId, Total);
END
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Orders_CreatedAt_Id'
      AND object_id = OBJECT_ID(N'dbo.Orders')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Orders_CreatedAt_Id
        ON dbo.Orders (CreatedAt DESC, Id DESC)
        INCLUDE (CustomerId, [Status], Total);
END
GO

/* ============================================================
   5. TABLA ORDER ITEMS
   ============================================================ */

IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
BEGIN
    PRINT 'Creando tabla dbo.OrderItems...';

    CREATE TABLE dbo.OrderItems
    (
        Id UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT DF_OrderItems_Id DEFAULT NEWSEQUENTIALID(),

        OrderId UNIQUEIDENTIFIER NOT NULL,

        ProductId UNIQUEIDENTIFIER NOT NULL,

        Quantity INT NOT NULL,

        UnitPrice DECIMAL(18, 2) NOT NULL,

        CONSTRAINT PK_OrderItems
            PRIMARY KEY CLUSTERED (Id),

        CONSTRAINT FK_OrderItems_Orders_OrderId
            FOREIGN KEY (OrderId)
            REFERENCES dbo.Orders (Id)
            ON DELETE CASCADE,

        CONSTRAINT FK_OrderItems_Products_ProductId
            FOREIGN KEY (ProductId)
            REFERENCES dbo.Products (Id),

        CONSTRAINT CK_OrderItems_Quantity_Positive
            CHECK (Quantity > 0),

        CONSTRAINT CK_OrderItems_UnitPrice_NonNegative
            CHECK (UnitPrice >= 0)
    );
END
GO

IF EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_OrderItems_OrderId_ProductId'
      AND object_id = OBJECT_ID(N'dbo.OrderItems')
)
BEGIN
    DROP INDEX UX_OrderItems_OrderId_ProductId ON dbo.OrderItems;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_OrderItems_OrderId'
      AND object_id = OBJECT_ID(N'dbo.OrderItems')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_OrderItems_OrderId
        ON dbo.OrderItems (OrderId);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_OrderItems_ProductId'
      AND object_id = OBJECT_ID(N'dbo.OrderItems')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_OrderItems_ProductId
        ON dbo.OrderItems (ProductId)
        INCLUDE (OrderId, Quantity, UnitPrice);
END
GO

/* ============================================================
   6. TABLA IDEMPOTENCY REQUESTS
   ============================================================ */

IF OBJECT_ID(N'dbo.IdempotencyRequests', N'U') IS NULL
BEGIN
    PRINT 'Creando tabla dbo.IdempotencyRequests...';

    CREATE TABLE dbo.IdempotencyRequests
    (
        Id UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT DF_IdempotencyRequests_Id DEFAULT NEWSEQUENTIALID(),

        UserId UNIQUEIDENTIFIER NOT NULL,

        IdempotencyKey NVARCHAR(100) NOT NULL,

        RequestHash NVARCHAR(128) NOT NULL,

        OrderId UNIQUEIDENTIFIER NULL,

        ResponseBody NVARCHAR(MAX) NULL,

        [Status] NVARCHAR(20) NOT NULL,

        CONSTRAINT PK_IdempotencyRequests
            PRIMARY KEY CLUSTERED (Id),

        CONSTRAINT FK_IdempotencyRequests_Users_UserId
            FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id),

        CONSTRAINT FK_IdempotencyRequests_Orders_OrderId
            FOREIGN KEY (OrderId)
            REFERENCES dbo.Orders (Id),

        CONSTRAINT CK_IdempotencyRequests_Key_NotEmpty
            CHECK (LEN(LTRIM(RTRIM(IdempotencyKey))) > 0),

        CONSTRAINT CK_IdempotencyRequests_RequestHash_NotEmpty
            CHECK (LEN(LTRIM(RTRIM(RequestHash))) > 0),

        CONSTRAINT CK_IdempotencyRequests_Status
            CHECK ([Status] IN (N'Processing', N'Completed')),

        CONSTRAINT CK_IdempotencyRequests_CompletedOrder
            CHECK
            (
                ([Status] = N'Completed' AND OrderId IS NOT NULL)
                OR
                ([Status] <> N'Completed')
            )
    );
END
GO

IF OBJECT_ID(N'dbo.CK_IdempotencyRequests_Status', N'C') IS NOT NULL
    ALTER TABLE dbo.IdempotencyRequests DROP CONSTRAINT CK_IdempotencyRequests_Status;
GO

ALTER TABLE dbo.IdempotencyRequests
    ADD CONSTRAINT CK_IdempotencyRequests_Status
        CHECK ([Status] IN (N'Processing', N'Completed'));
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_IdempotencyRequests_User_Key'
      AND object_id = OBJECT_ID(N'dbo.IdempotencyRequests')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_IdempotencyRequests_User_Key
        ON dbo.IdempotencyRequests (UserId, IdempotencyKey);
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_IdempotencyRequests_OrderId'
      AND object_id = OBJECT_ID(N'dbo.IdempotencyRequests')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_IdempotencyRequests_OrderId
        ON dbo.IdempotencyRequests (OrderId)
        WHERE OrderId IS NOT NULL;
END
GO

/* ============================================================
   7. RESERVAS DE STOCK
   ============================================================ */

IF OBJECT_ID(N'dbo.StockReservations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StockReservations
    (
        Id UNIQUEIDENTIFIER NOT NULL,
        CustomerId UNIQUEIDENTIFIER NOT NULL,
        IdempotencyKey NVARCHAR(100) NOT NULL,
        RequestHash NVARCHAR(64) NOT NULL,
        [Status] NVARCHAR(20) NOT NULL,
        Total DECIMAL(18, 2) NOT NULL,
        CreatedAt DATETIME2 NOT NULL,
        ExpiresAt DATETIME2 NOT NULL,
        ConfirmedOrderId UNIQUEIDENTIFIER NULL,
        RowVersion ROWVERSION NOT NULL,

        CONSTRAINT PK_StockReservations PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StockReservations_Users FOREIGN KEY (CustomerId) REFERENCES dbo.Users (Id),
        CONSTRAINT FK_StockReservations_Orders FOREIGN KEY (ConfirmedOrderId) REFERENCES dbo.Orders (Id),
        CONSTRAINT CK_StockReservations_Status CHECK ([Status] IN (N'Active', N'Confirmed', N'Expired', N'Cancelled')),
        CONSTRAINT CK_StockReservations_Total CHECK (Total >= 0),
        CONSTRAINT CK_StockReservations_Expiration CHECK (ExpiresAt > CreatedAt)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_StockReservations_Customer_Key' AND object_id = OBJECT_ID(N'dbo.StockReservations'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_StockReservations_Customer_Key ON dbo.StockReservations (CustomerId, IdempotencyKey);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StockReservations_CustomerId' AND object_id = OBJECT_ID(N'dbo.StockReservations'))
    CREATE NONCLUSTERED INDEX IX_StockReservations_CustomerId ON dbo.StockReservations (CustomerId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StockReservations_Status_ExpiresAt' AND object_id = OBJECT_ID(N'dbo.StockReservations'))
    CREATE NONCLUSTERED INDEX IX_StockReservations_Status_ExpiresAt ON dbo.StockReservations ([Status], ExpiresAt);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_StockReservations_ConfirmedOrderId' AND object_id = OBJECT_ID(N'dbo.StockReservations'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_StockReservations_ConfirmedOrderId ON dbo.StockReservations (ConfirmedOrderId) WHERE ConfirmedOrderId IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.StockReservationItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StockReservationItems
    (
        Id UNIQUEIDENTIFIER NOT NULL,
        ReservationId UNIQUEIDENTIFIER NOT NULL,
        ProductId UNIQUEIDENTIFIER NOT NULL,
        Quantity INT NOT NULL,
        UnitPrice DECIMAL(18, 2) NOT NULL,

        CONSTRAINT PK_StockReservationItems PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StockReservationItems_Reservations FOREIGN KEY (ReservationId) REFERENCES dbo.StockReservations (Id) ON DELETE CASCADE,
        CONSTRAINT FK_StockReservationItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products (Id),
        CONSTRAINT CK_StockReservationItems_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_StockReservationItems_UnitPrice CHECK (UnitPrice >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_StockReservationItems_Reservation_Product' AND object_id = OBJECT_ID(N'dbo.StockReservationItems'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_StockReservationItems_Reservation_Product ON dbo.StockReservationItems (ReservationId, ProductId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StockReservationItems_ProductId' AND object_id = OBJECT_ID(N'dbo.StockReservationItems'))
    CREATE NONCLUSTERED INDEX IX_StockReservationItems_ProductId ON dbo.StockReservationItems (ProductId);
GO

/* ============================================================
   8. OUTBOX
   ============================================================ */

IF OBJECT_ID(N'dbo.OutboxMessages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OutboxMessages
    (
        Id UNIQUEIDENTIFIER NOT NULL,
        EventType NVARCHAR(200) NOT NULL,
        AggregateId UNIQUEIDENTIFIER NOT NULL,
        Payload NVARCHAR(MAX) NOT NULL,
        OccurredAt DATETIME2 NOT NULL,
        ProcessedAt DATETIME2 NULL,
        Attempts INT NOT NULL CONSTRAINT DF_OutboxMessages_Attempts DEFAULT 0,
        NextAttemptAt DATETIME2 NULL,
        LockedUntil DATETIME2 NULL,
        LastError NVARCHAR(1000) NULL,

        CONSTRAINT PK_OutboxMessages PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_OutboxMessages_Attempts CHECK (Attempts >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessages_Pending' AND object_id = OBJECT_ID(N'dbo.OutboxMessages'))
    CREATE NONCLUSTERED INDEX IX_OutboxMessages_Pending
        ON dbo.OutboxMessages (ProcessedAt, NextAttemptAt, LockedUntil)
        INCLUDE (OccurredAt, EventType, Attempts);
GO

/* ============================================================
   9. PRODUCTOS DE PRUEBA
   ============================================================ */

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.Products
    WHERE Sku = N'SKU-001'
)
BEGIN
    INSERT INTO dbo.Products
    (
        Sku,
        [Name],
        Price,
        Stock,
        Category
    )
    VALUES
    (
        N'SKU-001',
        N'Teclado',
        499.00,
        50,
        N'Periféricos'
    );
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.Products
    WHERE Sku = N'SKU-002'
)
BEGIN
    INSERT INTO dbo.Products
    (
        Sku,
        [Name],
        Price,
        Stock,
        Category
    )
    VALUES
    (
        N'SKU-002',
        N'Mouse',
        299.00,
        100,
        N'Periféricos'
    );
END
GO

/* ============================================================
   10. VALIDACIÓN FINAL
   ============================================================ */

PRINT 'Inicialización de ShopCoreDb completada correctamente.';

SELECT
    DB_NAME() AS DatabaseName,
    (SELECT COUNT(*) FROM dbo.Products) AS ProductCount,
    (SELECT COUNT(*) FROM dbo.Users) AS UserCount,
    (SELECT COUNT(*) FROM dbo.Orders) AS OrderCount;
GO
