using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wscd.Domain.Catalogs;
using Wscd.Services;
using Wscd.Services.Catalogs;
using Wscd.Services.Inventory;

namespace Wscd.Web.Pages.Promotions;

public sealed class BatchModel(IPromotionService promotions, ICatalogService<ProductGroup> groups, ICatalogService<Supplier> suppliers)
    : PageModel
{
    [BindProperty] public int? GroupId { get; set; }
    [BindProperty] public int? SupplierId { get; set; }
    [BindProperty] public decimal DiscountPercent { get; set; }
    [BindProperty] public DateOnly StartDate { get; set; } = BrasiliaClock.Today;
    [BindProperty] public DateOnly EndDate { get; set; } = BrasiliaClock.Today;
    public IReadOnlyList<ProductGroup> Groups { get; private set; } = [];
    public IReadOnlyList<Supplier> Suppliers { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Groups = await groups.ListAsync(null);
        Suppliers = await suppliers.ListAsync(null);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid && (GroupId is null || await groups.FindAsync(GroupId.Value) is not null) &&
            (SupplierId is null || await suppliers.FindAsync(SupplierId.Value) is not null) &&
            await promotions.AddBatchAsync(GroupId, SupplierId, DiscountPercent, StartDate, EndDate) is int count)
        {
            TempData["StatusMessage"] = count == 0 ? "Nenhum produto elegível para nova promoção." : $"Promoções criadas: {count}.";
            return RedirectToPage("./Index");
        }

        ModelState.AddModelError(string.Empty, "Escolha somente um grupo ou fornecedor e confira desconto e vigência.");
        await OnGetAsync();
        return Page();
    }
}
