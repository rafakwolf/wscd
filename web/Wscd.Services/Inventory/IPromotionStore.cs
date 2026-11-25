using Wscd.Domain.Inventory;

namespace Wscd.Services.Inventory;

public interface IPromotionStore
{
    Task<IReadOnlyList<PromotionSummary>> ListAsync();
    Task<Promotion?> FindAsync(int id);
    Task<Promotion?> FindByProductAsync(int productId);
    Task<bool> SaveAsync(Promotion promotion);
    Task<bool> DeleteAsync(int id);
    Task<int?> AddBatchAsync(IReadOnlyList<Promotion> promotions);
}

public sealed record PromotionSummary(
    int Id,
    string ProductName,
    decimal RegularPrice,
    decimal DiscountPercent,
    decimal PromotionPrice,
    DateOnly StartDate,
    DateOnly EndDate);
