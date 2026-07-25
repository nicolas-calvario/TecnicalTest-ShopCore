namespace ShopCore.Domain.Entities;

public sealed class Product
{
    private Product()
    {
    }

    public Product(string sku, string name, decimal price, int stock, string category)
    {
        ValidateDetails(sku, name, price, stock, category);

        Id = Guid.NewGuid();
        Sku = sku.Trim();
        Name = name.Trim();
        Price = price;
        Stock = stock;
        Category = category.Trim();
    }

    public Guid Id { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public byte[] RowVersion { get; private set; } = [];

    public ICollection<OrderItem> OrderItems { get; private set; } = [];
    public ICollection<StockReservationItem> StockReservationItems { get; private set; } = [];

    public void Update(decimal price, int stock)
    {
        EnsureNonNegative(price, nameof(price));
        EnsureNonNegative(stock, nameof(stock));
        Price = price;
        Stock = stock;
    }

    public void AdjustStock(int stock)
    {
        EnsureNonNegative(stock, nameof(stock));
        Stock = stock;
    }

    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        if (Stock < quantity)
            throw new InvalidOperationException("Insufficient stock.");

        Stock -= quantity;
    }

    private static void ValidateDetails(string sku, string name, decimal price, int stock, string category)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("SKU is required.", nameof(sku));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Category is required.", nameof(category));

        EnsureNonNegative(price, nameof(price));
        EnsureNonNegative(stock, nameof(stock));
    }

    private static void EnsureNonNegative(decimal value, string parameterName)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(parameterName, "Value must be greater than or equal to zero.");
    }

    private static void EnsureNonNegative(int value, string parameterName)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(parameterName, "Value must be greater than or equal to zero.");
    }
}
