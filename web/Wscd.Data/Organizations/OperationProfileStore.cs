using Microsoft.EntityFrameworkCore;
using Wscd.Domain.Organizations;
using Wscd.Services.Organizations;

namespace Wscd.Data.Organizations;

public sealed class OperationProfileStore(WscdDbContext db) : IOperationProfileStore
{
    public async Task<ProfileAdministration?> LoadAsync(string ownerId)
    {
        if (!await IsOwnerAsync(ownerId))
        {
            return null;
        }

        var profiles = await db.OperationProfiles.AsNoTracking().OrderBy(profile => profile.Name).ToListAsync();
        var members = await db.Users.AsNoTracking().Where(user => user.OrganizationId == db.CurrentOrganizationId && user.Id != ownerId)
            .OrderBy(user => user.Email).Select(user => new ProfileAssignment(user.Id, user.Email ?? user.UserName ?? user.Id, user.OperationProfileId))
            .ToListAsync();
        return new(profiles, members);
    }

    public async Task<bool> SaveAsync(string ownerId, Guid? profileId, string name, string[] permissions)
    {
        if (db.CurrentOrganizationId is not Guid organizationId || !await IsOwnerAsync(ownerId))
        {
            return false;
        }
        var profile = profileId is Guid id ? await db.OperationProfiles.SingleOrDefaultAsync(item => item.Id == id) :
            new OperationProfile { Id = Guid.NewGuid(), OrganizationId = organizationId };
        if (profile is null)
        {
            return false;
        }
        profile.Name = name;
        profile.Permissions = permissions;
        if (profileId is null)
        {
            db.OperationProfiles.Add(profile);
        }
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (Exception exception) when (FinancePersistence.IsWriteConflict(exception))
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool> AssignAsync(string ownerId, string memberId, Guid? profileId)
    {
        if (!await IsOwnerAsync(ownerId) || memberId == ownerId ||
            (profileId.HasValue && !await db.OperationProfiles.AnyAsync(profile => profile.Id == profileId)))
        {
            return false;
        }
        return await db.Users.Where(user => user.Id == memberId && user.OrganizationId == db.CurrentOrganizationId)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.OperationProfileId, profileId)
                .SetProperty(user => user.ConcurrencyStamp, Guid.NewGuid().ToString())) == 1;
    }

    public Task<MemberOperationAccess?> FindAccessAsync(string memberId) =>
        db.Users.AsNoTracking().Where(user => user.Id == memberId && user.OrganizationId == db.CurrentOrganizationId)
            .Select(user => new MemberOperationAccess(user.IsActive,
                user.OperationProfileId == null ? null : user.OperationProfile == null ? Array.Empty<string>() : user.OperationProfile.Permissions))
            .SingleOrDefaultAsync();

    private Task<bool> IsOwnerAsync(string ownerId) => db.Organizations.AnyAsync(organization =>
        organization.Id == db.CurrentOrganizationId && organization.OwnerUserId == ownerId);
}
