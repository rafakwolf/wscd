using Wscd.Services.Reports;

namespace Wscd.UnitTests;

public sealed class CustomerBirthdayReportServiceTests
{
    [Theory]
    [InlineData(0, 1, 31)]
    [InlineData(13, 1, 31)]
    [InlineData(2, 0, 29)]
    [InlineData(2, 1, 32)]
    [InlineData(2, 29, 28)]
    public async Task InvalidMonthOrDaysDoNotQueryCustomers(int month, int fromDay, int throughDay)
    {
        var store = new Store();
        var report = await new CustomerBirthdayReportService(store).GetByMonthAsync(month, fromDay, throughDay);

        Assert.Null(report);
        Assert.Null(store.MonthFilter);
    }

    [Fact]
    public async Task BirthdayAndBirthDateFiltersAllowSingleDayAndRejectReversedDates()
    {
        var store = new Store();
        var service = new CustomerBirthdayReportService(store);
        var leapDay = new DateOnly(2000, 2, 29);

        Assert.Empty((await service.GetByMonthAsync(2, 29, 29))!);
        Assert.Equal((2, 29, 29), store.MonthFilter);
        Assert.Null(await service.GetByBirthDateAsync(leapDay, leapDay.AddDays(-1)));
        Assert.Null(store.BirthDateFilter);
        Assert.Empty((await service.GetByBirthDateAsync(leapDay, leapDay))!);
        Assert.Equal((leapDay, leapDay), store.BirthDateFilter);
    }

    private sealed class Store : ICustomerBirthdayReportStore
    {
        public (int Month, int FromDay, int ThroughDay)? MonthFilter { get; private set; }
        public (DateOnly From, DateOnly Through)? BirthDateFilter { get; private set; }

        public Task<IReadOnlyList<CustomerBirthdayRow>> ListByMonthAsync(int month, int fromDay, int throughDay)
        {
            MonthFilter = (month, fromDay, throughDay);
            return Task.FromResult<IReadOnlyList<CustomerBirthdayRow>>([]);
        }

        public Task<IReadOnlyList<CustomerBirthdayRow>> ListByBirthDateAsync(DateOnly from, DateOnly through)
        {
            BirthDateFilter = (from, through);
            return Task.FromResult<IReadOnlyList<CustomerBirthdayRow>>([]);
        }
    }
}
