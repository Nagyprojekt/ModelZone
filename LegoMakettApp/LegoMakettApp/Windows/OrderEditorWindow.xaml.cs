using System.Windows;
using System.Windows.Controls;
using LegoMakettApp.Models;

namespace LegoMakettApp.Windows;

public partial class OrderEditorWindow : Window
{
    private readonly IReadOnlyList<ProductItem> _products;
    private readonly OrderItem? _existingOrder;
    private readonly string _generatedId;

    public OrderItem? ResultOrder { get; private set; }

    public OrderEditorWindow(IReadOnlyList<ProductItem> products, string generatedId, OrderItem? existingOrder = null)
    {
        InitializeComponent();
        _products = products;
        _generatedId = generatedId;
        _existingOrder = existingOrder;

        ProductCombo.ItemsSource = _products;

        if (existingOrder != null)
        {
            Title = $"Rendelés szerkesztése — {existingOrder.OrderId}";
            WindowHeadingText.Text = "Rendelés szerkesztése";
            OrderIdSubtitleText.Text = $"PUT /api/orders/{existingOrder.OrderId}";
            OrderCodeBadgeText.Text = existingOrder.OrderId;

            CustomerBox.Text = existingOrder.Customer;
            QtyBox.Text = existingOrder.Quantity.ToString();

            var matchedProd = _products.FirstOrDefault(p => p.Sku == existingOrder.SetCode || p.Name == existingOrder.Product);
            ProductCombo.SelectedItem = matchedProd ?? _products.FirstOrDefault();

            SelectComboItem(ShippingCombo, existingOrder.ShippingMethod);
            SelectComboItem(StatusCombo, existingOrder.Status);
        }
        else
        {
            OrderCodeBadgeText.Text = generatedId;
            ProductCombo.SelectedIndex = _products.Count > 0 ? 0 : -1;
            ShippingCombo.SelectedIndex = 0;
            StatusCombo.SelectedIndex = 1; // Feldolgozás alatt
            CustomerBox.Focus();
        }

        RecalculateTotal();
    }

    private static void SelectComboItem(ComboBox combo, string text)
    {
        foreach (ComboBoxItem item in combo.Items)
        {
            if (string.Equals(item.Content?.ToString(), text, StringComparison.Ordinal))
            {
                combo.SelectedItem = item;
                return;
            }
        }
        if (combo.Items.Count > 0)
            combo.SelectedIndex = 0;
    }

    private void RecalculateTotal()
    {
        if (ProductCombo?.SelectedItem is not ProductItem product || CalculatedTotalText == null)
            return;

        if (!int.TryParse(QtyBox.Text.Trim(), out var qty) || qty <= 0)
            qty = 1;

        CalculatedTotalText.Text = $"{product.PriceHuf * qty:N0} Ft";
    }

    private void ProductCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => RecalculateTotal();

    private void QtyBox_TextChanged(object sender, TextChangedEventArgs e) => RecalculateTotal();

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var customer = CustomerBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(customer))
        {
            MessageBox.Show("Add meg a vásárló nevét!", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (ProductCombo.SelectedItem is not ProductItem product)
        {
            MessageBox.Show("Válassz egy terméket!", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!int.TryParse(QtyBox.Text.Trim(), out var qty) || qty <= 0)
        {
            MessageBox.Show("Érvényes pozitív darabszámot adj meg!", "Hibás adat", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var shipping = (ShippingCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "GLS Futár";
        var status = (StatusCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Feldolgozás alatt";

        ResultOrder = new OrderItem
        {
            OrderId = _existingOrder?.OrderId ?? _generatedId,
            Customer = customer,
            Product = product.Name,
            Category = product.Category,
            SetCode = product.Sku,
            Quantity = qty,
            TotalPriceHuf = product.PriceHuf * qty,
            Date = _existingOrder?.Date ?? DateTime.Now.ToString("yyyy.MM.dd."),
            ShippingMethod = shipping,
            Status = status
        };

        DialogResult = true;
    }
}
