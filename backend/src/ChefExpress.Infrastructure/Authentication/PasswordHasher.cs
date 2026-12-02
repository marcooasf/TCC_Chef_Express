using ChefExpress.Application.Abstractions.Authentication;

using Microsoft.AspNetCore.Identity;

namespace ChefExpress.Infrastructure.Authentication;


internal sealed class PasswordHasher : IPasswordHasher
{
    private static readonly object User = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(User, password);

    public PasswordCheck Verify(string passwordHash, string password)
    {
        try
        {
            return _hasher.VerifyHashedPassword(User, passwordHash, password) switch
            {
                PasswordVerificationResult.Success => PasswordCheck.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
                _ => PasswordCheck.Failed
            };
        }
        catch (FormatException)
        {
            //Se o hash salvo no banco estiver corrompido, tratamos como senha inválida para não derrubar a API com erro 500.
            return PasswordCheck.Failed;
        }
    }
}
