namespace Wscd.Domain.Organizations;

public sealed class Organization
{
    private Organization() { }

    public Organization(string name)
    {
        Id = Guid.NewGuid();
        Name = name;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? OwnerUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string? LegalName { get; private set; }
    public string? TaxNumber { get; private set; }
    public string? Address { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public int MinimumCustomerAge { get; private set; }
    public bool EnforceCreditLimit { get; private set; }

    public void SetOwner(string userId) => OwnerUserId = userId;

    public void UpdateSettings(string name, string? legalName, string? taxNumber, string? address,
        string? phone, string? email, int minimumCustomerAge, bool enforceCreditLimit)
    {
        Name = name;
        LegalName = legalName;
        TaxNumber = taxNumber;
        Address = address;
        Phone = phone;
        Email = email;
        MinimumCustomerAge = minimumCustomerAge;
        EnforceCreditLimit = enforceCreditLimit;
    }
}
