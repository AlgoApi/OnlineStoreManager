IF DB_ID(N'OnlineStoreManager') IS NULL
BEGIN
    CREATE DATABASE OnlineStoreManager;
END;
GO

USE OnlineStoreManager;
GO

IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL DROP TABLE dbo.Customers;
GO

CREATE TABLE dbo.Products
(
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Sku NVARCHAR(40) NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    ProductType NVARCHAR(20) NOT NULL,
    Price DECIMAL(18,2) NOT NULL,
    StockQuantity INT NOT NULL CONSTRAINT DF_Products_StockQuantity DEFAULT (0),
    DigitalDownloadUrl NVARCHAR(500) NULL,
    WeightKg DECIMAL(10,3) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Products_IsActive DEFAULT (1),
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt DATETIME2(0) NULL,
    CONSTRAINT UQ_Products_Sku UNIQUE (Sku),
    CONSTRAINT CK_Products_ProductType CHECK (ProductType IN (N'Digital', N'Physical')),
    CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    CONSTRAINT CK_Products_StockQuantity CHECK (StockQuantity >= 0),
    CONSTRAINT CK_Products_DigitalData CHECK
    (
        (ProductType = N'Digital' AND WeightKg IS NULL)
        OR
        (ProductType = N'Physical' AND DigitalDownloadUrl IS NULL)
    )
);
GO

CREATE TABLE dbo.Customers
(
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
    FullName NVARCHAR(200) NOT NULL,
    Email NVARCHAR(255) NOT NULL,
    Phone NVARCHAR(50) NULL,
    Address NVARCHAR(500) NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Customers_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT UQ_Customers_Email UNIQUE (Email)
);
GO

CREATE TABLE dbo.Orders
(
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    OrderNumber NVARCHAR(40) NOT NULL,
    CustomerId INT NOT NULL,
    OrderDate DATETIME2(0) NOT NULL CONSTRAINT DF_Orders_OrderDate DEFAULT (SYSDATETIME()),
    Status NVARCHAR(50) NOT NULL CONSTRAINT DF_Orders_Status DEFAULT (N'Новый'),
    PaymentStatus NVARCHAR(50) NOT NULL CONSTRAINT DF_Orders_PaymentStatus DEFAULT (N'Ожидает оплаты'),
    TotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_TotalAmount DEFAULT (0),
    DeliveryRequired BIT NOT NULL CONSTRAINT DF_Orders_DeliveryRequired DEFAULT (0),
    ShippingAddress NVARCHAR(500) NULL,
    DeliveryStatus NVARCHAR(50) NOT NULL CONSTRAINT DF_Orders_DeliveryStatus DEFAULT (N'Не требуется'),
    TrackingNumber NVARCHAR(100) NULL,
    ShippedAt DATETIME2(0) NULL,
    DeliveredAt DATETIME2(0) NULL,
    CONSTRAINT UQ_Orders_OrderNumber UNIQUE (OrderNumber),
    CONSTRAINT FK_Orders_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id),
    CONSTRAINT CK_Orders_TotalAmount CHECK (TotalAmount >= 0),
    CONSTRAINT CK_Orders_DeliveryAddress CHECK
    (
        (DeliveryRequired = 0)
        OR
        (DeliveryRequired = 1 AND ShippingAddress IS NOT NULL AND LEN(LTRIM(RTRIM(ShippingAddress))) > 0)
    )
);
GO

CREATE TABLE dbo.OrderItems
(
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    LineTotal DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id),
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0),
    CONSTRAINT CK_OrderItems_LineTotal CHECK (LineTotal >= 0)
);
GO

CREATE INDEX IX_Products_ProductType ON dbo.Products(ProductType);
CREATE INDEX IX_Orders_CustomerId_OrderDate ON dbo.Orders(CustomerId, OrderDate DESC);
CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems(OrderId);
GO

CREATE OR ALTER TRIGGER dbo.TR_Products_SetUpdatedAt
ON dbo.Products
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE p
    SET UpdatedAt = SYSDATETIME()
    FROM dbo.Products p
    INNER JOIN inserted i ON i.Id = p.Id;
END;
GO

CREATE OR ALTER VIEW dbo.vOrderDetails
AS
SELECT
    o.Id AS OrderId,
    o.OrderNumber,
    o.OrderDate,
    o.Status,
    o.PaymentStatus,
    o.TotalAmount,
    o.DeliveryRequired,
    o.ShippingAddress,
    o.DeliveryStatus,
    o.TrackingNumber,
    c.FullName AS CustomerName,
    c.Email AS CustomerEmail,
    p.Sku,
    p.Name AS ProductName,
    p.ProductType,
    oi.Quantity,
    oi.UnitPrice,
    oi.LineTotal,
    p.DigitalDownloadUrl
FROM dbo.Orders o
INNER JOIN dbo.Customers c ON c.Id = o.CustomerId
INNER JOIN dbo.OrderItems oi ON oi.OrderId = o.Id
INNER JOIN dbo.Products p ON p.Id = oi.ProductId;
GO
