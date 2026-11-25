using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using Wscd.Data.Identity;
using Wscd.Domain.Catalogs;
using Wscd.Domain.Inventory;
using Wscd.Domain.Organizations;
using Wscd.Domain.Purchases;
using Wscd.Domain.Quotations;
using Wscd.Domain.Sales;
using Wscd.Services.Organizations;

namespace Wscd.Data;

public sealed class WscdDbContext(
    DbContextOptions<WscdDbContext> options,
    ICurrentOrganization currentOrganization)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OperationProfile> OperationProfiles => Set<OperationProfile>();
    public DbSet<ProductGroup> ProductGroups => Set<ProductGroup>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Seller> Sellers => Set<Seller>();
    public DbSet<Bank> Banks => Set<Bank>();
    public DbSet<CashAccount> CashAccounts => Set<CashAccount>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();
    public DbSet<AccountPayable> AccountsPayable => Set<AccountPayable>();
    public DbSet<PayablePayment> PayablePayments => Set<PayablePayment>();
    public DbSet<StockLoss> StockLosses => Set<StockLoss>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SalePayment> SalePayments => Set<SalePayment>();
    public DbSet<CashEntry> CashEntries => Set<CashEntry>();
    public DbSet<SaleReturn> SaleReturns => Set<SaleReturn>();
    public DbSet<AccountReceivable> AccountsReceivable => Set<AccountReceivable>();

    public Guid? CurrentOrganizationId => currentOrganization.OrganizationId;

    private const string SettlementAdjustments = """
        "Interest" >= 0 AND "Penalty" >= 0 AND "Discount" >= 0 AND "Interest" + "Penalty" <= "Amount"
        AND "Amount" - "Interest" - "Penalty" + "Discount" > 0
        """;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Organization>(entity =>
        {
            entity.ToTable("Organizations", table =>
                table.HasCheckConstraint("CK_Organizations_MinimumCustomerAge", "\"MinimumCustomerAge\" BETWEEN 0 AND 120"));
            entity.HasKey(organization => organization.Id).HasName("PK_Organizations");
            entity.Property(organization => organization.Id).HasColumnName("ID");
            entity.Property(organization => organization.Name).HasMaxLength(160).IsRequired();
            entity.Property(organization => organization.LegalName).HasMaxLength(160);
            entity.Property(organization => organization.TaxNumber).HasMaxLength(20);
            entity.Property(organization => organization.Address).HasMaxLength(240);
            entity.Property(organization => organization.Phone).HasMaxLength(30);
            entity.Property(organization => organization.Email).HasMaxLength(160);
            entity.Property(organization => organization.CreatedAtUtc).IsRequired();
            entity.Property(organization => organization.OwnerUserId).HasColumnName("IDOwnerUser");
            entity.HasIndex(organization => organization.OwnerUserId).IsUnique();
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(organization => organization.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(user => user.IsActive).HasDefaultValue(true).IsRequired();
            entity.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(user => user.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(user => user.OrganizationId);
            entity.HasOne(user => user.OperationProfile).WithMany()
                .HasForeignKey(user => new { user.OrganizationId, user.OperationProfileId })
                .HasPrincipalKey(profile => new { profile.OrganizationId, profile.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<OperationProfile>(entity =>
        {
            entity.Property(profile => profile.Id).HasColumnName("ID").ValueGeneratedNever();
            entity.Property(profile => profile.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(profile => profile.Name).HasMaxLength(80);
            entity.HasIndex(profile => new { profile.OrganizationId, profile.Name }).IsUnique();
            entity.HasOne<Organization>().WithMany().HasForeignKey(profile => profile.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        ConfigureCatalog<ProductGroup>(builder, "ProductGroups", 80);
        ConfigureCatalog<Unit>(builder, "Units", 10);
        ConfigureCatalog<Product>(builder, "Products", 80);
        ConfigureCatalog<Customer>(builder, "Customers", 80);
        ConfigureCatalog<Supplier>(builder, "Suppliers", 80);
        ConfigureCatalog<Seller>(builder, "Sellers", 80);
        ConfigureCatalog<Bank>(builder, "Banks", 80);
        ConfigureCatalog<CashAccount>(builder, "CashAccounts", 80);

        builder.Entity<Product>(entity =>
        {
            entity.Property(product => product.Stock).IsConcurrencyToken();
            entity.Property(product => product.StockWithdrawalRevision).IsConcurrencyToken();
            entity.Property(product => product.Barcode).HasMaxLength(13);
            entity.Property(product => product.Reference).HasMaxLength(30);
            entity.Property(product => product.Abbreviation).HasMaxLength(80);
            entity.Property(product => product.SupplierId).HasColumnName("IDSupplier");
            entity.Property(product => product.ProductGroupId).HasColumnName("IDProductGroup");
            entity.Property(product => product.UnitId).HasColumnName("IDUnit");
            entity.Property(product => product.Weight).HasPrecision(12, 3);
            entity.Property(product => product.Cost).HasPrecision(12, 2);
            entity.Property(product => product.MarginPercent).HasPrecision(8, 2);
            entity.Property(product => product.SalePrice).HasPrecision(12, 2);
            entity.Property(product => product.PromotionPrice).HasPrecision(12, 2);
            entity.Property(product => product.Notes).HasColumnType("text");
            entity.HasIndex(product => new { product.OrganizationId, product.Barcode })
                .IsUnique()
                .HasFilter("\"Barcode\" IS NOT NULL");

            entity.HasOne<ProductGroup>()
                .WithMany()
                .HasForeignKey(product => new { product.OrganizationId, product.ProductGroupId })
                .HasPrincipalKey(group => new { group.OrganizationId, group.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Unit>()
                .WithMany()
                .HasForeignKey(product => new { product.OrganizationId, product.UnitId })
                .HasPrincipalKey(unit => new { unit.OrganizationId, unit.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Supplier>()
                .WithMany()
                .HasForeignKey(product => new { product.OrganizationId, product.SupplierId })
                .HasPrincipalKey(supplier => new { supplier.OrganizationId, supplier.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Customer>(entity =>
        {
            entity.Property(customer => customer.Type).HasMaxLength(1).IsRequired();
            entity.Property(customer => customer.Address).HasMaxLength(80);
            entity.Property(customer => customer.PostalCode).HasMaxLength(10);
            entity.Property(customer => customer.Neighborhood).HasMaxLength(80);
            entity.Property(customer => customer.Phone).HasMaxLength(30);
            entity.Property(customer => customer.Fax).HasMaxLength(30);
            entity.Property(customer => customer.City).HasMaxLength(80);
            entity.Property(customer => customer.State).HasMaxLength(2);
            entity.Property(customer => customer.TimeAtAddress).HasMaxLength(80);
            entity.Property(customer => customer.TaxNumber).HasMaxLength(20);
            entity.Property(customer => customer.StateRegistrationOrIdentity).HasMaxLength(30);
            entity.Property(customer => customer.Salary).HasPrecision(12, 2);
            entity.Property(customer => customer.CreditLimit).HasPrecision(12, 2);
            entity.Property(customer => customer.Notes).HasColumnType("text");
            entity.Property(customer => customer.PersonalReferences).HasColumnType("text");
            entity.Property(customer => customer.BusinessReferences).HasColumnType("text");
            entity.HasIndex(customer => new { customer.OrganizationId, customer.TaxNumber })
                .IsUnique()
                .HasFilter("\"TaxNumber\" IS NOT NULL");
            entity.HasIndex(customer => new { customer.OrganizationId, customer.StateRegistrationOrIdentity })
                .IsUnique()
                .HasFilter("\"StateRegistrationOrIdentity\" IS NOT NULL");
        });

        builder.Entity<Supplier>(entity =>
        {
            entity.Property(supplier => supplier.LegalName).HasMaxLength(80);
            entity.Property(supplier => supplier.Address).HasMaxLength(80);
            entity.Property(supplier => supplier.City).HasMaxLength(80);
            entity.Property(supplier => supplier.Neighborhood).HasMaxLength(80);
            entity.Property(supplier => supplier.TaxNumber).HasMaxLength(20);
            entity.Property(supplier => supplier.StateRegistration).HasMaxLength(30);
            entity.Property(supplier => supplier.PostalCode).HasMaxLength(10);
            entity.Property(supplier => supplier.Phone).HasMaxLength(30);
            entity.Property(supplier => supplier.Fax).HasMaxLength(30);
            entity.Property(supplier => supplier.Email).HasMaxLength(80);
            entity.Property(supplier => supplier.State).HasMaxLength(2);
            entity.Property(supplier => supplier.Notes).HasColumnType("text");
            entity.Property(supplier => supplier.SalesContact).HasMaxLength(80);
            entity.Property(supplier => supplier.SalesContactPhone).HasMaxLength(30);
            entity.Property(supplier => supplier.SalesContactEmail).HasMaxLength(80);
            entity.Property(supplier => supplier.Type).HasMaxLength(1).IsRequired();
            entity.HasIndex(supplier => new { supplier.OrganizationId, supplier.TaxNumber })
                .IsUnique()
                .HasFilter("\"TaxNumber\" IS NOT NULL");
        });

        builder.Entity<Seller>(entity => entity.Property(seller => seller.IsActive).HasDefaultValue(true));
        builder.Entity<CashAccount>(entity => entity.Property(account => account.IsInactive).HasDefaultValue(false));

        builder.Entity<CashEntry>(entity =>
        {
            entity.ToTable("CashEntries", table =>
            {
                table.HasCheckConstraint("CK_CashEntries_Amount", "\"Amount\" > 0");
                table.HasCheckConstraint("CK_CashEntries_Method", "\"Method\" IN (1, 2, 3, 4)");
            });
            entity.Property(entry => entry.Id).HasColumnName("ID").ValueGeneratedNever();
            entity.Property(entry => entry.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(entry => entry.CashAccountId).HasColumnName("IDCashAccount");
            entity.Property(entry => entry.PurchaseId).HasColumnName("IDPurchase");
            entity.Property(entry => entry.Amount).HasPrecision(12, 2);
            entity.Property(entry => entry.Description).HasMaxLength(160);
            entity.Property(entry => entry.Document).HasMaxLength(80);
            entity.HasIndex(entry => new { entry.OrganizationId, entry.OccurredAtUtc });
            entity.HasIndex(entry => new { entry.OrganizationId, entry.PurchaseId }).IsUnique();
            entity.HasOne(entry => entry.CashAccount).WithMany()
                .HasForeignKey(entry => new { entry.OrganizationId, entry.CashAccountId })
                .HasPrincipalKey(account => new { account.OrganizationId, account.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(entry => entry.Purchase).WithMany()
                .HasForeignKey(entry => new { entry.OrganizationId, entry.PurchaseId })
                .HasPrincipalKey(purchase => new { purchase.OrganizationId, purchase.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Purchase>(entity =>
        {
            entity.ToTable("Purchases");
            entity.HasKey(purchase => purchase.Id).HasName("PK_Purchases");
            entity.Property(purchase => purchase.Id).HasColumnName("ID").ValueGeneratedOnAdd();
            entity.Property(purchase => purchase.OrganizationId).HasColumnName("IDOrganization").IsRequired();
            entity.Property(purchase => purchase.SupplierId).HasColumnName("IDSupplier");
            entity.Property(purchase => purchase.PurchaseDate).HasColumnName("PurchaseDate");
            entity.Property(purchase => purchase.DueDate).HasColumnName("DueDate");
            entity.Property(purchase => purchase.Notes).HasColumnType("text");
            entity.Property(purchase => purchase.Total).HasPrecision(12, 2);
            entity.Property(purchase => purchase.IsCompleted).HasDefaultValue(false);
            entity.Property(purchase => purchase.ReversalReason).HasMaxLength(240);
            entity.HasAlternateKey(purchase => new { purchase.OrganizationId, purchase.Id });
            entity.HasIndex(purchase => new { purchase.OrganizationId, purchase.PurchaseDate });
            entity.HasIndex(purchase => new { purchase.OrganizationId, purchase.IsCompleted });
            entity.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(purchase => purchase.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(purchase => purchase.Supplier)
                .WithMany()
                .HasForeignKey(purchase => new { purchase.OrganizationId, purchase.SupplierId })
                .HasPrincipalKey(supplier => new { supplier.OrganizationId, supplier.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PurchaseItem>(entity =>
        {
            entity.ToTable("PurchaseItems", table =>
                table.HasCheckConstraint("CK_PurchaseItems_Quantity", "\"Quantity\" > 0"));
            entity.HasKey(item => item.Id).HasName("PK_PurchaseItems");
            entity.Property(item => item.Id).HasColumnName("ID").ValueGeneratedOnAdd();
            entity.Property(item => item.OrganizationId).HasColumnName("IDOrganization").IsRequired();
            entity.Property(item => item.PurchaseId).HasColumnName("IDPurchase");
            entity.Property(item => item.ProductId).HasColumnName("IDProduct");
            entity.Property(item => item.Quantity).IsRequired();
            entity.Property(item => item.UnitCost).HasPrecision(12, 2);
            entity.Property(item => item.MarginAtReceipt).HasPrecision(8, 2);
            entity.Property(item => item.SalePriceAtReceipt).HasPrecision(12, 2);
            entity.HasAlternateKey(item => new { item.OrganizationId, item.Id });
            entity.HasIndex(item => new { item.OrganizationId, item.PurchaseId, item.ProductId }).IsUnique();
            entity.HasIndex(item => new { item.OrganizationId, item.ProductId });
            entity.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(item => item.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Purchase)
                .WithMany(purchase => purchase.Items)
                .HasForeignKey(item => new { item.OrganizationId, item.PurchaseId })
                .HasPrincipalKey(purchase => new { purchase.OrganizationId, purchase.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Product)
                .WithMany()
                .HasForeignKey(item => new { item.OrganizationId, item.ProductId })
                .HasPrincipalKey(product => new { product.OrganizationId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AccountPayable>(entity =>
        {
            entity.ToTable("AccountsPayable", table =>
            {
                table.HasCheckConstraint("CK_AccountsPayable_Balance", "\"Balance\" BETWEEN 0 AND \"Amount\"");
                table.HasCheckConstraint("CK_AccountsPayable_Cancelled", "\"CancelledDate\" IS NULL OR \"Balance\" = 0");
            });
            entity.HasKey(payable => payable.Id).HasName("PK_AccountsPayable");
            entity.Property(payable => payable.Id).HasColumnName("ID").ValueGeneratedOnAdd();
            entity.Property(payable => payable.OrganizationId).HasColumnName("IDOrganization").IsRequired();
            entity.Property(payable => payable.PurchaseId).HasColumnName("IDPurchase");
            entity.Property(payable => payable.SupplierId).HasColumnName("IDSupplier");
            entity.Property(payable => payable.CreatedDate).HasColumnName("CreatedDate");
            entity.Property(payable => payable.DueDate).HasColumnName("DueDate");
            entity.Property(payable => payable.Amount).HasPrecision(12, 2);
            entity.Property(payable => payable.Balance).HasPrecision(12, 2);
            entity.Property(payable => payable.Description).HasMaxLength(160);
            entity.Property(payable => payable.Document).HasMaxLength(80);
            entity.HasAlternateKey(payable => new { payable.OrganizationId, payable.Id });
            entity.HasIndex(payable => new { payable.OrganizationId, payable.PurchaseId });
            entity.HasIndex(payable => new { payable.OrganizationId, payable.DueDate });
            entity.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(payable => payable.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Purchase>()
                .WithMany()
                .HasForeignKey(payable => new { payable.OrganizationId, payable.PurchaseId })
                .HasPrincipalKey(purchase => new { purchase.OrganizationId, purchase.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(payable => payable.Supplier)
                .WithMany()
                .HasForeignKey(payable => new { payable.OrganizationId, payable.SupplierId })
                .HasPrincipalKey(supplier => new { supplier.OrganizationId, supplier.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PayablePayment>(entity =>
        {
            entity.ToTable("PayablePayments", table =>
            {
                table.HasCheckConstraint("CK_PayablePayments_Amount", "\"Amount\" > 0");
                table.HasCheckConstraint("CK_PayablePayments_Method", "\"Method\" IN (1, 2, 3, 4)");
                table.HasCheckConstraint("CK_PayablePayments_Adjustments", SettlementAdjustments);
                table.HasCheckConstraint("CK_PayablePayments_Reversal", ReversalCheck);
            });
            entity.Property(payment => payment.Id).HasColumnName("ID");
            entity.Property(payment => payment.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(payment => payment.AccountPayableId).HasColumnName("IDAccountPayable");
            entity.Property(payment => payment.CashAccountId).HasColumnName("IDCashAccount");
            entity.Property(payment => payment.Amount).HasPrecision(12, 2);
            entity.Property(payment => payment.Interest).HasPrecision(12, 2);
            entity.Property(payment => payment.Penalty).HasPrecision(12, 2);
            entity.Property(payment => payment.Discount).HasPrecision(12, 2);
            entity.Property(payment => payment.ReversalReason).HasMaxLength(240);
            entity.Property(payment => payment.ReversedByUserId).HasMaxLength(450);
            entity.HasOne(payment => payment.Payable).WithMany(account => account.Payments)
                .HasForeignKey(payment => new { payment.OrganizationId, payment.AccountPayableId })
                .HasPrincipalKey(account => new { account.OrganizationId, account.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(payment => payment.CashAccount).WithMany()
                .HasForeignKey(payment => new { payment.OrganizationId, payment.CashAccountId })
                .HasPrincipalKey(account => new { account.OrganizationId, account.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StockLoss>(entity =>
        {
            entity.ToTable("StockLosses", table =>
            {
                table.HasCheckConstraint("CK_StockLosses_Quantity", "\"Quantity\" > 0");
                table.HasCheckConstraint("CK_StockLosses_UnitCost", "\"UnitCost\" >= 0");
                table.HasCheckConstraint("CK_StockLosses_Reason", "\"Reason\" IN ('D', 'V', 'F', 'P', 'O')");
            });
            entity.HasKey(loss => loss.Id).HasName("PK_StockLosses");
            entity.Property(loss => loss.Id).HasColumnName("ID").ValueGeneratedOnAdd();
            entity.Property(loss => loss.OrganizationId).HasColumnName("IDOrganization").IsRequired();
            entity.Property(loss => loss.ProductId).HasColumnName("IDProduct");
            entity.Property(loss => loss.Quantity).IsRequired();
            entity.Property(loss => loss.UnitCost).HasPrecision(12, 2);
            entity.Property(loss => loss.LossDate).IsRequired();
            entity.Property(loss => loss.Reason).HasColumnType("character(1)").HasMaxLength(1).IsRequired();
            entity.Property(loss => loss.Notes).HasColumnType("text");
            entity.HasAlternateKey(loss => new { loss.OrganizationId, loss.Id });
            entity.HasIndex(loss => new { loss.OrganizationId, loss.LossDate });
            entity.HasIndex(loss => new { loss.OrganizationId, loss.ProductId });
            entity.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(loss => loss.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(loss => loss.Product)
                .WithMany()
                .HasForeignKey(loss => new { loss.OrganizationId, loss.ProductId })
                .HasPrincipalKey(product => new { product.OrganizationId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Promotion>(entity =>
        {
            entity.ToTable("Promotions", table =>
            {
                table.HasCheckConstraint("CK_Promotions_RegularPrice", "\"RegularPrice\" > 0");
                table.HasCheckConstraint("CK_Promotions_DiscountPercent", "\"DiscountPercent\" > 0 AND \"DiscountPercent\" < 100");
                table.HasCheckConstraint("CK_Promotions_PromotionPrice", "\"PromotionPrice\" > 0 AND \"PromotionPrice\" < \"RegularPrice\"");
                table.HasCheckConstraint("CK_Promotions_DateRange", "\"StartDate\" <= \"EndDate\"");
            });
            entity.HasKey(promotion => promotion.Id).HasName("PK_Promotions");
            entity.Property(promotion => promotion.Id).HasColumnName("ID").ValueGeneratedOnAdd();
            entity.Property(promotion => promotion.OrganizationId).HasColumnName("IDOrganization").IsRequired();
            entity.Property(promotion => promotion.ProductId).HasColumnName("IDProduct");
            entity.Property(promotion => promotion.RegularPrice).HasPrecision(12, 2);
            entity.Property(promotion => promotion.DiscountPercent).HasPrecision(6, 2);
            entity.Property(promotion => promotion.PromotionPrice).HasPrecision(12, 2);
            entity.Property(promotion => promotion.StartDate).IsRequired();
            entity.Property(promotion => promotion.EndDate).IsRequired();
            entity.HasAlternateKey(promotion => new { promotion.OrganizationId, promotion.Id });
            entity.HasIndex(promotion => new { promotion.OrganizationId, promotion.ProductId }).IsUnique();
            entity.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(promotion => promotion.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(promotion => promotion.Product)
                .WithMany()
                .HasForeignKey(promotion => new { promotion.OrganizationId, promotion.ProductId })
                .HasPrincipalKey(product => new { product.OrganizationId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Quotation>(entity =>
        {
            entity.ToTable("Quotations", table =>
                table.HasCheckConstraint("CK_Quotations_DocumentDiscount", "\"DocumentDiscountPercent\" BETWEEN 0 AND 100"));
            entity.Property(quotation => quotation.Id).HasColumnName("ID");
            entity.Property(quotation => quotation.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(quotation => quotation.CustomerId).HasColumnName("IDCustomer");
            entity.Property(quotation => quotation.SellerId).HasColumnName("IDSeller");
            entity.Property(quotation => quotation.Revision).IsConcurrencyToken();
            entity.Property(quotation => quotation.DocumentDiscountPercent).HasPrecision(5, 2);
            entity.HasIndex(quotation => new { quotation.OrganizationId, quotation.Date });
            entity.HasOne<Organization>().WithMany().HasForeignKey(quotation => quotation.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(quotation => quotation.Customer).WithMany()
                .HasForeignKey(quotation => new { quotation.OrganizationId, quotation.CustomerId })
                .HasPrincipalKey(customer => new { customer.OrganizationId, customer.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(quotation => quotation.Seller).WithMany()
                .HasForeignKey(quotation => new { quotation.OrganizationId, quotation.SellerId })
                .HasPrincipalKey(seller => new { seller.OrganizationId, seller.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<QuotationItem>(entity =>
        {
            entity.ToTable("QuotationItems", table =>
            {
                table.HasCheckConstraint("CK_QuotationItems_Quantity", "\"Quantity\" > 0");
                table.HasCheckConstraint("CK_QuotationItems_Price", "\"UnitPrice\" >= 0 AND \"Total\" >= 0");
                table.HasCheckConstraint("CK_QuotationItems_Discount", "\"DiscountPercent\" BETWEEN 0 AND 100");
            });
            entity.Property(item => item.Id).HasColumnName("ID");
            entity.Property(item => item.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(item => item.QuotationId).HasColumnName("IDQuotation");
            entity.Property(item => item.ProductId).HasColumnName("IDProduct");
            entity.Property(item => item.ProductName).HasMaxLength(80);
            entity.Property(item => item.UnitPrice).HasPrecision(12, 2);
            entity.Property(item => item.DiscountPercent).HasPrecision(5, 2);
            entity.Property(item => item.Total).HasPrecision(12, 2);
            entity.HasIndex(item => new { item.OrganizationId, item.QuotationId, item.ProductId }).IsUnique();
            entity.HasOne<Quotation>().WithMany(quotation => quotation.Items)
                .HasForeignKey(item => new { item.OrganizationId, item.QuotationId })
                .HasPrincipalKey(quotation => new { quotation.OrganizationId, quotation.Id });
            entity.HasOne<Product>().WithMany()
                .HasForeignKey(item => new { item.OrganizationId, item.ProductId })
                .HasPrincipalKey(product => new { product.OrganizationId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Sale>(entity =>
        {
            entity.ToTable("Sales", table =>
            {
                table.HasCheckConstraint("CK_Sales_Cancellation",
                    """
                    ("CancelledAtUtc" IS NULL AND "CancellationReason" IS NULL AND "CancelledByUserId" IS NULL)
                    OR ("CancelledAtUtc" IS NOT NULL AND "CompletedAtUtc" IS NOT NULL
                        AND "CancellationReason" IS NOT NULL AND "CancelledByUserId" IS NOT NULL)
                    """);
                table.HasCheckConstraint("CK_Sales_DocumentDiscount", "\"DocumentDiscountPercent\" BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_Sales_CancellationRefund",
                    """
                    ("IDCancellationCashAccount" IS NULL AND "CancellationMethod" IS NULL)
                    OR ("CancelledAtUtc" IS NOT NULL AND "IDCancellationCashAccount" IS NOT NULL
                        AND "CancellationMethod" IS NOT NULL AND "CancellationMethod" IN (1, 2, 3, 4))
                    """);
            });
            entity.Property(sale => sale.Id).HasColumnName("ID");
            entity.Property(sale => sale.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(sale => sale.CustomerId).HasColumnName("IDCustomer");
            entity.Property(sale => sale.SellerId).HasColumnName("IDSeller");
            entity.Property(sale => sale.QuotationId).HasColumnName("IDQuotation");
            entity.Property(sale => sale.Revision).IsConcurrencyToken();
            entity.Property(sale => sale.DocumentDiscountPercent).HasPrecision(5, 2);
            entity.Property(sale => sale.CancellationReason).HasMaxLength(240);
            entity.Property(sale => sale.CancelledByUserId).HasMaxLength(450);
            entity.Property(sale => sale.CancellationCashAccountId).HasColumnName("IDCancellationCashAccount");
            entity.HasOne(sale => sale.CancellationCashAccount).WithMany()
                .HasForeignKey(sale => new { sale.OrganizationId, sale.CancellationCashAccountId })
                .HasPrincipalKey(account => new { account.OrganizationId, account.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(sale => new { sale.OrganizationId, sale.Date });
            entity.HasOne<Organization>().WithMany().HasForeignKey(sale => sale.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(sale => sale.Customer).WithMany()
                .HasForeignKey(sale => new { sale.OrganizationId, sale.CustomerId })
                .HasPrincipalKey(customer => new { customer.OrganizationId, customer.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(sale => sale.Seller).WithMany()
                .HasForeignKey(sale => new { sale.OrganizationId, sale.SellerId })
                .HasPrincipalKey(seller => new { seller.OrganizationId, seller.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(sale => sale.Quotation).WithOne(quote => quote.Sale)
                .HasForeignKey<Sale>(sale => new { sale.OrganizationId, sale.QuotationId })
                .HasPrincipalKey<Quotation>(quote => new { quote.OrganizationId, quote.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SaleItem>(entity =>
        {
            entity.ToTable("SaleItems", table =>
            {
                table.HasCheckConstraint("CK_SaleItems_Quantity", "\"Quantity\" > 0");
                table.HasCheckConstraint("CK_SaleItems_Price", "\"UnitPrice\" >= 0 AND \"Total\" >= 0");
                table.HasCheckConstraint("CK_SaleItems_Discount", "\"DiscountPercent\" BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_SaleItems_Commission", "\"CommissionPercent\" BETWEEN 0 AND 100");
            });
            entity.Property(item => item.Id).HasColumnName("ID");
            entity.Property(item => item.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(item => item.SaleId).HasColumnName("IDSale");
            entity.Property(item => item.ProductId).HasColumnName("IDProduct");
            entity.Property(item => item.ProductName).HasMaxLength(80);
            entity.Property(item => item.UnitPrice).HasPrecision(12, 2);
            entity.Property(item => item.DiscountPercent).HasPrecision(5, 2);
            entity.Property(item => item.CommissionPercent).HasPrecision(5, 2).HasDefaultValue(0m);
            entity.Property(item => item.Total).HasPrecision(12, 2);
            entity.HasIndex(item => new { item.OrganizationId, item.SaleId, item.ProductId }).IsUnique();
            entity.HasOne<Sale>().WithMany(sale => sale.Items)
                .HasForeignKey(item => new { item.OrganizationId, item.SaleId })
                .HasPrincipalKey(sale => new { sale.OrganizationId, sale.Id });
            entity.HasOne<Product>().WithMany()
                .HasForeignKey(item => new { item.OrganizationId, item.ProductId })
                .HasPrincipalKey(product => new { product.OrganizationId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AccountReceivable>(entity =>
        {
            entity.ToTable("AccountsReceivable", table =>
                table.HasCheckConstraint("CK_AccountsReceivable_Balance", "\"Amount\" > 0 AND \"Balance\" BETWEEN 0 AND \"Amount\""));
            entity.Property(account => account.Id).HasColumnName("ID");
            entity.Property(account => account.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(account => account.SaleId).HasColumnName("IDSale");
            entity.Property(account => account.CustomerId).HasColumnName("IDCustomer");
            entity.Property(account => account.Description).HasMaxLength(160);
            entity.Property(account => account.Document).HasMaxLength(80);
            entity.Property(account => account.Amount).HasPrecision(14, 2);
            entity.Property(account => account.Balance).HasPrecision(14, 2);
            entity.HasIndex(account => new { account.OrganizationId, account.DueDate });
            entity.HasOne(account => account.Sale).WithMany(sale => sale.Receivables)
                .HasForeignKey(account => new { account.OrganizationId, account.SaleId })
                .HasPrincipalKey(sale => new { sale.OrganizationId, sale.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(account => account.Customer).WithMany()
                .HasForeignKey(account => new { account.OrganizationId, account.CustomerId })
                .HasPrincipalKey(customer => new { customer.OrganizationId, customer.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SaleReturn>(entity =>
        {
            entity.ToTable("SaleReturns", table => table.HasCheckConstraint("CK_SaleReturns_Amounts",
                """
                "ReceivableReduction" >= 0 AND "RefundAmount" >= 0 AND (
                    ("RefundAmount" = 0 AND "IDCashAccount" IS NULL AND "RefundMethod" IS NULL)
                    OR ("RefundAmount" > 0 AND "IDCashAccount" IS NOT NULL AND "RefundMethod" IS NOT NULL AND "RefundMethod" IN (1, 2, 3, 4))
                )
                """));
            entity.Property(item => item.Id).HasColumnName("ID");
            entity.Property(item => item.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(item => item.SaleId).HasColumnName("IDSale");
            entity.Property(item => item.CashAccountId).HasColumnName("IDCashAccount");
            entity.Property(item => item.Reason).HasMaxLength(240);
            entity.Property(item => item.UserId).HasMaxLength(450);
            entity.Property(item => item.ReceivableReduction).HasPrecision(14, 2);
            entity.Property(item => item.RefundAmount).HasPrecision(14, 2);
            entity.HasOne(item => item.Sale).WithMany(sale => sale.Returns)
                .HasForeignKey(item => new { item.OrganizationId, item.SaleId })
                .HasPrincipalKey(sale => new { sale.OrganizationId, sale.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.CashAccount).WithMany()
                .HasForeignKey(item => new { item.OrganizationId, item.CashAccountId })
                .HasPrincipalKey(account => new { account.OrganizationId, account.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SaleReturnItem>(entity =>
        {
            entity.ToTable("SaleReturnItems", table => table.HasCheckConstraint("CK_SaleReturnItems_Amount",
                "\"Quantity\" > 0 AND \"Amount\" >= 0"));
            entity.HasKey(item => new { item.SaleReturnId, item.SaleItemId });
            entity.Property(item => item.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(item => item.SaleReturnId).HasColumnName("IDSaleReturn");
            entity.Property(item => item.SaleItemId).HasColumnName("IDSaleItem");
            entity.Property(item => item.Amount).HasPrecision(14, 2);
            entity.HasOne<SaleReturn>().WithMany(saleReturn => saleReturn.Items)
                .HasForeignKey(item => new { item.OrganizationId, item.SaleReturnId })
                .HasPrincipalKey(saleReturn => new { saleReturn.OrganizationId, saleReturn.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SaleItem>().WithMany().HasForeignKey(item => new { item.OrganizationId, item.SaleItemId })
                .HasPrincipalKey(item => new { item.OrganizationId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SalePayment>(entity =>
        {
            entity.ToTable("SalePayments", table =>
            {
                table.HasCheckConstraint("CK_SalePayments_Amount", "\"Amount\" > 0");
                table.HasCheckConstraint("CK_SalePayments_Method", "\"Method\" IN (1, 2, 3, 4)");
                table.HasCheckConstraint("CK_SalePayments_Adjustments", SettlementAdjustments);
                table.HasCheckConstraint("CK_SalePayments_Origin", "(\"IDSale\" IS NULL) <> (\"IDAccountReceivable\" IS NULL)");
                table.HasCheckConstraint("CK_SalePayments_Reversal", $"({ReversalCheck}) AND (\"ReversedAtUtc\" IS NULL OR \"IDAccountReceivable\" IS NOT NULL)");
            });
            entity.Property(payment => payment.Id).HasColumnName("ID");
            entity.Property(payment => payment.OrganizationId).HasColumnName("IDOrganization");
            entity.Property(payment => payment.SaleId).HasColumnName("IDSale");
            entity.Property(payment => payment.CashAccountId).HasColumnName("IDCashAccount");
            entity.Property(payment => payment.AccountReceivableId).HasColumnName("IDAccountReceivable");
            entity.Property(payment => payment.Amount).HasPrecision(14, 2);
            entity.Property(payment => payment.Interest).HasPrecision(14, 2);
            entity.Property(payment => payment.Penalty).HasPrecision(14, 2);
            entity.Property(payment => payment.Discount).HasPrecision(14, 2);
            entity.Property(payment => payment.ReversalReason).HasMaxLength(240);
            entity.Property(payment => payment.ReversedByUserId).HasMaxLength(450);
            entity.HasOne(payment => payment.Sale).WithMany(sale => sale.Payments)
                .HasForeignKey(payment => new { payment.OrganizationId, payment.SaleId })
                .HasPrincipalKey(sale => new { sale.OrganizationId, sale.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(payment => payment.Receivable).WithMany(account => account.Payments)
                .HasForeignKey(payment => new { payment.OrganizationId, payment.AccountReceivableId })
                .HasPrincipalKey(account => new { account.OrganizationId, account.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(payment => payment.CashAccount).WithMany()
                .HasForeignKey(payment => new { payment.OrganizationId, payment.CashAccountId })
                .HasPrincipalKey(account => new { account.OrganizationId, account.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        foreach (var entityType in builder.Model.GetEntityTypes()
                     .Where(type => typeof(IOrganizationScoped).IsAssignableFrom(type.ClrType)))
        {
            var property = entityType.ClrType.GetProperty(nameof(IOrganizationScoped.OrganizationId));
            if (property is null)
            {
                continue;
            }

            var entity = Expression.Parameter(entityType.ClrType, "entity");
            var organizationId = Expression.Property(entity, property);
            var currentOrganizationId = Expression.Property(
                Expression.Constant(this),
                nameof(CurrentOrganizationId));
            var filter = Expression.Lambda(
                Expression.Equal(Expression.Convert(organizationId, typeof(Guid?)), currentOrganizationId),
                entity);

            builder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }
    }

    private const string ReversalCheck = "(\"ReversedAtUtc\" IS NULL) = (\"ReversalReason\" IS NULL) AND " +
        "(\"ReversedAtUtc\" IS NULL) = (\"ReversedByUserId\" IS NULL)";

    private static void ConfigureCatalog<TEntity>(ModelBuilder builder, string table, int nameLength)
        where TEntity : class, ICatalogEntity
    {
        builder.Entity<TEntity>(entity =>
        {
            entity.ToTable(table);
            entity.HasKey(item => item.Id).HasName($"PK_{table}");
            entity.Property(item => item.Id).HasColumnName("ID").ValueGeneratedOnAdd();
            entity.Property(item => item.OrganizationId).HasColumnName("IDOrganization").IsRequired();
            entity.Property(item => item.Name).HasMaxLength(nameLength).IsRequired();
            entity.HasAlternateKey(item => new { item.OrganizationId, item.Id });
            entity.HasOne<Organization>()
                .WithMany()
                .HasForeignKey(item => item.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
