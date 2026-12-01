using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Palpitheon.Api.Common;

namespace Palpitheon.Api.Features.Voting;

[ApiController]
[Route("api")]
[Tags("Voting")]
public class VotingController(VotingService service) : ControllerBase
{
    [HttpGet("voting")]
    [ProducesResponseType<VotingStatusResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus(CancellationToken ct) =>
        Ok(await service.GetStatusAsync(ct));

    /// <summary>Abre (<c>{ "open": true }</c>) ou fecha (<c>{ "open": false }</c>) a votação.</summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpPut("admin/voting")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetOpen(SetVotingRequest request, CancellationToken ct)
    {
        await service.SetOpenAsync(request.Open, ct);
        return NoContent();
    }
}
