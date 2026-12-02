using ChefExpress.Application.Professionals.Search;

using Microsoft.AspNetCore.Mvc;

namespace ChefExpress.Api.Controllers;

[ApiController]
[Route("api/skills")]
[Produces("application/json")]
public sealed class SkillsController(IProfessionalSearchService search) : ControllerBase
{
    /// <summary>Lista de habilidades gastronômicas (filtro da busca e cadastro do perfil).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SkillResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<SkillResponse>> List(CancellationToken cancellationToken) =>
        await search.GetSkillsAsync(cancellationToken);
}
