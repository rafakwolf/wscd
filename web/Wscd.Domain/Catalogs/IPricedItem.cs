namespace Wscd.Domain.Catalogs;

public interface IPricedItem
{
    int ProductId { get; }
    int Quantity { get; }
    decimal UnitPrice { get; }
    decimal DiscountPercent { get; }
    decimal Total { get; set; }
}
