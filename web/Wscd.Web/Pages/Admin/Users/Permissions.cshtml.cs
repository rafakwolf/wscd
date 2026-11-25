using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wscd.Data.Identity;
using Wscd.Services.Organizations;

namespace Wscd.Web.Pages.Admin.Users;

[Authorize(Roles = ApplicationRoles.Administrator)]
public sealed class PermissionsModel(OperationProfileService profiles) : PageModel
{
    [BindProperty(SupportsGet = true)] public Guid? ProfileId { get; set; }
    [BindProperty] public string? ProfileName { get; set; }
    [BindProperty] public string[] Permissions { get; set; } = [];

    public ProfileAdministration Data { get; private set; } = null!;
    private string OwnerId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        if (await profiles.LoadAsync(OwnerId) is not { } data)
        {
            return Forbid();
        }
        Data = data;
        if (ProfileId.HasValue)
        {
            if (Data.Profiles.SingleOrDefault(profile => profile.Id == ProfileId) is not { } profile)
            {
                return NotFound();
            }
            ProfileName = profile.Name;
            Permissions = profile.Permissions;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (ModelState.IsValid && await profiles.SaveAsync(OwnerId, ProfileId, ProfileName, Permissions))
        {
            TempData["StatusMessage"] = "Perfil salvo.";
            return RedirectToPage();
        }
        ModelState.AddModelError(string.Empty, "Confira o nome, as permissões e se já existe um perfil com esse nome.");
        return await LoadPageAsync();
    }

    public async Task<IActionResult> OnPostAssignAsync(string memberId, Guid? assignment)
    {
        if (ModelState.IsValid && await profiles.AssignAsync(OwnerId, memberId, assignment))
        {
            TempData["StatusMessage"] = "Acesso atualizado.";
            return RedirectToPage();
        }
        ModelState.AddModelError(string.Empty, "Selecione um membro e um perfil desta organização.");
        return await LoadPageAsync();
    }

    private async Task<IActionResult> LoadPageAsync()
    {
        if (await profiles.LoadAsync(OwnerId) is not { } data)
        {
            return Forbid();
        }
        Data = data;
        return Page();
    }
}
