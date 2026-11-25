namespace Wscd.Services.Sales;

public sealed record Installment(DateOnly DueDate, decimal Amount);

public static class InstallmentSchedule
{
    public const int MaxCount = 60;

    public static IReadOnlyList<Installment>? Build(decimal total, DateOnly firstDueDate, int count, int intervalDays)
    {
        if (total <= 0 || decimal.Round(total, 2) != total || firstDueDate == default ||
            count is < 1 or > MaxCount || intervalDays is < 1 or > 365 ||
            firstDueDate.DayNumber + (count - 1) * intervalDays > DateOnly.MaxValue.DayNumber)
        {
            return null;
        }

        var regularAmount = decimal.Truncate(total * 100 / count) / 100;
        if (regularAmount <= 0)
        {
            return null;
        }

        return Enumerable.Range(0, count).Select(index => new Installment(firstDueDate.AddDays(index * intervalDays),
            index == count - 1 ? total - regularAmount * (count - 1) : regularAmount)).ToArray();
    }
}
