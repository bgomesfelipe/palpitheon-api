using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Palpitheon.Api.Common;

namespace Palpitheon.Api.Features.Nominations;

[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/categories/{categoryId:int}")]
[Tags("Nominations")]
public class NominationsController(NominationsService service) : ControllerBase
{
    /// <summary>Marca ou troca o vencedor da categoria. Exige a votação fechada.</summary>
    [HttpPut("winner")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetWinner(int categoryId, SetWinnerRequest request, CancellationToken ct) =>
        this.ToNoContent(await service.SetWinnerAsync(categoryId, request.NomineeId, ct));

    /// <summary>Remove o vencedor da categoria. Exige a votação fechada.</summary>
    [HttpDelete("winner")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveWinner(int categoryId, CancellationToken ct) =>
        this.ToNoContent(await service.RemoveWinnerAsync(categoryId, ct));
}
