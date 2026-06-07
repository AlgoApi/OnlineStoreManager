USE OnlineStoreManager;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Products)
BEGIN
    INSERT INTO dbo.Products (Sku, Name, ProductType, Price, StockQuantity, DigitalDownloadUrl, WeightKg, IsActive)
    VALUES
        (N'DIGI-001', N'Электронная книга: основы продаж', N'Digital', 990.00, 0, N'https://example.local/downloads/sales-basics.pdf', NULL, 1),
        (N'DIGI-002', N'Видеокурс по маркетплейсам', N'Digital', 4990.00, 0, N'https://example.local/downloads/marketplaces-course.zip', NULL, 1),
        (N'PHYS-001', N'Фирменная кружка', N'Physical', 650.00, 120, NULL, 0.350, 1),
        (N'PHYS-002', N'Подарочный набор', N'Physical', 2490.00, 35, NULL, 1.250, 1);
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Customers)
BEGIN
    INSERT INTO dbo.Customers (FullName, Email, Phone, Address)
    VALUES
        (N'Иван Петров', N'ivan.petrov@example.com', N'+7 900 100-20-30', N'620000, Екатеринбург, ул. Ленина, 1'),
        (N'Анна Смирнова', N'anna.smirnova@example.com', N'+7 900 200-30-40', N'101000, Москва, ул. Тверская, 10');
END;
GO
