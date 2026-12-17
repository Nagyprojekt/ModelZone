using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LegoMakettApp.Models;
using LegoMakettApp.Services;
using LegoMakettApp.ViewModels;
using LegoMakettApp.Windows;

namespace LegoMakettApp.Views;

public partial class ProductsView : UserControl
{
    private readonly WorkshopStore _store;
    private readonly ProductsViewModel _viewModel;

    public ProductsView(WorkshopStore store)
    {
        InitializeComponent();
        _store = store;

        _viewModel = new ProductsViewModel(store)
        {
            OpenEditorDialog = OpenProductEditorDialog,
            ConfirmDeleteDialog = ConfirmDeleteProduct,
            ShowErrorDialog = message =>
                MessageBox.Show(message, "Hiba", MessageBoxButton.OK, MessageBoxImage.Error)
        };

        DataContext = _viewModel;
    }

    private ProductItem? OpenProductEditorDialog(ProductItem? existing)
    {
        var dialog = new ProductEditorWindow(_store, existing)
        {
            Owner = Window.GetWindow(this)
        };

        return dialog.ShowDialog() == true ? dialog.ResultProduct : null;
    }

    private static bool ConfirmDeleteProduct(ProductItem product)
    {
        var confirm = MessageBox.Show(
            $"Biztosan törlöd a(z) „{product.Name}” ({product.Sku}) terméket?\n\nA művelet a katalógusból és a készletből is eltávolítja a tételt.",
            "Termék törlésének megerősítése",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        return confirm == MessageBoxResult.Yes;
    }

    private void ProductsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_viewModel.EditProductCommand.CanExecute(null))
            _viewModel.EditProductCommand.Execute(null);
    }
}
