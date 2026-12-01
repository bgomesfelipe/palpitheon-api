using Microsoft.AspNetCore.Mvc;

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
    [HttpPut("admin/voting")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetOpen(SetVotingRequest request, CancellationToken ct)
    {
        await service.SetOpenAsync(request.Open, ct);
        return NoContent();
    }
}
