using System.Windows;
using System.Windows.Controls;
using LegoMakettApp.Models;
using LegoMakettApp.Services;
using LegoMakettApp.Windows;

namespace LegoMakettApp.Views;

public partial class CustomersView : UserControl
{
    private readonly WorkshopStore _store;

    public CustomersView(WorkshopStore store)
    {
        InitializeComponent();
        _store = store;
        _store.DataChanged += Refresh;
        Refresh();
    }

    public void Refresh()
    {
        if (CustomersSearchBox == null || CustomersDataGrid == null) return;

        var selectedId = (CustomersDataGrid.SelectedItem as CustomerItem)?.CustomerId;
        var query = CustomersSearchBox.Text.Trim();

        var filtered = _store.Customers.Where(c =>
            string.IsNullOrEmpty(query) ||
            c.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            c.City.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            c.FavoriteTheme.Contains(query, StringComparison.OrdinalIgnoreCase)
        ).ToList();

        CustomersDataGrid.ItemsSource = filtered;
        CustomersDataGrid.SelectedItem = (selectedId != null ? filtered.FirstOrDefault(c => c.CustomerId == selectedId) : null) ?? filtered.FirstOrDefault();

        CustomersTotalCountText.Text = $"{_store.Customers.Count} fő";
        CustomersVipCountText.Text = $"{_store.Customers.Count(c => c.Tier == "VIP Építő")} fő";
        CustomersTotalSpentText.Text = $"{_store.Customers.Sum(c => c.TotalSpentHuf):N0} Ft";
    }

    private void CustomersSearchBox_TextChanged(object sender, TextChangedEventArgs e) => Refresh();

    private async void NewCustomer_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CustomerEditorWindow(_store.GenerateNextCustomerId())
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true && dialog.ResultCustomer != null)
        {
            try
            {
                await _store.AddCustomerAsync(dialog.ResultCustomer);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a vásárló mentésekor: {ex.Message}", "Adatkezelési hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void EditCustomer_Click(object sender, RoutedEventArgs e)
    {
        if (CustomersDataGrid.SelectedItem is not CustomerItem customer)
        {
            MessageBox.Show("Előbb válassz ki egy vásárlót a táblázatból!", "Nincs kijelölés", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new CustomerEditorWindow(customer.CustomerId, customer)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true && dialog.ResultCustomer != null)
        {
            try
            {
                await _store.UpdateCustomerAsync(dialog.ResultCustomer);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a vásárló módosításakor: {ex.Message}", "Adatkezelési hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void DeleteCustomer_Click(object sender, RoutedEventArgs e)
    {
        if (CustomersDataGrid.SelectedItem is not CustomerItem customer)
        {
            MessageBox.Show("Előbb válassz ki egy vásárlót a táblázatból!", "Nincs kijelölés", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Biztosan törlöd {customer.Name} adatait?",
            "Vásárló törlése",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            await _store.DeleteCustomerAsync(customer);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Hiba a vásárló törlésekor: {ex.Message}", "Adatkezelési hiba", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
