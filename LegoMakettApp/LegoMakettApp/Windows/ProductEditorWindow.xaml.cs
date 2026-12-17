using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LegoMakettApp.Models;
using LegoMakettApp.Services;

namespace LegoMakettApp.Windows;

public partial class ProductEditorWindow : Window
{
    private readonly WorkshopStore? _store;
    private readonly ProductItem? _existingProduct;
    private readonly bool _isEditMode;

    public ProductItem? ResultProduct { get; private set; }

    public ProductEditorWindow(WorkshopStore? store = null, ProductItem? existingProduct = null)
    {
        InitializeComponent();
        _store = store;
        _existingProduct = existingProduct;
        _isEditMode = existingProduct != null;

        if (existingProduct != null)
        {
            Title = $"Termék szerkesztése — {existingProduct.Sku}";
            WindowHeadingText.Text = "Termék szerkesztése";
            EndpointHintText.Text = $"PUT /api/products/{existingProduct.Sku}";
            HeaderSkuText.Text = existingProduct.Sku;
            SaveButton.Content = "Módosítások mentése";

            SkuBox.Text = existingProduct.Sku;
            SkuBox.IsReadOnly = true;
            SkuBox.Background = new SolidColorBrush(Color.FromRgb(241, 245, 249));
            SuggestSkuBtn.Visibility = Visibility.Collapsed;

            BrandBox.Text = existingProduct.Brand;
            NameBox.Text = existingProduct.Name;
            SpecBox.Text = existingProduct.SpecLabel;
            DescriptionBox.Text = existingProduct.Description;
            PriceBox.Text = existingProduct.PriceHuf.ToString();
            StockBox.Text = existingProduct.Stock.ToString();
            MinStockBox.Text = existingProduct.MinStock.ToString();
            MaxStockBox.Text = existingProduct.MaxStock.ToString();

            SelectByContent(CategoryCombo, existingProduct.Category);
            SelectByTag(AccentCombo, existingProduct.AccentHex);
            NameBox.Focus();
        }
        else
        {
            if (_store != null)
                SkuBox.Text = _store.GenerateSuggestedSku("LEGO");
            SkuBox.Focus();
        }

        UpdateLivePreview();
    }

    private static void SelectByContent(ComboBox combo, string text)
    {
        foreach (ComboBoxItem item in combo.Items)
        {
            if (string.Equals(item.Content?.ToString(), text, StringComparison.Ordinal))
            {
                combo.SelectedItem = item;
                return;
            }
        }
    }

    private static void SelectByTag(ComboBox combo, string tag)
    {
        foreach (ComboBoxItem item in combo.Items)
        {
            if (string.Equals(item.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = item;
                return;
            }
        }
    }

    private void ClearValidationError()
    {
        if (ValidationErrorBorder != null)
            ValidationErrorBorder.Visibility = Visibility.Collapsed;
    }

    private void ShowValidationError(string message, Control? focusTarget = null)
    {
        ValidationErrorText.Text = message;
        ValidationErrorBorder.Visibility = Visibility.Visible;
        focusTarget?.Focus();
    }

    private void UpdateLivePreview()
    {
        if (PreviewTitleText == null || CategoryCombo == null)
            return;

        var title = string.IsNullOrWhiteSpace(NameBox.Text) ? "Új termék megnevezése" : NameBox.Text.Trim();
        var category = (CategoryCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "LEGO";
        var hasPrice = int.TryParse(PriceBox.Text.Trim(), out var price) && price >= 0;
        var hasStock = int.TryParse(StockBox.Text.Trim(), out var stock) && stock >= 0;
        var hasMin = int.TryParse(MinStockBox.Text.Trim(), out var minStock) && minStock >= 0;

        HeaderSkuText.Text = string.IsNullOrWhiteSpace(SkuBox.Text) ? "ÚJ TERMÉK" : SkuBox.Text.Trim().ToUpperInvariant();
        PreviewTitleText.Text = title;
        PreviewMetaText.Text = hasPrice ? $"{category} • {price:N0} Ft" : $"{category} • Érvénytelen ár";

        if (!hasStock)
        {
            PreviewStockBadge.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
            PreviewStockText.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
            PreviewStockText.Text = "Érvénytelen készlet";
            return;
        }

        if (stock == 0)
        {
            PreviewStockBadge.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226));
            PreviewStockText.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
            PreviewStockText.Text = "Elfogyott (0 db)";
        }
        else if (hasMin && stock <= minStock)
        {
            PreviewStockBadge.Background = new SolidColorBrush(Color.FromRgb(254, 243, 199));
            PreviewStockText.Foreground = new SolidColorBrush(Color.FromRgb(146, 64, 14));
            PreviewStockText.Text = $"Alacsony készlet ({stock} db)";
        }
        else
        {
            PreviewStockBadge.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231));
            PreviewStockText.Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
            PreviewStockText.Text = $"Raktáron ({stock} db)";
        }
    }

    private void Input_Changed(object sender, TextChangedEventArgs e)
    {
        ClearValidationError();
        UpdateLivePreview();
    }

    private void InputSelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        ClearValidationError();
        UpdateLivePreview();
    }

    private void SuggestSku_Click(object sender, RoutedEventArgs e)
    {
        if (_store == null) return;
        var category = (CategoryCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "LEGO";
        SkuBox.Text = _store.GenerateSuggestedSku(category);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ClearValidationError();

        var sku = SkuBox.Text.Trim();
        var brand = BrandBox.Text.Trim();
        var name = NameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(sku))
        {
            ShowValidationError("A cikkszám (SKU) megadása kötelező.", SkuBox);
            return;
        }

        if (sku.Length > 30)
        {
            ShowValidationError("A cikkszám legfeljebb 30 karakter hosszú lehet.", SkuBox);
            return;
        }

        if (!_isEditMode && _store != null && _store.ProductSkuExists(sku))
        {
            ShowValidationError($"A(z) '{sku}' cikkszám már szerepel a katalógusban. Adj meg egy egyedi cikkszámot!", SkuBox);
            return;
        }

        if (string.IsNullOrWhiteSpace(brand) || brand.Length < 2)
        {
            ShowValidationError("A márka / gyártó neve legalább 2 karakter legyen.", BrandBox);
            return;
        }

        if (string.IsNullOrWhiteSpace(name) || name.Length < 2)
        {
            ShowValidationError("A termék megnevezése kötelező (legalább 2 karakter).", NameBox);
            return;
        }

        var description = DescriptionBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(description) || description.Length < 5)
        {
            ShowValidationError("A termékleírás megadása kötelező (legalább 5 karakter).", DescriptionBox);
            return;
        }

        if (!int.TryParse(PriceBox.Text.Trim(), out var price) || price < 0)
        {
            ShowValidationError("Az ár nemnegatív egész szám legyen (pl. 29990).", PriceBox);
            return;
        }

        if (!int.TryParse(StockBox.Text.Trim(), out var stock) || stock < 0)
        {
            ShowValidationError("A készlet nemnegatív egész szám legyen (0 vagy nagyobb).", StockBox);
            return;
        }

        if (!int.TryParse(MinStockBox.Text.Trim(), out var minStock) || minStock < 0)
        {
            ShowValidationError("A minimum készletküszöb nemnegatív egész szám legyen.", MinStockBox);
            return;
        }

        if (!int.TryParse(MaxStockBox.Text.Trim(), out var maxStock) || maxStock < 1)
        {
            ShowValidationError("A maximum kapacitás legalább 1 legyen.", MaxStockBox);
            return;
        }

        if (maxStock < minStock)
        {
            ShowValidationError("A maximum kapacitás nem lehet kisebb a minimum küszöbnél.", MaxStockBox);
            return;
        }

        var category = (CategoryCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "LEGO";
        var accent = (AccentCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "#1D63B8";

        ResultProduct = new ProductItem
        {
            Sku = sku,
            Name = name,
            Brand = brand,
            Category = category,
            SpecLabel = string.IsNullOrWhiteSpace(SpecBox.Text) ? $"{category} készlet" : SpecBox.Text.Trim(),
            Description = description,
            PriceHuf = price,
            Stock = stock,
            MinStock = minStock,
            MaxStock = Math.Max(maxStock, stock),
            AccentHex = accent
        };

        DialogResult = true;
    }
}
