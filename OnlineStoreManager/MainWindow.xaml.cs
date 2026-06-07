using OnlineStoreManager.Data;
using OnlineStoreManager.Models;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;

namespace OnlineStoreManager;

public partial class MainWindow : Window
{
    private readonly SqlServerStore _store;
    private readonly ObservableCollection<CartItem> _cartItems = [];
    private Product? _selectedProduct;
    private Customer? _selectedCustomer;

    public MainWindow()
    {
        InitializeComponent();
        var settings = DatabaseSettings.Load();
        _store = new SqlServerStore(settings.ConnectionString);
        ProductTypeComboBox.ItemsSource = ProductTypes.All;
        ProductTypeComboBox.SelectedItem = ProductTypes.Physical;
        CartGrid.ItemsSource = _cartItems;
        SetCartTotal();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshAllAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await RefreshAllAsync();
    }

    private async Task RefreshAllAsync()
    {
        try
        {
            await _store.TestConnectionAsync();
            ConnectionStatusText.Text = "Подключено к SQL Server. Для изменения строки подключения используйте appsettings.json.";
            await RefreshProductsAsync();
            await RefreshCustomersAsync();
            await RefreshOrdersAsync();
        }
        catch (Exception ex)
        {
            ConnectionStatusText.Text = "Нет подключения к базе данных.";
            MessageBox.Show(ex.Message, "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task RefreshProductsAsync()
    {
        var products = await _store.GetProductsAsync();
        ProductsGrid.ItemsSource = products;
        OrderProductComboBox.ItemsSource = products.Where(x => x.IsActive).ToList();
    }

    private async Task RefreshCustomersAsync()
    {
        var customers = await _store.GetCustomersAsync();
        CustomersGrid.ItemsSource = customers;
        OrderCustomerComboBox.ItemsSource = customers;
    }

    private async Task RefreshOrdersAsync()
    {
        OrdersGrid.ItemsSource = await _store.GetOrdersAsync();
    }

    private void ProductsGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        _selectedProduct = ProductsGrid.SelectedItem as Product;
        if (_selectedProduct is null)
        {
            return;
        }

        ProductSkuTextBox.Text = _selectedProduct.Sku;
        ProductNameTextBox.Text = _selectedProduct.Name;
        ProductTypeComboBox.SelectedItem = _selectedProduct.ProductType;
        ProductPriceTextBox.Text = _selectedProduct.Price.ToString("0.##", CultureInfo.CurrentCulture);
        ProductStockTextBox.Text = _selectedProduct.StockQuantity.ToString(CultureInfo.CurrentCulture);
        ProductDownloadUrlTextBox.Text = _selectedProduct.DigitalDownloadUrl ?? "";
        ProductWeightTextBox.Text = _selectedProduct.WeightKg?.ToString("0.###", CultureInfo.CurrentCulture) ?? "";
        ProductIsActiveCheckBox.IsChecked = _selectedProduct.IsActive;
        UpdateProductFieldAvailability();
    }

    private void ProductTypeComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        UpdateProductFieldAvailability();
    }

    private void UpdateProductFieldAvailability()
    {
        var isDigital = (ProductTypeComboBox.SelectedItem as string) == ProductTypes.Digital;
        ProductDownloadUrlTextBox.IsEnabled = isDigital;
        ProductWeightTextBox.IsEnabled = !isDigital;
        ProductStockTextBox.IsEnabled = !isDigital;
    }

    private void NewProduct_Click(object sender, RoutedEventArgs e)
    {
        _selectedProduct = null;
        ProductsGrid.SelectedItem = null;
        ProductSkuTextBox.Text = "";
        ProductNameTextBox.Text = "";
        ProductTypeComboBox.SelectedItem = ProductTypes.Physical;
        ProductPriceTextBox.Text = "0";
        ProductStockTextBox.Text = "0";
        ProductDownloadUrlTextBox.Text = "";
        ProductWeightTextBox.Text = "";
        ProductIsActiveCheckBox.IsChecked = true;
    }

    private async void SaveProduct_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var product = ReadProductForm();
            product.Id = _selectedProduct?.Id ?? 0;
            await _store.SaveProductAsync(product);
            await RefreshProductsAsync();
            MessageBox.Show("Товар сохранен.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка сохранения товара", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void DeleteProduct_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedProduct is null)
        {
            return;
        }

        await _store.DeleteProductAsync(_selectedProduct.Id);
        await RefreshProductsAsync();
    }

    private Product ReadProductForm()
    {
        var productType = ProductTypeComboBox.SelectedItem as string ?? ProductTypes.Physical;
        if (string.IsNullOrWhiteSpace(ProductSkuTextBox.Text) || string.IsNullOrWhiteSpace(ProductNameTextBox.Text))
        {
            throw new InvalidOperationException("Укажите SKU и название товара.");
        }

        if (!TryParseDecimal(ProductPriceTextBox.Text, out var price) || price < 0)
        {
            throw new InvalidOperationException("Цена должна быть неотрицательным числом.");
        }

        var stock = 0;
        if (productType == ProductTypes.Physical && (!int.TryParse(ProductStockTextBox.Text, out stock) || stock < 0))
        {
            throw new InvalidOperationException("Остаток физического товара должен быть неотрицательным целым числом.");
        }

        decimal? weight = null;
        if (productType == ProductTypes.Physical && !string.IsNullOrWhiteSpace(ProductWeightTextBox.Text))
        {
            if (!TryParseDecimal(ProductWeightTextBox.Text, out var parsedWeight) || parsedWeight < 0)
            {
                throw new InvalidOperationException("Вес должен быть неотрицательным числом.");
            }

            weight = parsedWeight;
        }

        return new Product
        {
            Sku = ProductSkuTextBox.Text.Trim(),
            Name = ProductNameTextBox.Text.Trim(),
            ProductType = productType,
            Price = price,
            StockQuantity = productType == ProductTypes.Digital ? 0 : stock,
            DigitalDownloadUrl = productType == ProductTypes.Digital ? NullIfWhiteSpace(ProductDownloadUrlTextBox.Text) : null,
            WeightKg = productType == ProductTypes.Physical ? weight : null,
            IsActive = ProductIsActiveCheckBox.IsChecked == true
        };
    }

    private void CustomersGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        _selectedCustomer = CustomersGrid.SelectedItem as Customer;
        if (_selectedCustomer is null)
        {
            return;
        }

        CustomerNameTextBox.Text = _selectedCustomer.FullName;
        CustomerEmailTextBox.Text = _selectedCustomer.Email;
        CustomerPhoneTextBox.Text = _selectedCustomer.Phone ?? "";
        CustomerAddressTextBox.Text = _selectedCustomer.Address ?? "";
    }

    private void NewCustomer_Click(object sender, RoutedEventArgs e)
    {
        _selectedCustomer = null;
        CustomersGrid.SelectedItem = null;
        CustomerNameTextBox.Text = "";
        CustomerEmailTextBox.Text = "";
        CustomerPhoneTextBox.Text = "";
        CustomerAddressTextBox.Text = "";
    }

    private async void SaveCustomer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(CustomerNameTextBox.Text) || string.IsNullOrWhiteSpace(CustomerEmailTextBox.Text))
            {
                throw new InvalidOperationException("Укажите ФИО и email клиента.");
            }

            var customer = new Customer
            {
                Id = _selectedCustomer?.Id ?? 0,
                FullName = CustomerNameTextBox.Text.Trim(),
                Email = CustomerEmailTextBox.Text.Trim(),
                Phone = NullIfWhiteSpace(CustomerPhoneTextBox.Text),
                Address = NullIfWhiteSpace(CustomerAddressTextBox.Text)
            };

            await _store.SaveCustomerAsync(customer);
            await RefreshCustomersAsync();
            MessageBox.Show("Клиент сохранен.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка сохранения клиента", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void DeleteCustomer_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCustomer is null)
        {
            return;
        }

        await _store.DeleteCustomerAsync(_selectedCustomer.Id);
        await RefreshCustomersAsync();
    }

    private void AddCartItem_Click(object sender, RoutedEventArgs e)
    {
        if (OrderProductComboBox.SelectedItem is not Product product)
        {
            MessageBox.Show("Выберите товар.", "Заказ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(OrderQuantityTextBox.Text, out var quantity) || quantity <= 0)
        {
            MessageBox.Show("Количество должно быть положительным целым числом.", "Заказ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var existing = _cartItems.FirstOrDefault(x => x.ProductId == product.Id);
        if (existing is not null)
        {
            existing.Quantity += quantity;
            CartGrid.Items.Refresh();
        }
        else
        {
            _cartItems.Add(new CartItem
            {
                ProductId = product.Id,
                Sku = product.Sku,
                ProductName = product.Name,
                ProductType = product.ProductType,
                Quantity = quantity,
                UnitPrice = product.Price
            });
        }

        SetCartTotal();
    }

    private void ClearCart_Click(object sender, RoutedEventArgs e)
    {
        _cartItems.Clear();
        SetCartTotal();
    }

    private async void CreateOrder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (OrderCustomerComboBox.SelectedItem is not Customer customer)
            {
                throw new InvalidOperationException("Выберите клиента.");
            }

            await _store.CreateOrderAsync(customer.Id, _cartItems.ToList(), NullIfWhiteSpace(ShippingAddressTextBox.Text));
            _cartItems.Clear();
            ShippingAddressTextBox.Text = "";
            SetCartTotal();
            await RefreshProductsAsync();
            await RefreshOrdersAsync();
            MessageBox.Show("Заказ создан.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка создания заказа", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OrdersGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderSummary order)
        {
            OrderItemsGrid.ItemsSource = null;
            TrackingNumberTextBox.Text = "";
            return;
        }

        OrderItemsGrid.ItemsSource = await _store.GetOrderItemsAsync(order.Id);
        TrackingNumberTextBox.Text = order.TrackingNumber ?? "";
    }

    private async void MarkPaid_Click(object sender, RoutedEventArgs e)
    {
        await UpdateSelectedOrderAsync("Оплачен", "Оплачен");
    }

    private async void MarkProcessing_Click(object sender, RoutedEventArgs e)
    {
        await UpdateSelectedOrderAsync("В работе", "Оплачен");
    }

    private async void CancelOrder_Click(object sender, RoutedEventArgs e)
    {
        await UpdateSelectedOrderAsync("Отменен", "Отменен");
    }

    private async void MarkShipped_Click(object sender, RoutedEventArgs e)
    {
        await UpdateSelectedDeliveryAsync("Отправлен");
    }

    private async void MarkDelivered_Click(object sender, RoutedEventArgs e)
    {
        await UpdateSelectedDeliveryAsync("Доставлен");
    }

    private async Task UpdateSelectedOrderAsync(string status, string paymentStatus)
    {
        if (OrdersGrid.SelectedItem is not OrderSummary order)
        {
            return;
        }

        await _store.UpdateOrderStatusAsync(order.Id, status, paymentStatus);
        await RefreshOrdersAsync();
    }

    private async Task UpdateSelectedDeliveryAsync(string deliveryStatus)
    {
        if (OrdersGrid.SelectedItem is not OrderSummary order)
        {
            return;
        }

        if (!order.DeliveryRequired)
        {
            MessageBox.Show("Для этого заказа доставка не требуется.", "Доставка", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        await _store.UpdateDeliveryAsync(order.Id, deliveryStatus, TrackingNumberTextBox.Text.Trim());
        await RefreshOrdersAsync();
    }

    private void SetCartTotal()
    {
        var total = _cartItems.Sum(x => x.LineTotal);
        var delivery = _cartItems.Any(x => x.RequiresDelivery)
            ? "есть физические товары, требуется адрес доставки"
            : "только цифровые товары";
        CartTotalTextBlock.Text = $"Итого: {total:N2}. {delivery}.";
    }

    private static bool TryParseDecimal(string text, out decimal value)
    {
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value)
            || decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    private static string? NullIfWhiteSpace(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
