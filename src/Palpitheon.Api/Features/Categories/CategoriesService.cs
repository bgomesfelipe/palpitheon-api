using Microsoft.EntityFrameworkCore;
using Palpitheon.Api.Common;
using Palpitheon.Api.Domain;
using Palpitheon.Api.Infrastructure;

namespace Palpitheon.Api.Features.Categories;

public class CategoriesService(AppDbContext db)
{
    public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken ct) =>
        await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(ToResponse)
            .ToListAsync(ct);

    public async Task<Result<CategoryResponse>> GetByIdAsync(int id, CancellationToken ct)
    {
        var category = await db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(ToResponse)
            .SingleOrDefaultAsync(ct);

        return category is null
            ? Result<CategoryResponse>.NotFound($"Categoria {id} não encontrada.")
            : Result<CategoryResponse>.Ok(category);
    }

    public async Task<Result<CategoryResponse>> CreateAsync(CategoryRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await NameTakenAsync(name, exceptId: null, ct))
            return Result<CategoryResponse>.Conflict($"Já existe uma categoria chamada \"{name}\".");

        var category = new Category
        {
            Name = name,
            Description = Normalize(request.Description),
            DisplayOrder = request.DisplayOrder
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);

        return Result<CategoryResponse>.Ok(new CategoryResponse(
            category.Id, category.Name, category.Description, category.DisplayOrder, []));
    }

    public async Task<Result> UpdateAsync(int id, CategoryRequest request, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([id], ct);
        if (category is null)
            return Result.NotFound($"Categoria {id} não encontrada.");

        var name = request.Name.Trim();
        if (await NameTakenAsync(name, exceptId: id, ct))
            return Result.Conflict($"Já existe uma categoria chamada \"{name}\".");

        category.Name = name;
        category.Description = Normalize(request.Description);
        category.DisplayOrder = request.DisplayOrder;
        await db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    /// <summary>
    /// Apaga a categoria com as indicações dela e os indicados que ficarem órfãos.
    /// Os palpites feitos na categoria são apagados junto.
    /// </summary>
    public async Task<Result> DeleteAsync(int id, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == id, ct))
            return Result.NotFound($"Categoria {id} não encontrada.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var nomineeIds = await db.Nominations
            .Where(n => n.CategoryId == id)
            .Select(n => n.NomineeId)
            .ToListAsync(ct);

        await db.UserPicks.Where(p => p.CategoryId == id).ExecuteDeleteAsync(ct);
        await db.Nominations.Where(n => n.CategoryId == id).ExecuteDeleteAsync(ct);
        await db.Categories.Where(c => c.Id == id).ExecuteDeleteAsync(ct);
        await db.Nominees
            .Where(n => nomineeIds.Contains(n.Id) && !n.Nominations.Any())
            .ExecuteDeleteAsync(ct);

        await tx.CommitAsync(ct);
        return Result.Ok();
    }

    /// <summary>
    /// Apaga todas as categorias, com todos os palpites, indicações e indicados.
    /// Devolve quantas categorias foram removidas.
    /// </summary>
    public async Task<int> DeleteAllAsync(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        await db.UserPicks.ExecuteDeleteAsync(ct);
        await db.Nominations.ExecuteDeleteAsync(ct);
        var deleted = await db.Categories.ExecuteDeleteAsync(ct);
        await db.Nominees.ExecuteDeleteAsync(ct);

        await tx.CommitAsync(ct);
        return deleted;
    }

    private Task<bool> NameTakenAsync(string name, int? exceptId, CancellationToken ct) =>
        db.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower() && c.Id != exceptId, ct);

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static readonly System.Linq.Expressions.Expression<Func<Category, CategoryResponse>> ToResponse =
        c => new CategoryResponse(
            c.Id,
            c.Name,
            c.Description,
            c.DisplayOrder,
            c.Nominations
                .OrderBy(n => n.Nominee.Name)
                .Select(n => new CategoryNomineeResponse(
                    n.Nominee.Id,
                    n.Nominee.Name,
                    n.Nominee.Description,
                    n.Nominee.ImageUrl,
                    n.IsWinner))
                .ToList());
}
