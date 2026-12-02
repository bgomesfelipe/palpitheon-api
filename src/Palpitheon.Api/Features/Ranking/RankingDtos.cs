namespace Palpitheon.Api.Features.Ranking;

/// <param name="Position">Posição com DENSE_RANK: empates dividem a posição e a seguinte não pula (RN08).</param>
/// <param name="UserId">Para o front abrir os palpites do jogador (RF12, GET /api/picks/{userId}).</param>
/// <param name="Hits">Acertos; cada um vale 1 ponto (RN07).</param>
public record RankingEntryResponse(int Position, Guid UserId, string UserName, int Hits);

/// <param name="DecidedCategories">Categorias com vencedor definido; denominador do contador "acertos / apuradas" (RF09).</param>
public record RankingResponse(int DecidedCategories, IReadOnlyList<RankingEntryResponse> Entries);
