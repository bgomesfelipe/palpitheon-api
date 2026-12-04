using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Palpitheon.Api.Common;
using Palpitheon.Api.Domain;
using Palpitheon.Api.Infrastructure;

namespace Palpitheon.Api.Features.Users;

/// <summary>Gestão de usuários pelo admin: listar, remover/restaurar, promover/rebaixar e resetar senha.</summary>
public class UsersService(AppDbContext db, UserManager<User> userManager)
{
    public async Task<List<AdminUserResponse>> ListAsync(bool includeDeleted, CancellationToken ct)
    {
        var adminRoleId = db.Roles.Where(r => r.Name == Roles.Admin).Select(r => r.Id);

        var users = await db.Users
            .AsNoTracking()
            .Where(u => includeDeleted || u.DeletedAt == null)
            .Select(u => new
            {
                u.Id,
                u.UserName,
                u.Email,
                IsAdmin = db.UserRoles.Any(ur => ur.UserId == u.Id && adminRoleId.Contains(ur.RoleId)),
                u.DeletedAt
            })
            .ToListAsync(ct);

        return users
            .OrderBy(u => u.UserName, StringComparer.OrdinalIgnoreCase)
            .Select(u => new AdminUserResponse(u.Id, u.UserName!, u.Email!, u.IsAdmin, u.DeletedAt))
            .ToList();
    }

    /// <summary>Remove o usuário (soft delete) e derruba as sessões dele. Os palpites ficam no banco.</summary>
    public async Task<Result> SoftDeleteAsync(Guid id, Guid currentUserId)
    {
        if (id == currentUserId)
            return Result.Conflict("Você não pode remover a própria conta.");

        var user = await FindActiveAsync(id);
        if (user is null)
            return Result.NotFound($"Usuário {id} não encontrado.");

        user.DeletedAt = DateTimeOffset.UtcNow;
        await userManager.UpdateAsync(user);
        // Troca o stamp: o cookie do usuário deixa de valer na próxima validação (até 1 min).
        await userManager.UpdateSecurityStampAsync(user);
        return Result.Ok();
    }

    /// <summary>Desfaz o soft delete. Idempotente.</summary>
    public async Task<Result> RestoreAsync(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return Result.NotFound($"Usuário {id} não encontrado.");

        if (user.DeletedAt is not null)
        {
            user.DeletedAt = null;
            await userManager.UpdateAsync(user);
        }

        return Result.Ok();
    }

    /// <summary>Promove ou rebaixa o usuário. O admin não pode rebaixar a si mesmo.</summary>
    public async Task<Result> SetAdminAsync(Guid id, bool isAdmin, Guid currentUserId)
    {
        if (!isAdmin && id == currentUserId)
            return Result.Conflict("Você não pode remover o próprio acesso de admin.");

        var user = await FindActiveAsync(id);
        if (user is null)
            return Result.NotFound($"Usuário {id} não encontrado.");

        if (await userManager.IsInRoleAsync(user, Roles.Admin) == isAdmin)
            return Result.Ok();

        var result = isAdmin
            ? await userManager.AddToRoleAsync(user, Roles.Admin)
            : await userManager.RemoveFromRoleAsync(user, Roles.Admin);
        EnsureSucceeded(result);

        // Força o cookie do usuário a ser revalidado e pegar a role nova.
        await userManager.UpdateSecurityStampAsync(user);
        return Result.Ok();
    }

    /// <summary>
    /// Define uma senha nova sem exigir a atual. Devolve o IdentityResult para o controller
    /// transformar erros de política de senha em 400.
    /// </summary>
    public async Task<Result<IdentityResult>> ResetPasswordAsync(Guid id, string newPassword)
    {
        var user = await FindActiveAsync(id);
        if (user is null)
            return Result<IdentityResult>.NotFound($"Usuário {id} não encontrado.");

        // ResetPasswordAsync valida a política, troca o hash e o security stamp de uma vez.
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded)
        {
            // Destrava quem se trancou errando a senha.
            await userManager.SetLockoutEndDateAsync(user, null);
            await userManager.ResetAccessFailedCountAsync(user);
        }

        return Result<IdentityResult>.Ok(result);
    }

    /// <summary>
    /// Troca o username. O UpdateAsync roda o UserValidator (duplicado, caracteres) e atualiza o
    /// nome normalizado. Não usa SetUserNameAsync para não trocar o stamp e derrubar a sessão do usuário.
    /// </summary>
    public async Task<Result<IdentityResult>> ChangeUserNameAsync(Guid id, string userName)
    {
        var user = await FindActiveAsync(id);
        if (user is null)
            return Result<IdentityResult>.NotFound($"Usuário {id} não encontrado.");

        userName = userName.Trim();
        if (user.UserName == userName)
            return Result<IdentityResult>.Ok(IdentityResult.Success);

        user.UserName = userName;
        return Result<IdentityResult>.Ok(await userManager.UpdateAsync(user));
    }

    private async Task<User?> FindActiveAsync(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        return user is { DeletedAt: null } ? user : null;
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
