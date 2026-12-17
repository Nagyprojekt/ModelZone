using System.Windows;
using System.Windows.Controls;
using LegoMakettApp.Models;
using LegoMakettApp.Services;

namespace LegoMakettApp.Views;

public partial class InventoryView : UserControl
{
    private readonly WorkshopStore _store;

    public InventoryView(WorkshopStore store)
    {
        InitializeComponent();
        _store = store;
        _store.DataChanged += Refresh;
        Refresh();
    }

    public void Refresh()
    {
        if (InventoryDataGrid == null) return;

        var lowOnly = LowStockOnlyCheck?.IsChecked == true;
        InventoryDataGrid.ItemsSource = lowOnly
            ? _store.Products.Where(p => p.IsLowStock).ToList()
            : _store.Products.ToList();

        var totalUnits = _store.Products.Sum(p => p.AvailableStock);
        var lowCount = _store.Products.Count(p => p.IsLowStock);

        InventorySummaryUnitsText.Text = $"Összesen {totalUnits} db raktáron";
        InventoryAlertBannerText.Text = lowCount > 0
            ? $"{lowCount} termék alacsony vagy kifogyott készleten van — érdemes utánrendelni."
            : "Minden LEGO készlet és makett optimális raktárszinten van.";
    }

    private void LowStockOnlyCheck_Changed(object sender, RoutedEventArgs e) => Refresh();

    private async void IncreaseStock_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not ProductItem product) return;

        var updated = product.Clone();
        updated.Stock += 1;

        try
        {
            await _store.UpdateStockAsync(updated);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Hiba a készlet frissítésekor: {ex.Message}", "Adatkezelési hiba", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void DecreaseStock_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not ProductItem product || product.AvailableStock <= 0) return;

        var updated = product.Clone();
        updated.Stock -= 1;

        try
        {
            await _store.UpdateStockAsync(updated);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Hiba a készlet frissítésekor: {ex.Message}", "Adatkezelési hiba", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
