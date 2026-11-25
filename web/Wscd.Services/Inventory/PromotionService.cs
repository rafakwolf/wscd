using Wscd.Domain.Catalogs;
using Wscd.Domain.Inventory;
using Wscd.Services.Catalogs;
using Wscd.Services.Organizations;

namespace Wscd.Services.Inventory;

public sealed class PromotionService(
    IPromotionStore store,
    ICatalogService<Product> products,
    ICurrentOrganization currentOrganization) : IPromotionService
{
    public Task<IReadOnlyList<PromotionSummary>> ListAsync() => store.ListAsync();

    public Task<Promotion?> FindAsync(int id) => store.FindAsync(id);

    public async Task<PromotionResult> SaveAsync(
        int id,
        int productId,
        decimal discountPercent,
        DateOnly startDate,
        DateOnly endDate)
    {
        if (currentOrganization.OrganizationId is null || productId <= 0 ||
            discountPercent <= 0 || discountPercent >= 100 ||
            startDate == default || endDate < startDate)
        {
            return new PromotionResult(false, "InvalidPromotion");
        }

        if (id > 0)
        {
            var existing = await store.FindAsync(id);
            if (existing is null || existing.ProductId != productId)
            {
                return new PromotionResult(false, "PromotionNotFound");
            }
        }

        var product = await products.FindAsync(productId);
        if (product is null)
        {
            return new PromotionResult(false, "ProductNotFound");
        }
        if (product.SalePrice <= 0)
        {
            return new PromotionResult(false, "InvalidRegularPrice");
        }

        discountPercent = decimal.Round(discountPercent, 2, MidpointRounding.AwayFromZero);
        var promotionPrice = DiscountedPrice(product.SalePrice, discountPercent);
        if (promotionPrice <= 0 || promotionPrice >= product.SalePrice)
        {
            return new PromotionResult(false, "InvalidDiscount");
        }

        var promotion = new Promotion
        {
            Id = id,
            ProductId = productId,
            RegularPrice = product.SalePrice,
            DiscountPercent = discountPercent,
            PromotionPrice = promotionPrice,
            StartDate = startDate,
            EndDate = endDate
        };

        return await store.SaveAsync(promotion)
            ? new PromotionResult(true)
            : new PromotionResult(false, "PromotionConflict");
    }

    public async Task<PromotionResult> DeleteAsync(int id) =>
        await store.DeleteAsync(id)
            ? new PromotionResult(true)
            : new PromotionResult(false, "PromotionNotFound");

    public async Task<int?> AddBatchAsync(int? groupId, int? supplierId, decimal discountPercent, DateOnly startDate, DateOnly endDate)
    {
        if (currentOrganization.OrganizationId is null || (groupId is null) == (supplierId is null) ||
            groupId is <= 0 || supplierId is <= 0 || discountPercent is <= 0 or >= 100 ||
            decimal.Round(discountPercent, 2) != discountPercent || startDate == default || endDate < startDate)
        {
            return null;
        }

        var candidates = (await products.ListAsync(null))
            .Where(product => (groupId.HasValue ? product.ProductGroupId == groupId : product.SupplierId == supplierId) &&
                product.SalePrice > 0)
            .Select(product => new Promotion
            {
                ProductId = product.Id, RegularPrice = product.SalePrice, DiscountPercent = discountPercent,
                PromotionPrice = DiscountedPrice(product.SalePrice, discountPercent),
                StartDate = startDate, EndDate = endDate
            })
            .Where(promotion => promotion.PromotionPrice > 0 && promotion.PromotionPrice < promotion.RegularPrice)
            .ToArray();
        return await store.AddBatchAsync(candidates);
    }

    public static decimal DiscountedPrice(decimal price, decimal discountPercent) =>
        decimal.Round(price * (100 - discountPercent) / 100, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Recalcula ou remove a promoção de um produto quando o preço regular é alterado.
    /// </summary>
    public static async Task SyncRegularPriceAsync(IPromotionStore? store, int productId, decimal newSalePrice)
    {
        if (store is null || await store.FindByProductAsync(productId) is not { } promotion)
        {
            return;
        }

        if (newSalePrice <= 0)
        {
            await store.DeleteAsync(promotion.Id);
            return;
        }

        var recalculated = DiscountedPrice(newSalePrice, promotion.DiscountPercent);
        if (recalculated <= 0 || recalculated >= newSalePrice)
        {
            await store.DeleteAsync(promotion.Id);
            return;
        }

        promotion.RegularPrice = newSalePrice;
        promotion.PromotionPrice = recalculated;
        await store.SaveAsync(promotion);
    }
}
