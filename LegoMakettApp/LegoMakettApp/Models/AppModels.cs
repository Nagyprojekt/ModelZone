using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace LegoMakettApp.Models;

public enum OrderInventoryState
{
    None,
    Reserved,
    Deducted
}

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}

public sealed class OrderItem : ObservableObject
{
    private string _orderId = string.Empty;
    private string _customer = string.Empty;
    private string _product = string.Empty;
    private string _category = "LEGO";
    private string _setCode = string.Empty;
    private int _quantity = 1;
    private int _totalPriceHuf;
    private string _date = string.Empty;
    private string _shippingMethod = "GLS Futár";
    private string _status = "Feldolgozás alatt";
    private OrderInventoryState _inventoryState;

    public string OrderId
    {
        get => _orderId;
        set => SetProperty(ref _orderId, value);
    }

    public string Customer
    {
        get => _customer;
        set => SetProperty(ref _customer, value);
    }

    public string Product
    {
        get => _product;
        set => SetProperty(ref _product, value);
    }

    public string Category
    {
        get => _category;
        set
        {
            if (!SetProperty(ref _category, value)) return;
            OnPropertyChanged(nameof(CategoryBg));
            OnPropertyChanged(nameof(CategoryFg));
        }
    }

    public string SetCode
    {
        get => _setCode;
        set => SetProperty(ref _setCode, value);
    }

    public int Quantity
    {
        get => _quantity;
        set
        {
            if (!SetProperty(ref _quantity, value)) return;
            OnPropertyChanged(nameof(QuantityLabel));
        }
    }

    public int TotalPriceHuf
    {
        get => _totalPriceHuf;
        set
        {
            if (!SetProperty(ref _totalPriceHuf, value)) return;
            OnPropertyChanged(nameof(FormattedTotal));
        }
    }

    public string Date
    {
        get => _date;
        set => SetProperty(ref _date, value);
    }

    public string ShippingMethod
    {
        get => _shippingMethod;
        set => SetProperty(ref _shippingMethod, value);
    }

    public string Status
    {
        get => _status;
        set
        {
            if (!SetProperty(ref _status, value)) return;
            OnPropertyChanged(nameof(StatusBg));
            OnPropertyChanged(nameof(StatusFg));
            OnPropertyChanged(nameof(NextStatusLabel));
            OnPropertyChanged(nameof(CanAdvanceStatus));
        }
    }

    [JsonIgnore]
    public OrderInventoryState InventoryState
    {
        get => _inventoryState;
        set => SetProperty(ref _inventoryState, value);
    }

    [JsonIgnore] public string FormattedTotal => $"{TotalPriceHuf:N0} Ft";
    [JsonIgnore] public string QuantityLabel => $"{Quantity} db";

    [JsonIgnore]
    public string CategoryBg => Category switch
    {
        "LEGO" => "#FEF3C7",
        "Makett" => "#DCFCE7",
        _ => "#E0F2FE"
    };

    [JsonIgnore]
    public string CategoryFg => Category switch
    {
        "LEGO" => "#92400E",
        "Makett" => "#166534",
        _ => "#075985"
    };

    [JsonIgnore]
    public string StatusBg => Status switch
    {
        "Teljesítve" => "#DCFCE7",
        "Feldolgozás alatt" => "#DBEAFE",
        "Csomagolás" => "#EDE9FE",
        "Fizetésre vár" => "#FEF3C7",
        _ => "#F1F5F9"
    };

    [JsonIgnore]
    public string StatusFg => Status switch
    {
        "Teljesítve" => "#166534",
        "Feldolgozás alatt" => "#1E40AF",
        "Csomagolás" => "#5B21B6",
        "Fizetésre vár" => "#92400E",
        _ => "#475569"
    };

    [JsonIgnore] public bool CanAdvanceStatus => Status != "Teljesítve";

    [JsonIgnore]
    public string NextStatusLabel => Status switch
    {
        "Fizetésre vár" => "Indítás: Feldolgozás",
        "Feldolgozás alatt" => "Tovább: Csomagolás",
        "Csomagolás" => "Kész: Teljesítve",
        _ => "Lezárva"
    };

    public OrderItem Clone() => new()
    {
        OrderId = OrderId,
        Customer = Customer,
        Product = Product,
        Category = Category,
        SetCode = SetCode,
        Quantity = Quantity,
        TotalPriceHuf = TotalPriceHuf,
        Date = Date,
        ShippingMethod = ShippingMethod,
        Status = Status,
        InventoryState = InventoryState
    };
}

public sealed class ProductItem : ObservableObject
{
    private string _sku = string.Empty;
    private string _name = string.Empty;
    private string _brand = string.Empty;
    private string _category = "LEGO";
    private string _specLabel = string.Empty;
    private string _description = string.Empty;
    private int _priceHuf;
    private int _minStock = 4;
    private int _maxStock = 25;
    private string _accentHex = "#1D63B8";
    private int _stock;
    private int _reservedStock;

    public string Sku
    {
        get => _sku;
        set => SetProperty(ref _sku, value);
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Brand
    {
        get => _brand;
        set => SetProperty(ref _brand, value);
    }

    public string Category
    {
        get => _category;
        set
        {
            if (!SetProperty(ref _category, value)) return;
            OnPropertyChanged(nameof(CategoryBadgeBg));
            OnPropertyChanged(nameof(CategoryBadgeFg));
        }
    }

    public string SpecLabel
    {
        get => _specLabel;
        set => SetProperty(ref _specLabel, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public int PriceHuf
    {
        get => _priceHuf;
        set
        {
            if (!SetProperty(ref _priceHuf, value)) return;
            OnPropertyChanged(nameof(FormattedPrice));
        }
    }

    public int MinStock
    {
        get => _minStock;
        set
        {
            if (!SetProperty(ref _minStock, value)) return;
            NotifyStockComputed();
        }
    }

    public int MaxStock
    {
        get => _maxStock;
        set
        {
            if (!SetProperty(ref _maxStock, value)) return;
            NotifyStockComputed();
        }
    }

    public string AccentHex
    {
        get => _accentHex;
        set => SetProperty(ref _accentHex, value);
    }

    public int Stock
    {
        get => _stock;
        set
        {
            var clamped = Math.Max(0, value);
            if (!SetProperty(ref _stock, clamped)) return;
            NotifyStockComputed();
        }
    }

    [JsonIgnore]
    public int ReservedStock
    {
        get => _reservedStock;
        set
        {
            if (!SetProperty(ref _reservedStock, Math.Max(0, value))) return;
            NotifyStockComputed();
        }
    }

    private void NotifyStockComputed()
    {
        OnPropertyChanged(nameof(StockLabel));
        OnPropertyChanged(nameof(StockStatus));
        OnPropertyChanged(nameof(StockBadgeBg));
        OnPropertyChanged(nameof(StockBadgeFg));
        OnPropertyChanged(nameof(StockProgress));
        OnPropertyChanged(nameof(IsLowStock));
    }

    [JsonIgnore] public string FormattedPrice => $"{PriceHuf:N0} Ft";
    [JsonIgnore] public int AvailableStock => Math.Max(0, Stock - ReservedStock);
    [JsonIgnore] public string StockLabel => $"{AvailableStock} db raktáron";
    [JsonIgnore] public bool IsLowStock => AvailableStock <= MinStock;

    [JsonIgnore]
    public double StockProgress => MaxStock <= 0
        ? 0
        : Math.Min(100.0, (double)AvailableStock / MaxStock * 100.0);

    [JsonIgnore]
    public string StockStatus => AvailableStock switch
    {
        0 => "Elfogyott",
        _ when Stock <= MinStock => "Alacsony készlet",
        _ => "Raktáron"
    };

    [JsonIgnore]
    public string StockBadgeBg => AvailableStock switch
    {
        0 => "#FEE2E2",
        _ when Stock <= MinStock => "#FEF3C7",
        _ => "#DCFCE7"
    };

    [JsonIgnore]
    public string StockBadgeFg => AvailableStock switch
    {
        0 => "#991B1B",
        _ when Stock <= MinStock => "#92400E",
        _ => "#166534"
    };

    [JsonIgnore]
    public string CategoryBadgeBg => Category switch
    {
        "LEGO" => "#FEF3C7",
        "Makett" => "#DCFCE7",
        _ => "#E0F2FE"
    };

    [JsonIgnore]
    public string CategoryBadgeFg => Category switch
    {
        "LEGO" => "#92400E",
        "Makett" => "#166534",
        _ => "#075985"
    };

    public ProductItem Clone() => new()
    {
        Sku = Sku,
        Name = Name,
        Brand = Brand,
        Category = Category,
        SpecLabel = SpecLabel,
        Description = Description,
        PriceHuf = PriceHuf,
        MinStock = MinStock,
        MaxStock = MaxStock,
        AccentHex = AccentHex,
        Stock = Stock,
        ReservedStock = ReservedStock
    };
}

public sealed class CustomerItem : ObservableObject
{
    private string _customerId = string.Empty;
    private string _name = string.Empty;
    private string _email = string.Empty;
    private string _city = string.Empty;
    private string _favoriteTheme = string.Empty;
    private string _tier = "Gyűjtő";
    private int _orderCount;
    private int _totalSpentHuf;
    private string _lastOrderDate = string.Empty;

    public string CustomerId
    {
        get => _customerId;
        set => SetProperty(ref _customerId, value);
    }

    public string Name
    {
        get => _name;
        set
        {
            if (!SetProperty(ref _name, value)) return;
            OnPropertyChanged(nameof(Initials));
        }
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string City
    {
        get => _city;
        set => SetProperty(ref _city, value);
    }

    public string FavoriteTheme
    {
        get => _favoriteTheme;
        set => SetProperty(ref _favoriteTheme, value);
    }

    public string Tier
    {
        get => _tier;
        set
        {
            if (!SetProperty(ref _tier, value)) return;
            OnPropertyChanged(nameof(TierBg));
            OnPropertyChanged(nameof(TierFg));
        }
    }

    public int OrderCount
    {
        get => _orderCount;
        set => SetProperty(ref _orderCount, value);
    }

    public int TotalSpentHuf
    {
        get => _totalSpentHuf;
        set
        {
            if (!SetProperty(ref _totalSpentHuf, value)) return;
            OnPropertyChanged(nameof(FormattedSpent));
        }
    }

    public string LastOrderDate
    {
        get => _lastOrderDate;
        set => SetProperty(ref _lastOrderDate, value);
    }

    [JsonIgnore]
    public string Initials
    {
        get
        {
            var parts = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
                return $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant();
            return Name.Length >= 2 ? Name[..2].ToUpperInvariant() : Name.ToUpperInvariant();
        }
    }

    [JsonIgnore] public string FormattedSpent => $"{TotalSpentHuf:N0} Ft";

    [JsonIgnore]
    public string TierBg => Tier switch
    {
        "VIP Építő" => "#FEF3C7",
        "Gyűjtő" => "#DBEAFE",
        _ => "#F1F5F9"
    };

    [JsonIgnore]
    public string TierFg => Tier switch
    {
        "VIP Építő" => "#92400E",
        "Gyűjtő" => "#1E40AF",
        _ => "#475569"
    };

    public CustomerItem Clone() => new()
    {
        CustomerId = CustomerId,
        Name = Name,
        Email = Email,
        City = City,
        FavoriteTheme = FavoriteTheme,
        Tier = Tier,
        OrderCount = OrderCount,
        TotalSpentHuf = TotalSpentHuf,
        LastOrderDate = LastOrderDate
    };
}
