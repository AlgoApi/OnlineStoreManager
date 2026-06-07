using Microsoft.Data.SqlClient;
using OnlineStoreManager.Models;
using System.Data;

namespace OnlineStoreManager.Data;

public sealed class SqlServerStore
{
    private readonly string _connectionString;

    public SqlServerStore(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task TestConnectionAsync()
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
    }

    public async Task<List<Product>> GetProductsAsync()
    {
        const string sql = """
            SELECT Id, Sku, Name, ProductType, Price, StockQuantity, DigitalDownloadUrl, WeightKg, IsActive
            FROM dbo.Products
            ORDER BY Name;
            """;

        var result = new List<Product>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new Product
            {
                Id = reader.GetInt32("Id"),
                Sku = reader.GetString("Sku"),
                Name = reader.GetString("Name"),
                ProductType = reader.GetString("ProductType"),
                Price = reader.GetDecimal("Price"),
                StockQuantity = reader.GetInt32("StockQuantity"),
                DigitalDownloadUrl = reader.GetNullableString("DigitalDownloadUrl"),
                WeightKg = reader.GetNullableDecimal("WeightKg"),
                IsActive = reader.GetBoolean("IsActive")
            });
        }

        return result;
    }

    public async Task<int> SaveProductAsync(Product product)
    {
        const string sql = """
            IF @Id = 0
            BEGIN
                INSERT INTO dbo.Products (Sku, Name, ProductType, Price, StockQuantity, DigitalDownloadUrl, WeightKg, IsActive)
                OUTPUT INSERTED.Id
                VALUES (@Sku, @Name, @ProductType, @Price, @StockQuantity, @DigitalDownloadUrl, @WeightKg, @IsActive);
            END
            ELSE
            BEGIN
                UPDATE dbo.Products
                SET Sku = @Sku,
                    Name = @Name,
                    ProductType = @ProductType,
                    Price = @Price,
                    StockQuantity = @StockQuantity,
                    DigitalDownloadUrl = @DigitalDownloadUrl,
                    WeightKg = @WeightKg,
                    IsActive = @IsActive
                WHERE Id = @Id;
                SELECT @Id;
            END
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Add("@Id", product.Id);
        command.Add("@Sku", product.Sku);
        command.Add("@Name", product.Name);
        command.Add("@ProductType", product.ProductType);
        command.Add("@Price", product.Price);
        command.Add("@StockQuantity", product.StockQuantity);
        command.Add("@DigitalDownloadUrl", product.DigitalDownloadUrl);
        command.Add("@WeightKg", product.WeightKg);
        command.Add("@IsActive", product.IsActive);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    public async Task DeleteProductAsync(int productId)
    {
        const string sql = "UPDATE dbo.Products SET IsActive = 0 WHERE Id = @Id;";
        await ExecuteAsync(sql, ("@Id", productId));
    }

    public async Task<List<Customer>> GetCustomersAsync()
    {
        const string sql = """
            SELECT Id, FullName, Email, Phone, Address
            FROM dbo.Customers
            ORDER BY FullName;
            """;

        var result = new List<Customer>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new Customer
            {
                Id = reader.GetInt32("Id"),
                FullName = reader.GetString("FullName"),
                Email = reader.GetString("Email"),
                Phone = reader.GetNullableString("Phone"),
                Address = reader.GetNullableString("Address")
            });
        }

        return result;
    }

    public async Task<int> SaveCustomerAsync(Customer customer)
    {
        const string sql = """
            IF @Id = 0
            BEGIN
                INSERT INTO dbo.Customers (FullName, Email, Phone, Address)
                OUTPUT INSERTED.Id
                VALUES (@FullName, @Email, @Phone, @Address);
            END
            ELSE
            BEGIN
                UPDATE dbo.Customers
                SET FullName = @FullName,
                    Email = @Email,
                    Phone = @Phone,
                    Address = @Address
                WHERE Id = @Id;
                SELECT @Id;
            END
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Add("@Id", customer.Id);
        command.Add("@FullName", customer.FullName);
        command.Add("@Email", customer.Email);
        command.Add("@Phone", customer.Phone);
        command.Add("@Address", customer.Address);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    public async Task DeleteCustomerAsync(int customerId)
    {
        const string sql = "DELETE FROM dbo.Customers WHERE Id = @Id AND NOT EXISTS (SELECT 1 FROM dbo.Orders WHERE CustomerId = @Id);";
        await ExecuteAsync(sql, ("@Id", customerId));
    }

    public async Task<List<OrderSummary>> GetOrdersAsync()
    {
        const string sql = """
            SELECT o.Id, o.OrderNumber, c.FullName AS CustomerName, o.OrderDate, o.Status,
                   o.PaymentStatus, o.TotalAmount, o.DeliveryRequired, o.ShippingAddress,
                   o.DeliveryStatus, o.TrackingNumber
            FROM dbo.Orders o
            INNER JOIN dbo.Customers c ON c.Id = o.CustomerId
            ORDER BY o.OrderDate DESC, o.Id DESC;
            """;

        var result = new List<OrderSummary>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new OrderSummary
            {
                Id = reader.GetInt32("Id"),
                OrderNumber = reader.GetString("OrderNumber"),
                CustomerName = reader.GetString("CustomerName"),
                OrderDate = reader.GetDateTime("OrderDate"),
                Status = reader.GetString("Status"),
                PaymentStatus = reader.GetString("PaymentStatus"),
                TotalAmount = reader.GetDecimal("TotalAmount"),
                DeliveryRequired = reader.GetBoolean("DeliveryRequired"),
                ShippingAddress = reader.GetNullableString("ShippingAddress"),
                DeliveryStatus = reader.GetString("DeliveryStatus"),
                TrackingNumber = reader.GetNullableString("TrackingNumber")
            });
        }

        return result;
    }

    public async Task<List<OrderItem>> GetOrderItemsAsync(int orderId)
    {
        const string sql = """
            SELECT oi.Id, oi.OrderId, oi.ProductId, p.Sku, p.Name AS ProductName, p.ProductType,
                   oi.Quantity, oi.UnitPrice, oi.LineTotal, p.DigitalDownloadUrl
            FROM dbo.OrderItems oi
            INNER JOIN dbo.Products p ON p.Id = oi.ProductId
            WHERE oi.OrderId = @OrderId
            ORDER BY oi.Id;
            """;

        var result = new List<OrderItem>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Add("@OrderId", orderId);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            result.Add(new OrderItem
            {
                Id = reader.GetInt32("Id"),
                OrderId = reader.GetInt32("OrderId"),
                ProductId = reader.GetInt32("ProductId"),
                Sku = reader.GetString("Sku"),
                ProductName = reader.GetString("ProductName"),
                ProductType = reader.GetString("ProductType"),
                Quantity = reader.GetInt32("Quantity"),
                UnitPrice = reader.GetDecimal("UnitPrice"),
                LineTotal = reader.GetDecimal("LineTotal"),
                DigitalDownloadUrl = reader.GetNullableString("DigitalDownloadUrl")
            });
        }

        return result;
    }

    public async Task<int> CreateOrderAsync(int customerId, IReadOnlyCollection<CartItem> items, string? shippingAddress)
    {
        if (items.Count == 0)
        {
            throw new InvalidOperationException("В заказе нет позиций.");
        }

        var deliveryRequired = items.Any(x => x.RequiresDelivery);
        if (deliveryRequired && string.IsNullOrWhiteSpace(shippingAddress))
        {
            throw new InvalidOperationException("Для физических товаров нужен адрес доставки.");
        }

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            foreach (var item in items.Where(x => x.RequiresDelivery))
            {
                const string stockSql = """
                    SELECT StockQuantity
                    FROM dbo.Products WITH (UPDLOCK, ROWLOCK)
                    WHERE Id = @ProductId AND IsActive = 1;
                    """;

                await using var stockCommand = new SqlCommand(stockSql, connection, (SqlTransaction)transaction);
                stockCommand.Add("@ProductId", item.ProductId);
                var stockResult = await stockCommand.ExecuteScalarAsync();
                if (stockResult is null)
                {
                    throw new InvalidOperationException($"Товар {item.ProductName} не найден или отключен.");
                }

                var available = Convert.ToInt32(stockResult);
                if (available < item.Quantity)
                {
                    throw new InvalidOperationException($"Недостаточно остатка по товару {item.ProductName}. Доступно: {available}.");
                }
            }

            var total = items.Sum(x => x.LineTotal);
            var orderNumber = $"IM-{DateTime.Now:yyyyMMdd-HHmmss-fff}";
            const string orderSql = """
                INSERT INTO dbo.Orders
                    (OrderNumber, CustomerId, Status, PaymentStatus, TotalAmount, DeliveryRequired, ShippingAddress, DeliveryStatus)
                OUTPUT INSERTED.Id
                VALUES
                    (@OrderNumber, @CustomerId, N'Новый', N'Ожидает оплаты', @TotalAmount, @DeliveryRequired, @ShippingAddress, @DeliveryStatus);
                """;

            await using var orderCommand = new SqlCommand(orderSql, connection, (SqlTransaction)transaction);
            orderCommand.Add("@OrderNumber", orderNumber);
            orderCommand.Add("@CustomerId", customerId);
            orderCommand.Add("@TotalAmount", total);
            orderCommand.Add("@DeliveryRequired", deliveryRequired);
            orderCommand.Add("@ShippingAddress", shippingAddress);
            orderCommand.Add("@DeliveryStatus", deliveryRequired ? "Готовится" : "Не требуется");
            var orderId = Convert.ToInt32(await orderCommand.ExecuteScalarAsync());

            foreach (var item in items)
            {
                const string itemSql = """
                    INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice, LineTotal)
                    VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice, @LineTotal);
                    """;

                await using var itemCommand = new SqlCommand(itemSql, connection, (SqlTransaction)transaction);
                itemCommand.Add("@OrderId", orderId);
                itemCommand.Add("@ProductId", item.ProductId);
                itemCommand.Add("@Quantity", item.Quantity);
                itemCommand.Add("@UnitPrice", item.UnitPrice);
                itemCommand.Add("@LineTotal", item.LineTotal);
                await itemCommand.ExecuteNonQueryAsync();

                if (item.RequiresDelivery)
                {
                    const string stockSql = """
                        UPDATE dbo.Products
                        SET StockQuantity = StockQuantity - @Quantity
                        WHERE Id = @ProductId;
                        """;

                    await using var updateCommand = new SqlCommand(stockSql, connection, (SqlTransaction)transaction);
                    updateCommand.Add("@ProductId", item.ProductId);
                    updateCommand.Add("@Quantity", item.Quantity);
                    await updateCommand.ExecuteNonQueryAsync();
                }
            }

            await transaction.CommitAsync();
            return orderId;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateOrderStatusAsync(int orderId, string status, string paymentStatus)
    {
        const string sql = """
            UPDATE dbo.Orders
            SET Status = @Status,
                PaymentStatus = @PaymentStatus
            WHERE Id = @OrderId;
            """;

        await ExecuteAsync(sql, ("@OrderId", orderId), ("@Status", status), ("@PaymentStatus", paymentStatus));
    }

    public async Task UpdateDeliveryAsync(int orderId, string deliveryStatus, string? trackingNumber)
    {
        const string sql = """
            UPDATE dbo.Orders
            SET DeliveryStatus = @DeliveryStatus,
                TrackingNumber = NULLIF(@TrackingNumber, ''),
                ShippedAt = CASE WHEN @DeliveryStatus = N'Отправлен' AND ShippedAt IS NULL THEN SYSDATETIME() ELSE ShippedAt END,
                DeliveredAt = CASE WHEN @DeliveryStatus = N'Доставлен' THEN SYSDATETIME() ELSE DeliveredAt END
            WHERE Id = @OrderId AND DeliveryRequired = 1;
            """;

        await ExecuteAsync(sql, ("@OrderId", orderId), ("@DeliveryStatus", deliveryStatus), ("@TrackingNumber", trackingNumber ?? ""));
    }

    private async Task ExecuteAsync(string sql, params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var parameter in parameters)
        {
            command.Add(parameter.Name, parameter.Value);
        }

        await command.ExecuteNonQueryAsync();
    }
}

internal static class SqlCommandExtensions
{
    public static void Add(this SqlCommand command, string name, object? value)
    {
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);
    }
}

internal static class SqlDataReaderExtensions
{
    public static int GetInt32(this SqlDataReader reader, string name) => reader.GetInt32(reader.GetOrdinal(name));

    public static string GetString(this SqlDataReader reader, string name) => reader.GetString(reader.GetOrdinal(name));

    public static decimal GetDecimal(this SqlDataReader reader, string name) => reader.GetDecimal(reader.GetOrdinal(name));

    public static bool GetBoolean(this SqlDataReader reader, string name) => reader.GetBoolean(reader.GetOrdinal(name));

    public static DateTime GetDateTime(this SqlDataReader reader, string name) => reader.GetDateTime(reader.GetOrdinal(name));

    public static string? GetNullableString(this SqlDataReader reader, string name)
    {
        var ordinal = reader.GetOrdinal(name);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    public static decimal? GetNullableDecimal(this SqlDataReader reader, string name)
    {
        var ordinal = reader.GetOrdinal(name);
        return reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);
    }
}
