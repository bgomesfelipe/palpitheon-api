using Microsoft.EntityFrameworkCore;
using Palpitheon.Api.Common;
using Palpitheon.Api.Features.Voting;
using Palpitheon.Api.Infrastructure;

namespace Palpitheon.Api.Features.Picks;

public class PicksService(AppDbContext db, VotingService voting)
{
    /// <summary>Todas as categorias com o palpite do usuário, o vencedor e o contador (RF04, RF08, RF09).</summary>
    public async Task<Result<PicksPageResponse>> GetPageAsync(Guid userId, CancellationToken ct)
    {
        var userName = await db.Users
            .Where(u => u.Id == userId && u.DeletedAt == null)
            .Select(u => u.UserName)
            .SingleOrDefaultAsync(ct);
        if (userName is null)
            return Result<PicksPageResponse>.NotFound($"Usuário {userId} não encontrado.");

        // Uma query só: o palpite vem de uma subquery por categoria (LEFT JOIN), então as
        // categorias sem palpite continuam na lista.
        var rows = await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new
            {
                c.Id,
                c.Name,
                Pick = db.UserPicks
                    .Where(p => p.UserId == userId && p.CategoryId == c.Id)
                    .Select(p => new { p.NomineeId, p.Nomination.Nominee.Name, p.Nomination.Nominee.ImageUrl })
                    .FirstOrDefault(),
                WinnerId = c.Nominations
                    .Where(n => n.IsWinner)
                    .Select(n => (int?)n.NomineeId)
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        var cards = rows
            .Select(r => new PickCardResponse(
                r.Id,
                r.Name,
                r.Pick is null ? null : new PickNomineeResponse(r.Pick.NomineeId, r.Pick.Name, r.Pick.ImageUrl),
                r.WinnerId,
                r.WinnerId is null ? null : r.Pick?.NomineeId == r.WinnerId))
            .ToList();

        return Result<PicksPageResponse>.Ok(new PicksPageResponse(
            userId,
            userName,
            Hits: cards.Count(c => c.IsHit == true),
            DecidedCategories: cards.Count(c => c.WinnerNomineeId is not null),
            cards));
    }

    /// <summary>Palpites de outro usuário: só com a votação fechada (RF12, RN04).</summary>
    public async Task<Result<PicksPageResponse>> GetOtherUserPageAsync(string userName, Guid currentUserId, CancellationToken ct)
    {
        // Mesma normalização do Identity (UpperInvariantLookupNormalizer), que usa o índice único.
        var normalized = userName.Trim().ToUpperInvariant();
        var targetId = await db.Users
            .Where(u => u.NormalizedUserName == normalized && u.DeletedAt == null)
            .Select(u => (Guid?)u.Id)
            .SingleOrDefaultAsync(ct);
        if (targetId is null)
            return Result<PicksPageResponse>.NotFound($"Usuário '{userName}' não encontrado.");

        return await GetOtherUserPageAsync(targetId.Value, currentUserId, ct);
    }

    private async Task<Result<PicksPageResponse>> GetOtherUserPageAsync(Guid targetId, Guid currentUserId, CancellationToken ct)
    {
        if (targetId != currentUserId && await voting.IsOpenAsync(ct))
            return Result<PicksPageResponse>.Forbidden(
                "Os palpites dos outros só ficam visíveis depois que a votação fecha.");

        return await GetPageAsync(targetId, ct);
    }

    /// <summary>Registra ou troca o palpite do usuário na categoria (RF06, RN01, RN02, RN03).</summary>
    public async Task<Result> SetPickAsync(Guid userId, int categoryId, int nomineeId, CancellationToken ct)
    {
        if (!await voting.IsOpenAsync(ct))
            return Result.Conflict("A votação está fechada.");

        if (!await db.Categories.AnyAsync(c => c.Id == categoryId, ct))
            return Result.NotFound($"Categoria {categoryId} não encontrada.");

        if (!await db.Nominations.AnyAsync(n => n.CategoryId == categoryId && n.NomineeId == nomineeId, ct))
            return Result.NotFound($"O indicado {nomineeId} não está na categoria {categoryId}.");

        // Upsert atômico: dois cliques seguidos não esbarram na PK (user_id, category_id).
        var now = DateTimeOffset.UtcNow;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO user_picks (user_id, category_id, nominee_id, updated_at)
            VALUES ({userId}, {categoryId}, {nomineeId}, {now})
            ON CONFLICT (user_id, category_id)
            DO UPDATE SET nominee_id = EXCLUDED.nominee_id, updated_at = EXCLUDED.updated_at
            """, ct);

        return Result.Ok();
    }
}
