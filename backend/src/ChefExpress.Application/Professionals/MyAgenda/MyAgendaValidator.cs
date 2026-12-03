using System.Globalization;

using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.MyAgenda;

/// <summary>Checks agenda changes. "Today" comes from the caller (Brasília time), so tests can fix the day.</summary>
internal static class MyAgendaValidator
{
    public const int MaxMonthsAhead = 6;

    private static readonly DayPeriods[] SinglePeriods = [DayPeriods.Morning, DayPeriods.Afternoon, DayPeriods.Evening];

    public static Dictionary<string, string[]> ValidateSet(DateOnly date, SetAvailableDateRequest request, DateOnly today)
    {
        var errors = ValidateDate(date, today);

        var lastDay = today.AddMonths(MaxMonthsAhead);
        if (date > lastDay)
            errors["date"] = [$"A agenda pode ser aberta até {MaxMonthsAhead} meses à frente (até {lastDay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)})."];

        // JSON also accepts "All" or numbers (e.g. 8): only one single period per item is allowed.
        if (request.Periods is not { Count: > 0 })
            errors["periods"] = ["Escolha pelo menos um período (manhã, tarde ou noite)."];
        else if (request.Periods.Any(p => !SinglePeriods.Contains(p)))
            errors["periods"] = ["Período inválido. Use Morning, Afternoon ou Evening."];

        return errors;
    }

    /// <summary>Only the past is checked: a day beyond the limit is simply not in the agenda (404).</summary>
    public static Dictionary<string, string[]> ValidateRemove(DateOnly date, DateOnly today) =>
        ValidateDate(date, today);

    private static Dictionary<string, string[]> ValidateDate(DateOnly date, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (date < today)
            errors["date"] = ["Essa data já passou. Escolha um dia de hoje em diante."];
        return errors;
    }
}
