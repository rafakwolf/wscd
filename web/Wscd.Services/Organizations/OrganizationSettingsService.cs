using System.ComponentModel.DataAnnotations;
using Wscd.Domain.Organizations;

namespace Wscd.Services.Organizations;

public interface IOrganizationSettingsStore
{
    Task<Organization?> FindAsync();
    Task<bool> SaveAsync(string ownerId, OrganizationSettingsInput input);
}

public sealed class OrganizationSettingsService(IOrganizationSettingsStore store)
{
    public Task<Organization?> FindAsync() => store.FindAsync();

    public Task<bool> SaveAsync(string ownerId, OrganizationSettingsInput input) =>
        !string.IsNullOrWhiteSpace(ownerId) && Validator.TryValidateObject(input, new ValidationContext(input), null, true)
            ? store.SaveAsync(ownerId, input)
            : Task.FromResult(false);

    public static bool MeetsMinimumAge(DateOnly? birthDate, DateOnly today, int minimumAge) =>
        minimumAge == 0 || (birthDate is DateOnly birth && birth <= today && birth.AddYears(minimumAge) <= today);
}

public sealed class OrganizationSettingsInput
{
    [Required, StringLength(160)] public string Name { get; set; } = string.Empty;
    [StringLength(160)] public string? LegalName { get; set; }
    [StringLength(20)] public string? TaxNumber { get; set; }
    [StringLength(240)] public string? Address { get; set; }
    [StringLength(30)] public string? Phone { get; set; }
    [EmailAddress, StringLength(160)] public string? Email { get; set; }
    [Range(0, 120)] public int MinimumCustomerAge { get; set; }
    public bool EnforceCreditLimit { get; set; }
}
