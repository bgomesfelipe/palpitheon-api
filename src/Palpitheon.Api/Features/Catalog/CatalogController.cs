using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Palpitheon.Api.Common;

namespace Palpitheon.Api.Features.Catalog;

[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/catalog")]
[Tags("Catalog")]
public class CatalogController(CatalogService service) : ControllerBase
{
    /// <summary>
    /// Importa categorias e indicados a partir de um JSON agrupado por categoria.
    /// Encontra-ou-cria categorias (pelo nome) e indicados (pelo nome + descrição) e os associa.
    /// </summary>
    [HttpPost("import")]
    [ProducesResponseType<CatalogImportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Import(IReadOnlyList<CatalogCategoryImport> catalog, CancellationToken ct) =>
        Ok(await service.ImportAsync(catalog, ct));
}
