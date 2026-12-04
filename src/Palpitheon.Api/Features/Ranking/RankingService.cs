using Microsoft.EntityFrameworkCore;
using Palpitheon.Api.Infrastructure;

namespace Palpitheon.Api.Features.Ranking;

public class RankingService(AppDbContext db)
{
    /// <summary>Todos os usuários ordenados por acertos, com DENSE_RANK (RF10, RN07, RN08).</summary>
    public async Task<RankingResponse> GetAsync(CancellationToken ct)
    {
        // O Count vira subquery correlacionada: quem não palpitou aparece com 0.
        var rows = await db.Users
            .AsNoTracking()
            .Where(u => u.DeletedAt == null)
            .Select(u => new
            {
                u.Id,
                u.UserName,
                Hits = u.Picks.Count(p => p.Nomination.IsWinner)
            })
            .ToListAsync(ct);

        // RN05 garante no máximo um vencedor por categoria.
        var decidedCategories = await db.Nominations.CountAsync(n => n.IsWinner, ct);

        // DENSE_RANK em memória (o EF não traduz window functions; são poucos usuários).
        // O desempate por username é só visual, para a ordem ficar estável.
        var entries = new List<RankingEntryResponse>(rows.Count);
        var position = 0;
        int? previousHits = null;
        foreach (var row in rows.OrderByDescending(r => r.Hits).ThenBy(r => r.UserName, StringComparer.OrdinalIgnoreCase))
        {
            if (row.Hits != previousHits)
            {
                position++;
                previousHits = row.Hits;
            }

            entries.Add(new RankingEntryResponse(position, row.Id, row.UserName!, row.Hits));
        }

        return new RankingResponse(decidedCategories, entries);
    }
}
