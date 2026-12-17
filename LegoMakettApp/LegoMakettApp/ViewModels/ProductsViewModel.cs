using System.Collections.ObjectModel;
using System.Windows.Input;
using LegoMakettApp.Models;
using LegoMakettApp.Services;

namespace LegoMakettApp.ViewModels;

public sealed class ProductsViewModel : ObservableObject
{
    private readonly WorkshopStore _store;

    private string _searchText = string.Empty;
    private string _selectedCategory = "Összes";
    private int _selectedStockFilterIndex;
    private int _selectedSortIndex;
    private ProductItem? _selectedProduct;
    private string _totalCountText = "0 db";
    private string _legoCountText = "0 db";
    private string _makettCountText = "0 db";
    private string _lowStockCountText = "0 db";
    private bool _isEmpty;

    public ObservableCollection<ProductItem> FilteredProducts { get; } = [];

    public Func<ProductItem?, ProductItem?>? OpenEditorDialog { get; set; }
    public Func<ProductItem, bool>? ConfirmDeleteDialog { get; set; }
    public Action<string>? ShowErrorDialog { get; set; }

    public ICommand AddProductCommand { get; }
    public ICommand EditProductCommand { get; }
    public ICommand DeleteProductCommand { get; }
    public ICommand SetCategoryFilterCommand { get; }
    public ICommand ResetFiltersCommand { get; }

    public ProductsViewModel(WorkshopStore store)
    {
        _store = store;

        AddProductCommand = new AsyncRelayCommand(_ => AddProductAsync());
        EditProductCommand = new AsyncRelayCommand(param => EditProductAsync(param as ProductItem ?? SelectedProduct),
            param => (param as ProductItem ?? SelectedProduct) != null);
        DeleteProductCommand = new AsyncRelayCommand(param => DeleteProductAsync(param as ProductItem ?? SelectedProduct),
            param => (param as ProductItem ?? SelectedProduct) != null);
        SetCategoryFilterCommand = new RelayCommand(param =>
        {
            if (param is string cat)
                SelectedCategory = cat;
        });
        ResetFiltersCommand = new RelayCommand(_ => ResetFilters());

        _store.DataChanged += Refresh;
        Refresh();
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                Refresh();
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
                Refresh();
        }
    }

    public int SelectedStockFilterIndex
    {
        get => _selectedStockFilterIndex;
        set
        {
            if (SetProperty(ref _selectedStockFilterIndex, value))
                Refresh();
        }
    }

    public int SelectedSortIndex
    {
        get => _selectedSortIndex;
        set
        {
            if (SetProperty(ref _selectedSortIndex, value))
                Refresh();
        }
    }

    public ProductItem? SelectedProduct
    {
        get => _selectedProduct;
        set
        {
            if (!SetProperty(ref _selectedProduct, value)) return;
            OnPropertyChanged(nameof(HasSelectedProduct));
            RelayCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasSelectedProduct => SelectedProduct != null;

    public string TotalCountText
    {
        get => _totalCountText;
        private set => SetProperty(ref _totalCountText, value);
    }

    public string LegoCountText
    {
        get => _legoCountText;
        private set => SetProperty(ref _legoCountText, value);
    }

    public string MakettCountText
    {
        get => _makettCountText;
        private set => SetProperty(ref _makettCountText, value);
    }

    public string LowStockCountText
    {
        get => _lowStockCountText;
        private set => SetProperty(ref _lowStockCountText, value);
    }

    public bool IsEmpty
    {
        get => _isEmpty;
        private set => SetProperty(ref _isEmpty, value);
    }

    public void Refresh()
    {
        var prevSku = SelectedProduct?.Sku;
        var query = SearchText.Trim();

        IEnumerable<ProductItem> queryable = _store.Products.Where(p =>
            (SelectedCategory == "Összes" || string.Equals(p.Category, SelectedCategory, StringComparison.Ordinal)) &&
            MatchesStockFilter(p) &&
            (string.IsNullOrEmpty(query) ||
             p.Sku.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             p.Brand.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             p.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             p.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
        );

        queryable = SelectedSortIndex switch
        {
            1 => queryable.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase),
            2 => queryable.OrderBy(p => p.PriceHuf),
            3 => queryable.OrderByDescending(p => p.PriceHuf),
            4 => queryable.OrderBy(p => p.Stock),
            _ => queryable
        };

        var items = queryable.ToList();
        FilteredProducts.Clear();
        foreach (var item in items)
            FilteredProducts.Add(item);

        TotalCountText = $"{_store.Products.Count} db";
        LegoCountText = $"{_store.Products.Count(p => p.Category == "LEGO")} db";
        MakettCountText = $"{_store.Products.Count(p => p.Category != "LEGO")} db";
        LowStockCountText = $"{_store.Products.Count(p => p.IsLowStock)} db";
        IsEmpty = items.Count == 0;

        SelectedProduct = (prevSku != null
            ? items.FirstOrDefault(p => string.Equals(p.Sku, prevSku, StringComparison.OrdinalIgnoreCase))
            : null) ?? items.FirstOrDefault();
    }

    private bool MatchesStockFilter(ProductItem product) => SelectedStockFilterIndex switch
    {
        1 => product.Stock > product.MinStock,
        2 => product.Stock > 0 && product.Stock <= product.MinStock,
        3 => product.Stock == 0,
        _ => true
    };

    public void ResetFilters()
    {
        _searchText = string.Empty;
        _selectedCategory = "Összes";
        _selectedStockFilterIndex = 0;
        _selectedSortIndex = 0;

        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedCategory));
        OnPropertyChanged(nameof(SelectedStockFilterIndex));
        OnPropertyChanged(nameof(SelectedSortIndex));
        Refresh();
    }

    public async Task AddProductAsync()
    {
        var result = OpenEditorDialog?.Invoke(null);
        if (result == null) return;

        try
        {
            var created = await _store.AddProductAsync(result);
            SelectedProduct = FilteredProducts.FirstOrDefault(p => p.Sku == created.Sku) ?? SelectedProduct;
        }
        catch (Exception ex)
        {
            ShowErrorDialog?.Invoke($"Hiba a termék mentésekor: {ex.Message}");
        }
    }

    public async Task EditProductAsync(ProductItem? target)
    {
        if (target == null) return;

        var result = OpenEditorDialog?.Invoke(target);
        if (result == null) return;

        try
        {
            await _store.UpdateProductAsync(result);
            SelectedProduct = FilteredProducts.FirstOrDefault(p => p.Sku == result.Sku) ?? SelectedProduct;
        }
        catch (Exception ex)
        {
            ShowErrorDialog?.Invoke($"Hiba a termék módosításakor: {ex.Message}");
        }
    }

    public async Task DeleteProductAsync(ProductItem? target)
    {
        if (target == null) return;

        var confirmed = ConfirmDeleteDialog?.Invoke(target) ?? true;
        if (!confirmed) return;

        try
        {
            await _store.DeleteProductAsync(target);
        }
        catch (Exception ex)
        {
            ShowErrorDialog?.Invoke($"Hiba a termék törlésekor: {ex.Message}");
        }
    }
}
