using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Palpitheon.Api.Common;
using Palpitheon.Api.Domain;

namespace Palpitheon.Api.Features.Picks;

/// <summary>Palpites do usuário logado e de outros jogadores. Exige login (fallback policy).</summary>
[ApiController]
[Route("api/picks")]
[Tags("Picks")]
public class PicksController(PicksService service, UserManager<User> userManager) : ControllerBase
{
    /// <summary>Meus palpites: todas as categorias, com o indicado escolhido e o contador.</summary>
    [HttpGet("me")]
    [ProducesResponseType<PicksPageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken ct) =>
        this.ToOk(await service.GetPageAsync(CurrentUserId, ct));

    /// <summary>Palpites de outro usuário (somente leitura). Com a votação aberta, responde 403.</summary>
    [HttpGet("{userName}")]
    [ProducesResponseType<PicksPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByUser(string userName, CancellationToken ct) =>
        this.ToOk(await service.GetOtherUserPageAsync(userName, CurrentUserId, ct));

    /// <summary>Registra ou troca o palpite na categoria. Exige a votação aberta.</summary>
    [HttpPut("{categoryId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetPick(int categoryId, SetPickRequest request, CancellationToken ct) =>
        this.ToNoContent(await service.SetPickAsync(CurrentUserId, categoryId, request.NomineeId, ct));

    private Guid CurrentUserId => Guid.Parse(userManager.GetUserId(User)!);
}
