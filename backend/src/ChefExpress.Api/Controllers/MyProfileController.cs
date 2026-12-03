using ChefExpress.Api.Extensions;
using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Application.Professionals.MyProfile;
using ChefExpress.Domain.Users;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChefExpress.Api.Controllers;

/// <summary>"Meu Perfil" of the logged-in professional (task 6). The user id comes from the token, never from the route.</summary>
[ApiController]
[Route("api/professionals/me")]
[Produces("application/json")]
[Authorize(Roles = nameof(UserRole.Professional))]
public sealed class MyProfileController(IMyProfileService myProfile) : ControllerBase
{
    /// <summary>Perfil do Profissional logado, para a tela "Meu Perfil".</summary>
    [HttpGet]
    [ProducesResponseType<MyProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var result = await myProfile.GetAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }

    /// <summary>
    /// Salva o formulário inteiro: descrição, valor da hora, cidade, UF, bairro e especialidades.
    /// Erros de preenchimento voltam por campo, em português.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<MyProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(UpdateMyProfileRequest request, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var result = await myProfile.UpdateAsync(userId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }
}
