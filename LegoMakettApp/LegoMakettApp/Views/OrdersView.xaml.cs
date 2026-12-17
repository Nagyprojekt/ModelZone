using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LegoMakettApp.Models;
using LegoMakettApp.Services;
using LegoMakettApp.Windows;

namespace LegoMakettApp.Views;

public partial class OrdersView : UserControl
{
    private readonly WorkshopStore _store;
    private readonly BrushConverter _brushConverter = new();

    public OrdersView(WorkshopStore store)
    {
        InitializeComponent();
        _store = store;
        _store.DataChanged += Refresh;
        Refresh();
    }

    public void Refresh()
    {
        if (OrdersSearchBox == null || OrdersDataGrid == null) return;

        var selectedId = (OrdersDataGrid.SelectedItem as OrderItem)?.OrderId;
        var query = OrdersSearchBox.Text.Trim();
        string? statusFilter = null;

        if (OrderFilterWaitPay?.IsChecked == true) statusFilter = "Fizetésre vár";
        else if (OrderFilterProcess?.IsChecked == true) statusFilter = "Feldolgozás alatt";
        else if (OrderFilterPack?.IsChecked == true) statusFilter = "Csomagolás";
        else if (OrderFilterDone?.IsChecked == true) statusFilter = "Teljesítve";

        var filtered = _store.Orders.Where(o =>
            (statusFilter == null || o.Status == statusFilter) &&
            (string.IsNullOrEmpty(query) ||
             o.OrderId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             o.Customer.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             o.Product.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             o.SetCode.Contains(query, StringComparison.OrdinalIgnoreCase))
        ).ToList();

        OrdersDataGrid.ItemsSource = filtered;

        var match = selectedId != null ? filtered.FirstOrDefault(o => o.OrderId == selectedId) : null;
        OrdersDataGrid.SelectedItem = match ?? filtered.FirstOrDefault();
        UpdateDetailPanel(OrdersDataGrid.SelectedItem as OrderItem);
    }

    public async void OpenNewOrderDialog()
    {
        var dialog = new OrderEditorWindow(_store.Products.ToList(), _store.GenerateNextOrderId())
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true && dialog.ResultOrder != null)
        {
            try
            {
                await _store.AddOrderAsync(dialog.ResultOrder);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a rendelés mentésekor: {ex.Message}", "Adatkezelési hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private Brush ToBrush(string hex) =>
        (_brushConverter.ConvertFromString(hex) as Brush) ?? Brushes.Gray;

    private void UpdateDetailPanel(OrderItem? order)
    {
        if (order == null)
        {
            OrderDetailPanel.Visibility = Visibility.Collapsed;
            OrderDetailEmptyState.Visibility = Visibility.Visible;
            return;
        }

        OrderDetailEmptyState.Visibility = Visibility.Collapsed;
        OrderDetailPanel.Visibility = Visibility.Visible;

        DetailOrderIdText.Text = order.OrderId;
        DetailCategoryText.Text = order.Category;
        DetailCategoryBadge.Background = ToBrush(order.CategoryBg);
        DetailCategoryText.Foreground = ToBrush(order.CategoryFg);

        DetailStatusText.Text = order.Status;
        DetailStatusBadge.Background = ToBrush(order.StatusBg);
        DetailStatusText.Foreground = ToBrush(order.StatusFg);

        DetailProductText.Text = order.Product;
        DetailSetCodeText.Text = $"Cikkszám: {order.SetCode}";
        DetailCustomerText.Text = order.Customer;
        DetailQtyText.Text = order.QuantityLabel;
        DetailShippingText.Text = order.ShippingMethod;
        DetailDateText.Text = order.Date;
        DetailTotalText.Text = order.FormattedTotal;

        AdvanceStatusBtn.IsEnabled = order.CanAdvanceStatus;
        AdvanceStatusBtn.Content = order.NextStatusLabel;
        AdvanceStatusBtn.Opacity = order.CanAdvanceStatus ? 1.0 : 0.55;
    }

    private void NewOrder_Click(object sender, RoutedEventArgs e) => OpenNewOrderDialog();

    private void OrdersFilter_Changed(object sender, RoutedEventArgs e) => Refresh();

    private void OrdersFilter_Changed(object sender, TextChangedEventArgs e) => Refresh();

    private void OrdersDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => UpdateDetailPanel(OrdersDataGrid.SelectedItem as OrderItem);

    private async void AdvanceOrderStatus_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersDataGrid.SelectedItem is not OrderItem order) return;

        var updated = order.Clone();
        updated.Status = updated.Status switch
        {
            "Fizetésre vár" => "Feldolgozás alatt",
            "Feldolgozás alatt" => "Csomagolás",
            "Csomagolás" => "Teljesítve",
            _ => updated.Status
        };

        try
        {
            await _store.UpdateOrderAsync(updated);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Hiba a státusz frissítésekor: {ex.Message}", "Adatkezelési hiba", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void EditOrder_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersDataGrid.SelectedItem is not OrderItem order) return;

        var dialog = new OrderEditorWindow(_store.Products.ToList(), order.OrderId, order)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true && dialog.ResultOrder != null)
        {
            try
            {
                await _store.UpdateOrderAsync(dialog.ResultOrder);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a rendelés módosításakor: {ex.Message}", "Adatkezelési hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void DeleteOrder_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersDataGrid.SelectedItem is not OrderItem order) return;

        var confirm = MessageBox.Show(
            $"Biztosan törlöd a(z) {order.OrderId} ({order.Product}) rendelést?",
            "Rendelés törlése",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            await _store.DeleteOrderAsync(order);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Hiba a törléskor: {ex.Message}", "Adatkezelési hiba", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
