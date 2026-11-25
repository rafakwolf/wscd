using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wscd.Services;
using Wscd.Services.Reports;

namespace Wscd.Web.Pages.Reports.CustomerBirthdays;

public sealed class IndexModel(CustomerBirthdayReportService reports) : PageModel
{
    public static CultureInfo ReportCulture { get; } = CultureInfo.GetCultureInfo("pt-BR");

    [BindProperty(SupportsGet = true)] public int? Month { get; set; } = BrasiliaClock.Today.Month;
    [BindProperty(SupportsGet = true)] public int? FromDay { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int? ThroughDay { get; set; } = 31;
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? Through { get; set; }

    public IReadOnlyList<CustomerBirthdayRow>? Customers { get; private set; }
    public string? PeriodDescription { get; private set; }
    public string? Error { get; private set; }

    public async Task OnGetAsync()
    {
        if (ModelState.IsValid && Month is int month && FromDay is int fromDay && ThroughDay is int throughDay)
        {
            Customers = await reports.GetByMonthAsync(month, fromDay, throughDay);
            if (Customers is not null)
            {
                PeriodDescription = $"Dias {fromDay} a {throughDay} de {ReportCulture.DateTimeFormat.GetMonthName(month)}";
                return;
            }
        }

        Error = "Selecione um mês e informe um intervalo válido de dias.";
    }

    public async Task OnGetByBirthDateAsync()
    {
        if (ModelState.IsValid && From is DateOnly from && Through is DateOnly through)
        {
            Customers = await reports.GetByBirthDateAsync(from, through);
            if (Customers is not null)
            {
                PeriodDescription = $"Nascimentos de {from.ToString("dd/MM/yyyy", ReportCulture)} a {through.ToString("dd/MM/yyyy", ReportCulture)}";
                return;
            }
        }

        Error = "Informe datas de nascimento válidas, com a data inicial igual ou anterior à final.";
    }
}
