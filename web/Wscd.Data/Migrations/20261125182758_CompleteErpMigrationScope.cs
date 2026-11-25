using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wscd.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompleteErpMigrationScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AccountsReceivable_IDOrganization_IDSale",
                table: "AccountsReceivable");

            migrationBuilder.DropIndex(
                name: "IX_AccountsPayable_IDOrganization_IDPurchase",
                table: "AccountsPayable");

            migrationBuilder.AddColumn<int>(
                name: "CancellationMethod",
                table: "Sales",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DocumentDiscountPercent",
                table: "Sales",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "IDCancellationCashAccount",
                table: "Sales",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Discount",
                table: "SalePayments",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Interest",
                table: "SalePayments",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Penalty",
                table: "SalePayments",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DocumentDiscountPercent",
                table: "Quotations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsPaidAtCheckout",
                table: "Purchases",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ReversalReason",
                table: "Purchases",
                type: "character varying(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ReversedDate",
                table: "Purchases",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MarginAtReceipt",
                table: "PurchaseItems",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SalePriceAtReceipt",
                table: "PurchaseItems",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StockRevisionAtReceipt",
                table: "PurchaseItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StockWithdrawalRevision",
                table: "Products",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<decimal>(
                name: "Discount",
                table: "PayablePayments",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Interest",
                table: "PayablePayments",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Penalty",
                table: "PayablePayments",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "Organizations",
                type: "character varying(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Organizations",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EnforceCreditLimit",
                table: "Organizations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LegalName",
                table: "Organizations",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumCustomerAge",
                table: "Organizations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "Organizations",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxNumber",
                table: "Organizations",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OperationProfileId",
                table: "AspNetUsers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "CancelledDate",
                table: "AccountsPayable",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CashEntries",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    IDOrganization = table.Column<Guid>(type: "uuid", nullable: false),
                    IDCashAccount = table.Column<int>(type: "integer", nullable: false),
                    IDPurchase = table.Column<int>(type: "integer", nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsExpense = table.Column<bool>(type: "boolean", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Document = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashEntries", x => x.ID);
                    table.CheckConstraint("CK_CashEntries_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_CashEntries_Method", "\"Method\" IN (1, 2, 3, 4)");
                    table.ForeignKey(
                        name: "FK_CashEntries_CashAccounts_IDOrganization_IDCashAccount",
                        columns: x => new { x.IDOrganization, x.IDCashAccount },
                        principalTable: "CashAccounts",
                        principalColumns: new[] { "IDOrganization", "ID" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashEntries_Purchases_IDOrganization_IDPurchase",
                        columns: x => new { x.IDOrganization, x.IDPurchase },
                        principalTable: "Purchases",
                        principalColumns: new[] { "IDOrganization", "ID" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationProfiles",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    IDOrganization = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Permissions = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationProfiles", x => x.ID);
                    table.UniqueConstraint("AK_OperationProfiles_IDOrganization_ID", x => new { x.IDOrganization, x.ID });
                    table.ForeignKey(
                        name: "FK_OperationProfiles_Organizations_IDOrganization",
                        column: x => x.IDOrganization,
                        principalTable: "Organizations",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_IDOrganization_IDCancellationCashAccount",
                table: "Sales",
                columns: new[] { "IDOrganization", "IDCancellationCashAccount" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Sales_CancellationRefund",
                table: "Sales",
                sql: "(\"IDCancellationCashAccount\" IS NULL AND \"CancellationMethod\" IS NULL)\nOR (\"CancelledAtUtc\" IS NOT NULL AND \"IDCancellationCashAccount\" IS NOT NULL\n    AND \"CancellationMethod\" IS NOT NULL AND \"CancellationMethod\" IN (1, 2, 3, 4))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Sales_DocumentDiscount",
                table: "Sales",
                sql: "\"DocumentDiscountPercent\" BETWEEN 0 AND 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SalePayments_Adjustments",
                table: "SalePayments",
                sql: "\"Interest\" >= 0 AND \"Penalty\" >= 0 AND \"Discount\" >= 0 AND \"Interest\" + \"Penalty\" <= \"Amount\"\nAND \"Amount\" - \"Interest\" - \"Penalty\" + \"Discount\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Quotations_DocumentDiscount",
                table: "Quotations",
                sql: "\"DocumentDiscountPercent\" BETWEEN 0 AND 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PayablePayments_Adjustments",
                table: "PayablePayments",
                sql: "\"Interest\" >= 0 AND \"Penalty\" >= 0 AND \"Discount\" >= 0 AND \"Interest\" + \"Penalty\" <= \"Amount\"\nAND \"Amount\" - \"Interest\" - \"Penalty\" + \"Discount\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Organizations_MinimumCustomerAge",
                table: "Organizations",
                sql: "\"MinimumCustomerAge\" BETWEEN 0 AND 120");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_IDOrganization_OperationProfileId",
                table: "AspNetUsers",
                columns: new[] { "IDOrganization", "OperationProfileId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountsReceivable_IDOrganization_IDSale",
                table: "AccountsReceivable",
                columns: new[] { "IDOrganization", "IDSale" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountsPayable_IDOrganization_IDPurchase",
                table: "AccountsPayable",
                columns: new[] { "IDOrganization", "IDPurchase" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccountsPayable_Cancelled",
                table: "AccountsPayable",
                sql: "\"CancelledDate\" IS NULL OR \"Balance\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CashEntries_IDOrganization_IDCashAccount",
                table: "CashEntries",
                columns: new[] { "IDOrganization", "IDCashAccount" });

            migrationBuilder.CreateIndex(
                name: "IX_CashEntries_IDOrganization_IDPurchase",
                table: "CashEntries",
                columns: new[] { "IDOrganization", "IDPurchase" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashEntries_IDOrganization_OccurredAtUtc",
                table: "CashEntries",
                columns: new[] { "IDOrganization", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_OperationProfiles_IDOrganization_Name",
                table: "OperationProfiles",
                columns: new[] { "IDOrganization", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_OperationProfiles_IDOrganization_OperationProfi~",
                table: "AspNetUsers",
                columns: new[] { "IDOrganization", "OperationProfileId" },
                principalTable: "OperationProfiles",
                principalColumns: new[] { "IDOrganization", "ID" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_CashAccounts_IDOrganization_IDCancellationCashAccount",
                table: "Sales",
                columns: new[] { "IDOrganization", "IDCancellationCashAccount" },
                principalTable: "CashAccounts",
                principalColumns: new[] { "IDOrganization", "ID" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_OperationProfiles_IDOrganization_OperationProfi~",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_Sales_CashAccounts_IDOrganization_IDCancellationCashAccount",
                table: "Sales");

            migrationBuilder.DropTable(
                name: "CashEntries");

            migrationBuilder.DropTable(
                name: "OperationProfiles");

            migrationBuilder.DropIndex(
                name: "IX_Sales_IDOrganization_IDCancellationCashAccount",
                table: "Sales");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Sales_CancellationRefund",
                table: "Sales");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Sales_DocumentDiscount",
                table: "Sales");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SalePayments_Adjustments",
                table: "SalePayments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Quotations_DocumentDiscount",
                table: "Quotations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PayablePayments_Adjustments",
                table: "PayablePayments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Organizations_MinimumCustomerAge",
                table: "Organizations");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_IDOrganization_OperationProfileId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AccountsReceivable_IDOrganization_IDSale",
                table: "AccountsReceivable");

            migrationBuilder.DropIndex(
                name: "IX_AccountsPayable_IDOrganization_IDPurchase",
                table: "AccountsPayable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AccountsPayable_Cancelled",
                table: "AccountsPayable");

            migrationBuilder.DropColumn(
                name: "CancellationMethod",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "DocumentDiscountPercent",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "IDCancellationCashAccount",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "Discount",
                table: "SalePayments");

            migrationBuilder.DropColumn(
                name: "Interest",
                table: "SalePayments");

            migrationBuilder.DropColumn(
                name: "Penalty",
                table: "SalePayments");

            migrationBuilder.DropColumn(
                name: "DocumentDiscountPercent",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "IsPaidAtCheckout",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "ReversalReason",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "ReversedDate",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "MarginAtReceipt",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "SalePriceAtReceipt",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "StockRevisionAtReceipt",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "StockWithdrawalRevision",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Discount",
                table: "PayablePayments");

            migrationBuilder.DropColumn(
                name: "Interest",
                table: "PayablePayments");

            migrationBuilder.DropColumn(
                name: "Penalty",
                table: "PayablePayments");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "EnforceCreditLimit",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "LegalName",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "MinimumCustomerAge",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "TaxNumber",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "OperationProfileId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "CancelledDate",
                table: "AccountsPayable");

            migrationBuilder.CreateIndex(
                name: "IX_AccountsReceivable_IDOrganization_IDSale",
                table: "AccountsReceivable",
                columns: new[] { "IDOrganization", "IDSale" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountsPayable_IDOrganization_IDPurchase",
                table: "AccountsPayable",
                columns: new[] { "IDOrganization", "IDPurchase" },
                unique: true);
        }
    }
}
