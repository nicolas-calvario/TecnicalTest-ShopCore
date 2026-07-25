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
            CHECK ([Status] IN (N'Processing', N'Completed', N'Failed')),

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
   7. PROCEDIMIENTO PARA DESCONTAR STOCK ATÓMICAMENTE
   ============================================================ */

CREATE OR ALTER PROCEDURE dbo.usp_DecreaseProductStock
    @ProductId UNIQUEIDENTIFIER,
    @Quantity INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Quantity <= 0
    BEGIN
        THROW 50001, 'Quantity must be greater than zero.', 1;
    END;

    UPDATE dbo.Products
    SET Stock = Stock - @Quantity
    WHERE Id = @ProductId
      AND Stock >= @Quantity;

    IF @@ROWCOUNT = 0
    BEGIN
        THROW 50002, 'Insufficient stock or product not found.', 1;
    END;

    SELECT
        Id,
        Sku,
        [Name],
        Price,
        Stock,
        Category,
        RowVersion
    FROM dbo.Products
    WHERE Id = @ProductId;
END
GO

/* ============================================================
   8. PRODUCTOS DE PRUEBA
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
   9. VALIDACIÓN FINAL
   ============================================================ */

PRINT 'Inicialización de ShopCoreDb completada correctamente.';

SELECT
    DB_NAME() AS DatabaseName,
    (SELECT COUNT(*) FROM dbo.Products) AS ProductCount,
    (SELECT COUNT(*) FROM dbo.Users) AS UserCount,
    (SELECT COUNT(*) FROM dbo.Orders) AS OrderCount;
GO
