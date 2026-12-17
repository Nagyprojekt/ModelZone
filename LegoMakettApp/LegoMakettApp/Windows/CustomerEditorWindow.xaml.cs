using System.Windows;
using System.Windows.Controls;
using LegoMakettApp.Models;

namespace LegoMakettApp.Windows;

public partial class CustomerEditorWindow : Window
{
    private readonly CustomerItem? _existingCustomer;
    private readonly string _generatedId;

    public CustomerItem? ResultCustomer { get; private set; }

    public CustomerEditorWindow(string generatedId, CustomerItem? existingCustomer = null)
    {
        InitializeComponent();
        _generatedId = generatedId;
        _existingCustomer = existingCustomer;

        if (existingCustomer != null)
        {
            Title = $"Vásárló szerkesztése — {existingCustomer.Name}";
            WindowHeadingText.Text = "Vásárló szerkesztése";
            EndpointHintText.Text = $"PUT /api/customers/{existingCustomer.CustomerId}";
            CustomerIdBadge.Text = existingCustomer.CustomerId;

            NameBox.Text = existingCustomer.Name;
            EmailBox.Text = existingCustomer.Email;
            CityBox.Text = existingCustomer.City;
            ThemeBox.Text = existingCustomer.FavoriteTheme;

            foreach (ComboBoxItem item in TierCombo.Items)
            {
                if (string.Equals(item.Content?.ToString(), existingCustomer.Tier, StringComparison.Ordinal))
                {
                    TierCombo.SelectedItem = item;
                    break;
                }
            }
        }
        else
        {
            CustomerIdBadge.Text = generatedId;
            NameBox.Focus();
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var email = EmailBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("A vásárló neve kötelező!", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var tier = (TierCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Gyűjtő";

        ResultCustomer = new CustomerItem
        {
            CustomerId = _existingCustomer?.CustomerId ?? _generatedId,
            Name = name,
            Email = string.IsNullOrWhiteSpace(email) ? "uj.vasarlo@example.hu" : email,
            City = string.IsNullOrWhiteSpace(CityBox.Text) ? "Budapest" : CityBox.Text.Trim(),
            FavoriteTheme = string.IsNullOrWhiteSpace(ThemeBox.Text) ? "LEGO & Makett" : ThemeBox.Text.Trim(),
            Tier = tier,
            OrderCount = _existingCustomer?.OrderCount ?? 0,
            TotalSpentHuf = _existingCustomer?.TotalSpentHuf ?? 0,
            LastOrderDate = _existingCustomer?.LastOrderDate ?? DateTime.Now.ToString("yyyy.MM.dd.")
        };

        DialogResult = true;
    }
}
