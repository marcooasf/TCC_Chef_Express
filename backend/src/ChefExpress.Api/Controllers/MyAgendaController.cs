using ChefExpress.Api.Extensions;
using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Application.Professionals.MyAgenda;
using ChefExpress.Domain.Users;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChefExpress.Api.Controllers;

/// <summary>Agenda of free days of the logged-in professional (task 7). The user id comes from the token.</summary>
[ApiController]
[Route("api/professionals/me/available-dates")]
[Produces("application/json")]
[Authorize(Roles = nameof(UserRole.Professional))]
public sealed class MyAgendaController(IMyAgendaService agenda) : ControllerBase
{
    /// <summary>Dias livres do Profissional logado, de hoje em diante, com os períodos. Dias reservados vêm marcados.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AvailableDateResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var result = await agenda.ListAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }

    /// <summary>
    /// Coloca o dia na agenda com os períodos escolhidos, ou troca os períodos se o dia já estiver lá.
    /// A data vai na rota, no formato 2026-12-20.
    /// </summary>
    [HttpPut("{date}")]
    [ProducesResponseType<AvailableDateResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Set(DateOnly date, SetAvailableDateRequest request, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var result = await agenda.SetAsync(userId, date, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }

    /// <summary>Tira o dia da agenda. Dia reservado não pode ser removido.</summary>
    [HttpDelete("{date}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Remove(DateOnly date, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var error = await agenda.RemoveAsync(userId, date, cancellationToken);
        return error is null ? NoContent() : this.ToProblem(error);
    }
}
