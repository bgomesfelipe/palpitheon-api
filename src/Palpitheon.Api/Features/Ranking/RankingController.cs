using Microsoft.AspNetCore.Mvc;

namespace Palpitheon.Api.Features.Ranking;

/// <summary>Ranking geral. Exige login (fallback policy).</summary>
[ApiController]
[Route("api/ranking")]
[Tags("Ranking")]
public class RankingController(RankingService service) : ControllerBase
{
    /// <summary>Ranking por acertos (1 ponto por acerto; empates dividem a posição: 1º, 1º, 2º).</summary>
    [HttpGet]
    [ProducesResponseType<RankingResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        Ok(await service.GetAsync(ct));
}
