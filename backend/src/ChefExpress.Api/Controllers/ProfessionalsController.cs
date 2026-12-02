using ChefExpress.Api.Extensions;
using ChefExpress.Application.Common;
using ChefExpress.Application.Professionals.Search;

using Microsoft.AspNetCore.Mvc;

namespace ChefExpress.Api.Controllers;

/// <summary>Public search and profile pages (no login needed, story 2).</summary>
[ApiController]
[Route("api/professionals")]
[Produces("application/json")]
public sealed class ProfessionalsController(IProfessionalSearchService search) : ControllerBase
{
    /// <summary>
    /// Busca com filtros combinados (todos opcionais): habilidade, data livre, preço máximo, UF/cidade
    /// ou raio a partir de um ponto (latitude/longitude do navegador). Só aparecem perfis completos com
    /// algum dia livre; com filtro de data, só quem está livre naquele dia. O período (Morning, Afternoon ou
    /// Evening) restringe aos dias livres naquele período.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ProfessionalCard>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] ProfessionalSearchRequest request, CancellationToken cancellationToken)
    {
        var result = await search.SearchAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }

    /// <summary>Perfil público: descrição, habilidades, preço base e dias livres.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProfessionalPublicProfile>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await search.GetPublicProfileAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }
}
