using Microsoft.AspNetCore.Mvc;
using Wscd.Domain.Catalogs;
using Wscd.Services;
using Wscd.Services.Catalogs;
using Wscd.Services.Organizations;

namespace Wscd.Web.Pages.Catalogs.Customers;

public sealed class EditModel(ICatalogService<Customer> catalog, OrganizationSettingsService settings) : CatalogEditModel<Customer>(catalog)
{
    public override async Task<IActionResult> OnGetAsync([FromRoute] int? id)
    {
        var result = await base.OnGetAsync(id);
        if (id is null && Input.RegistrationDate == default)
        {
            Input.RegistrationDate = BrasiliaClock.Today;
        }

        return result;
    }

    public override async Task<IActionResult> OnPostSaveAsync([FromRoute] int? id)
    {
        var minimum = (await settings.FindAsync())?.MinimumCustomerAge ?? 0;
        if (Input.Type == "F" && !OrganizationSettingsService.MeetsMinimumAge(Input.BirthDate, BrasiliaClock.Today, minimum))
        {
            ModelState.AddModelError(string.Empty, $"Informe uma data de nascimento que atenda à idade mínima de {minimum} anos.");
        }
        return await base.OnPostSaveAsync(id);
    }
}
