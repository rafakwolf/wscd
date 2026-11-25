using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wscd.Data.Organizations;
using Wscd.Data.Catalogs;
using Wscd.Data.Purchases;
using Wscd.Data.Inventory;
using Wscd.Data.Reports;
using Wscd.Data.Quotations;
using Wscd.Data.Sales;
using Wscd.Domain.Catalogs;
using Wscd.Services.Catalogs;
using Wscd.Services.Organizations;
using Wscd.Services.Purchases;
using Wscd.Services.Inventory;
using Wscd.Services.Reports;
using Wscd.Services.Quotations;
using Wscd.Services.Sales;

namespace Wscd.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddWscdData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<WscdDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IOrganizationStore, OrganizationStore>();
        services.AddScoped<IOrganizationSettingsStore, OrganizationSettingsStore>();
        services.AddScoped<IOperationProfileStore, OperationProfileStore>();
        services.AddScoped(typeof(ICatalogStore<>), typeof(CatalogStore<>));
        services.AddScoped<IPurchaseStore, PurchaseStore>();
        services.AddScoped<IStockLossStore, StockLossStore>();
        services.AddScoped<IPromotionStore, PromotionStore>();
        services.AddScoped<IStockReportStore, StockReportStore>();
        services.AddScoped<ICustomerBirthdayReportStore, CustomerBirthdayReportStore>();
        services.AddScoped<ICashMovementStore, CashMovementStore>();
        services.AddScoped<ICashEntryStore, CashEntryStore>();
        services.AddScoped<ISellerCommissionStore, SellerCommissionStore>();
        services.AddScoped<IPeriodSalesReportStore, PeriodSalesReportStore>();
        services.AddScoped<IQuotationStore, QuotationStore>();
        services.AddScoped<ISaleStore, SaleStore>();
        services.AddScoped<IReceivableStore, ReceivableStore>();
        services.AddScoped<IPayableStore, PayableStore>();
        return services;
    }
}
