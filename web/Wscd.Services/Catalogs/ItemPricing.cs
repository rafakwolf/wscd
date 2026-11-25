using Wscd.Domain.Catalogs;
using Wscd.Domain.Inventory;

namespace Wscd.Services.Catalogs;

internal static class ItemPricing
{
    private const decimal MaxLineTotal = 9_999_999_999.99m;

    internal static bool IsValid(int quantity, decimal discountPercent) =>
        quantity > 0 && discountPercent is >= 0 and <= 100;

    internal static (decimal Price, decimal Discount, decimal Total)? Calculate(
        Product product, Promotion? promotion, DateOnly date, int quantity, decimal discountPercent)
    {
        var price = promotion is not null && date >= promotion.StartDate && date <= promotion.EndDate
            ? promotion.PromotionPrice
            : product.SalePrice;
        var discount = decimal.Round(discountPercent, 2, MidpointRounding.AwayFromZero);
        var total = WithDiscount(quantity * price, discount);
        return price < 0 || total > MaxLineTotal ? null : (price, discount, total);
    }

    internal static bool ValidDocumentDiscount(decimal percent) =>
        percent is >= 0 and <= 100 && decimal.Round(percent, 2) == percent;

    internal static void ApplyDocumentDiscount(IEnumerable<IPricedItem> items, decimal percent)
    {
        var subtotal = 0m;
        var previousNet = 0m;
        foreach (var item in items.OrderBy(item => item.ProductId))
        {
            subtotal += WithDiscount(item.Quantity * item.UnitPrice, item.DiscountPercent);
            var net = WithDiscount(subtotal, percent);
            item.Total = net - previousNet;
            previousNet = net;
        }
    }

    private static decimal WithDiscount(decimal amount, decimal percent) =>
        decimal.Round(amount * (100 - percent) / 100, 2, MidpointRounding.AwayFromZero);
}
