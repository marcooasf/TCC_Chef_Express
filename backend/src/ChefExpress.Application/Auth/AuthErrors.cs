using ChefExpress.Application.Common;

namespace ChefExpress.Application.Auth;

public static class AuthErrors
{
    //Erro 409 Conflict: e-mail já cadastrado
    public static readonly Error EmailAlreadyInUse =
        new("Auth.EmailAlreadyInUse", "Este e-mail já está cadastrado.", ErrorType.Conflict);

    //Erro 401 Unauthorized: credenciais inválidas
    public static readonly Error InvalidCredentials =
        new("Auth.InvalidCredentials", "E-mail ou senha inválidos.", ErrorType.Unauthorized);

    public static readonly Error UserNotFound =
        new("Auth.UserNotFound", "Usuário não encontrado.", ErrorType.NotFound);
}
