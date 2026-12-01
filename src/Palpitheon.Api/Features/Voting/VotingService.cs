using Microsoft.EntityFrameworkCore;
using Palpitheon.Api.Infrastructure;

namespace Palpitheon.Api.Features.Voting;

public class VotingService(AppDbContext db)
{
    // pool_settings tem uma linha só (id = 1), criada pela migration.
    private const int SettingsId = 1;

    public async Task<VotingStatusResponse> GetStatusAsync(CancellationToken ct) =>
        await db.PoolSettings
            .AsNoTracking()
            .Where(s => s.Id == SettingsId)
            .Select(s => new VotingStatusResponse(s.VotingOpen, s.UpdatedAt))
            .SingleAsync(ct);

    public Task<bool> IsOpenAsync(CancellationToken ct) =>
        db.PoolSettings.Where(s => s.Id == SettingsId).Select(s => s.VotingOpen).SingleAsync(ct);

    public async Task SetOpenAsync(bool open, CancellationToken ct)
    {
        var settings = await db.PoolSettings.SingleAsync(s => s.Id == SettingsId, ct);
        if (settings.VotingOpen == open)
            return;

        settings.VotingOpen = open;
        settings.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }
}
