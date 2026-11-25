using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Wscd.Data.Identity;
using Wscd.Services.Organizations;

namespace Wscd.Web.Organizations;

public sealed class OperationPermissionFilter(OperationProfileService profiles) : IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var path = context.ActionDescriptor.ViewEnginePath;
        var user = context.HttpContext.User;
        if (user.IsInRole(ApplicationRoles.Administrator) || user.FindFirst("organization_id") is null)
        {
            await next();
            return;
        }

        if (path.StartsWith("/Development/", StringComparison.Ordinal))
        {
            context.Result = new ForbidResult();
            return;
        }
        var kind = context.RouteData.Values["kind"]?.ToString();
        var handler = context.HandlerMethod?.Name;
        var area = Area(path, kind);
        if (area is not null && (user.FindFirstValue(ClaimTypes.NameIdentifier) is not { } id ||
            !await profiles.AllowsAsync(id, area, RequiredOperation(context, path, handler), handler == "Convert")))
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }

    private static string? Area(string path, string? kind)
    {
        if (path == "/Documents/Print")
        {
            return kind switch { "venda" => "Sales", "orcamento" => "Quotations", "compra" => "Purchases", _ => null };
        }
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            return null;
        }
        if (parts[0] == "Reports")
        {
            return parts[1] switch
            {
                "TitlePositions" or "TitleSettlements" => kind == "a-pagar" ? "Payables" : "Receivables",
                "Sales" or "SellerCommissions" => "Sales",
                "Purchases" => "Purchases",
                "Quotations" => "Quotations",
                _ => "Catalogs"
            };
        }
        return OperationPermissions.Areas.ContainsKey(parts[0]) ? parts[0] : null;
    }

    private static Operation RequiredOperation(PageHandlerExecutingContext context, string path, string? handler)
    {
        if (path.StartsWith("/Reports/", StringComparison.Ordinal) || path == "/Documents/Print" || handler == "Print")
        {
            return Operation.Report;
        }
        var page = path[(path.LastIndexOf('/') + 1)..];
        if (page is "Return" or "Reverse" or "Cancel" || handler == "Reverse")
        {
            return Operation.Reverse;
        }
        var hasId = int.TryParse(context.RouteData.Values["id"]?.ToString(), out var id) && id > 0;
        if (page is "Create" or "Batch" || (page == "Edit" && !hasId))
        {
            return Operation.Create;
        }
        if (HttpMethods.IsGet(context.HttpContext.Request.Method) || HttpMethods.IsHead(context.HttpContext.Request.Method))
        {
            return Operation.View;
        }
        return handler switch
        {
            "Delete" => Operation.Delete,
            "Checkout" or "Complete" or "Reopen" or "Convert" or "Pay" or "Receive" => Operation.Complete,
            _ => Operation.Edit
        };
    }
}
