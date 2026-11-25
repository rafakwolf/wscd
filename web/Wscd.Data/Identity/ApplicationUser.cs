using Microsoft.AspNetCore.Identity;
using Wscd.Domain.Organizations;

namespace Wscd.Data.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public Guid? OrganizationId { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? OperationProfileId { get; set; }
    public OperationProfile? OperationProfile { get; set; }
}
