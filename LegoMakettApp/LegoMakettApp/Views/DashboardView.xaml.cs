using System.Windows;
using System.Windows.Controls;
using LegoMakettApp.Services;

namespace LegoMakettApp.Views;

public partial class DashboardView : UserControl
{
    private readonly WorkshopStore _store;

    public event Action? NavigateToOrdersRequested;
    public event Action? NavigateToInventoryRequested;

    public DashboardView(WorkshopStore store)
    {
        InitializeComponent();
        _store = store;
        _store.DataChanged += Refresh;
        Refresh();
    }

    public void Refresh()
    {
        var totalOrders = _store.Orders.Count;
        var completed = _store.Orders.Count(o => o.Status == "Teljesítve");
        var inProgress = totalOrders - completed;
        var totalRevenue = _store.Orders.Sum(o => o.TotalPriceHuf);
        var totalUnits = _store.Products.Sum(p => p.AvailableStock);

        KpiTotalOrdersText.Text = totalOrders.ToString();
        KpiInProgressText.Text = inProgress.ToString();
        KpiCompletedText.Text = completed.ToString();
        KpiProductCountText.Text = _store.Products.Count.ToString();
        KpiTotalUnitsText.Text = $"{totalUnits} db készleten";
        DashboardRevenueText.Text = $"{totalRevenue:N0} Ft";

        RecentOrdersList.ItemsSource = _store.Orders.Take(5).ToList();
        LowStockPreviewList.ItemsSource = _store.Products.Where(p => p.IsLowStock).ToList();

        var totalProducts = Math.Max(1, _store.Products.Count);
        var legoPct = (int)Math.Round(_store.Products.Count(p => p.Category == "LEGO") * 100.0 / totalProducts);
        var makettPct = (int)Math.Round(_store.Products.Count(p => p.Category == "Makett") * 100.0 / totalProducts);
        var accPct = Math.Max(0, 100 - legoPct - makettPct);

        LegoShareBar.Value = legoPct;
        LegoShareText.Text = $"{legoPct}%";
        MakettShareBar.Value = makettPct;
        MakettShareText.Text = $"{makettPct}%";
        AccessoryShareBar.Value = accPct;
        AccessoryShareText.Text = $"{accPct}%";
    }

    private void GoToOrders_Click(object sender, RoutedEventArgs e) => NavigateToOrdersRequested?.Invoke();

    private void GoToInventory_Click(object sender, RoutedEventArgs e) => NavigateToInventoryRequested?.Invoke();
}
