namespace Wscd.Domain.Organizations;

public sealed class OperationProfile : IOrganizationScoped
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string[] Permissions { get; set; } = [];
}
