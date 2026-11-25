using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wscd.Data.Identity;
using Wscd.Services.Organizations;

namespace Wscd.Web.Pages.Admin;

[Authorize(Roles = ApplicationRoles.Administrator)]
public sealed class SettingsModel(OrganizationSettingsService settings) : PageModel
{
    [BindProperty] public OrganizationSettingsInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (await settings.FindAsync() is not { } organization ||
            organization.OwnerUserId != User.FindFirstValue(ClaimTypes.NameIdentifier))
        {
            return Forbid();
        }

        Input = new()
        {
            Name = organization.Name, LegalName = organization.LegalName, TaxNumber = organization.TaxNumber,
            Address = organization.Address, Phone = organization.Phone, Email = organization.Email,
            MinimumCustomerAge = organization.MinimumCustomerAge, EnforceCreditLimit = organization.EnforceCreditLimit
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (User.FindFirstValue(ClaimTypes.NameIdentifier) is not { } ownerId || !await settings.SaveAsync(ownerId, Input))
        {
            return Forbid();
        }

        TempData["StatusMessage"] = "Configurações salvas.";
        return RedirectToPage();
    }
}
