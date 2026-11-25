using Wscd.Domain.Organizations;

namespace Wscd.Services.Organizations;

public interface IOperationProfileStore
{
    Task<ProfileAdministration?> LoadAsync(string ownerId);
    Task<bool> SaveAsync(string ownerId, Guid? profileId, string name, string[] permissions);
    Task<bool> AssignAsync(string ownerId, string memberId, Guid? profileId);
    Task<MemberOperationAccess?> FindAccessAsync(string memberId);
}

public sealed record ProfileAssignment(string Id, string Email, Guid? ProfileId);
public sealed record ProfileAdministration(IReadOnlyList<OperationProfile> Profiles, IReadOnlyList<ProfileAssignment> Members);
public sealed record MemberOperationAccess(bool IsActive, string[]? Permissions);

public enum Operation { View, Create, Edit, Complete, Reverse, Delete, Report }

public static class OperationPermissions
{
    public static IReadOnlyDictionary<string, string> Areas { get; } = new Dictionary<string, string>
    {
        ["Catalogs"] = "Cadastros", ["Purchases"] = "Compras", ["Inventory"] = "Perdas de estoque",
        ["Promotions"] = "Promoções", ["Quotations"] = "Orçamentos", ["Sales"] = "Vendas",
        ["Cash"] = "Caixa", ["Payables"] = "Contas a pagar", ["Receivables"] = "Contas a receber"
    };

    public static IReadOnlyDictionary<Operation, string> Actions { get; } = new Dictionary<Operation, string>
    {
        [Operation.View] = "Consultar", [Operation.Create] = "Criar", [Operation.Edit] = "Alterar",
        [Operation.Complete] = "Concluir ou baixar", [Operation.Reverse] = "Estornar ou devolver",
        [Operation.Delete] = "Excluir", [Operation.Report] = "Emitir relatórios"
    };

    public static string Key(string area, Operation action) => $"{area}.{action}";

    public static bool IsKnown(string permission)
    {
        var separator = permission.IndexOf('.');
        return separator > 0 && Areas.ContainsKey(permission[..separator]) &&
            Enum.TryParse<Operation>(permission[(separator + 1)..], out var action) &&
            permission == Key(permission[..separator], action) && Actions.ContainsKey(action);
    }
}

public sealed class OperationProfileService(IOperationProfileStore store)
{
    public Task<ProfileAdministration?> LoadAsync(string ownerId) => store.LoadAsync(ownerId);

    public Task<bool> SaveAsync(string ownerId, Guid? profileId, string? name, string[] permissions)
    {
        var normalized = name?.Trim();
        return normalized is { Length: > 0 and <= 80 } && permissions.All(OperationPermissions.IsKnown)
            ? store.SaveAsync(ownerId, profileId, normalized, permissions.Distinct().ToArray())
            : Task.FromResult(false);
    }

    public Task<bool> AssignAsync(string ownerId, string memberId, Guid? profileId) =>
        store.AssignAsync(ownerId, memberId, profileId);

    public async Task<bool> AllowsAsync(string memberId, string area, Operation operation, bool createsSale = false)
    {
        if (await store.FindAccessAsync(memberId) is not { IsActive: true } access)
        {
            return false;
        }
        return access.Permissions is null || (access.Permissions.Contains(OperationPermissions.Key(area, operation)) &&
            (!createsSale || access.Permissions.Contains(OperationPermissions.Key("Sales", Operation.Create))));
    }
}
