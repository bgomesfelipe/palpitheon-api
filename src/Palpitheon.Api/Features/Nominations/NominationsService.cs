using Microsoft.EntityFrameworkCore;
using Palpitheon.Api.Common;
using Palpitheon.Api.Features.Voting;
using Palpitheon.Api.Infrastructure;

namespace Palpitheon.Api.Features.Nominations;

public class NominationsService(AppDbContext db, VotingService voting)
{
    private const string VotingOpenMessage =
        "A votação está aberta. Feche a votação antes de marcar, trocar ou remover vencedores.";

    /// <summary>Marca ou troca o vencedor da categoria (RN05, RN06).</summary>
    public async Task<Result> SetWinnerAsync(int categoryId, int nomineeId, CancellationToken ct)
    {
        if (await voting.IsOpenAsync(ct))
            return Result.Conflict(VotingOpenMessage);

        var exists = await db.Nominations
            .AnyAsync(n => n.CategoryId == categoryId && n.NomineeId == nomineeId, ct);
        if (!exists)
            return Result.NotFound($"O indicado {nomineeId} não está na categoria {categoryId}.");

        // Duas instruções em ordem: primeiro desmarca, depois marca. Num único UPDATE em lote
        // a ordem não é garantida e o índice único parcial (ux_nominations_winner) poderia acusar
        // dois vencedores no meio do caminho.
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        await db.Nominations
            .Where(n => n.CategoryId == categoryId && n.IsWinner && n.NomineeId != nomineeId)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsWinner, false), ct);
        await db.Nominations
            .Where(n => n.CategoryId == categoryId && n.NomineeId == nomineeId)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsWinner, true), ct);

        await tx.CommitAsync(ct);
        return Result.Ok();
    }

    /// <summary>Remove o vencedor da categoria, se houver (RN06).</summary>
    public async Task<Result> RemoveWinnerAsync(int categoryId, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId, ct))
            return Result.NotFound($"Categoria {categoryId} não encontrada.");

        if (await voting.IsOpenAsync(ct))
            return Result.Conflict(VotingOpenMessage);

        await db.Nominations
            .Where(n => n.CategoryId == categoryId && n.IsWinner)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsWinner, false), ct);
        return Result.Ok();
    }
}
