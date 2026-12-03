using ChefExpress.Application.Common;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Professionals.MyAgenda;

public static class AgendaErrors
{
    public static readonly Error DateBooked = new(
        "Agenda.DateBooked",
        "Esse dia tem período reservado e não pode ser removido. Você pode tirar só os períodos livres.",
        ErrorType.Conflict);

    public static readonly Error DateNotFound = new(
        "Agenda.DateNotFound",
        "Esse dia não está na sua agenda.",
        ErrorType.NotFound);

    /// <summary>The request took out booked periods: "A manhã já está reservada..." / "A manhã e a noite já estão reservadas...".</summary>
    public static Error PeriodBooked(DayPeriods periods)
    {
        var names = periods.Split().Select(PeriodName).ToList();
        var text = names.Count > 1 ? $"{string.Join(", ", names[..^1])} e {names[^1]}" : names[0];
        text = char.ToUpperInvariant(text[0]) + text[1..];
        var message = names.Count > 1
            ? $"{text} já estão reservadas e não podem ser tiradas."
            : $"{text} já está reservada e não pode ser tirada.";
        return new Error("Agenda.PeriodBooked", message, ErrorType.Conflict);
    }

    private static string PeriodName(DayPeriods period) => period switch
    {
        DayPeriods.Morning => "a manhã",
        DayPeriods.Afternoon => "a tarde",
        _ => "a noite",
    };
}
