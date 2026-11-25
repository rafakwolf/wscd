using Wscd.Services.Sales;

namespace Wscd.UnitTests;

public sealed class InstallmentScheduleTests
{
    [Fact]
    public void SchedulePreservesCentsAndRejectsInvalidCountsAndDates()
    {
        var start = new DateOnly(2026, 11, 25);
        var schedule = InstallmentSchedule.Build(10m, start, 3, 15);
        Assert.Equal(new[]
        {
            new Installment(start, 3.33m),
            new Installment(start.AddDays(15), 3.33m),
            new Installment(start.AddDays(30), 3.34m)
        }, schedule);
        Assert.Null(InstallmentSchedule.Build(.02m, start, 3, 15));
        Assert.Null(InstallmentSchedule.Build(10m, DateOnly.MaxValue, 2, 1));
        Assert.Null(InstallmentSchedule.Build(10m, start, 1, 0));
    }
}
