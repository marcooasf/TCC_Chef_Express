using ChefExpress.Application.Common;

namespace ChefExpress.Application.Professionals;

public static class ProfessionalErrors
{
    public static readonly Error NotFound = new(
        "Professional.NotFound",
        "Profissional não encontrado.",
        ErrorType.NotFound);
}
