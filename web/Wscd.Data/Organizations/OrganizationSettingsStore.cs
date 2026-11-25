using Microsoft.EntityFrameworkCore;
using Wscd.Domain.Organizations;
using Wscd.Services.Organizations;

namespace Wscd.Data.Organizations;

public sealed class OrganizationSettingsStore(WscdDbContext db) : IOrganizationSettingsStore
{
    public Task<Organization?> FindAsync() =>
        db.Organizations.AsNoTracking().SingleOrDefaultAsync(organization => organization.Id == db.CurrentOrganizationId);

    public async Task<bool> SaveAsync(string ownerId, OrganizationSettingsInput input)
    {
        var organization = await db.Organizations.SingleOrDefaultAsync(item =>
            item.Id == db.CurrentOrganizationId && item.OwnerUserId == ownerId);
        if (organization is null)
        {
            return false;
        }

        organization.UpdateSettings(input.Name.Trim(), input.LegalName?.Trim(), input.TaxNumber?.Trim(),
            input.Address?.Trim(), input.Phone?.Trim(), input.Email?.Trim(), input.MinimumCustomerAge, input.EnforceCreditLimit);
        await db.SaveChangesAsync();
        return true;
    }
}
