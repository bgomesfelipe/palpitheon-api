using System.ComponentModel.DataAnnotations;

namespace Palpitheon.Api.Features.Picks;

public record SetPickRequest([Required] int NomineeId);

public record PickNomineeResponse(int Id, string Name, string? ImageUrl);

/// <param name="Pick">Indicado escolhido; null quando o usuário não palpitou na categoria.</param>
/// <param name="IsHit">null enquanto a categoria não tem vencedor; false se errou ou não palpitou.</param>
public record PickCardResponse(
    int CategoryId,
    string CategoryName,
    PickNomineeResponse? Pick,
    int? WinnerNomineeId,
    bool? IsHit);

/// <param name="Hits">Acertos (RF09).</param>
/// <param name="DecidedCategories">Categorias com vencedor definido (RF09).</param>
public record PicksPageResponse(
    Guid UserId,
    string UserName,
    int Hits,
    int DecidedCategories,
    IReadOnlyList<PickCardResponse> Cards);
