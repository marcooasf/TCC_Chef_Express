using ChefExpress.Application.Common;

namespace ChefExpress.Application.Professionals.MyAgenda;

public static class AgendaErrors
{
    public static readonly Error DateBooked = new(
        "Agenda.DateBooked",
        "Esse dia já está reservado e não pode ser alterado nem removido.",
        ErrorType.Conflict);

    public static readonly Error DateNotFound = new(
        "Agenda.DateNotFound",
        "Esse dia não está na sua agenda.",
        ErrorType.NotFound);
}
