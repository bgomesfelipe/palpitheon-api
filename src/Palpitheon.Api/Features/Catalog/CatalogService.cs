using Microsoft.EntityFrameworkCore;
using Palpitheon.Api.Domain;
using Palpitheon.Api.Infrastructure;

namespace Palpitheon.Api.Features.Catalog;

/// <summary>
/// Importa o catálogo (categorias, indicados e indicações) de uma vez.
/// Idempotente: reimportar o mesmo JSON não duplica nada; serve também para corrigir
/// display_order, a descrição das categorias e image_url.
/// </summary>
public class CatalogService(AppDbContext db)
{
    public async Task<CatalogImportResponse> ImportAsync(IReadOnlyList<CatalogCategoryImport> catalog, CancellationToken ct)
    {
        // O catálogo é pequeno (~30 categorias, ~100 indicados): carregar tudo em memória
        // é mais simples e evita uma consulta por item.
        var categories = (await db.Categories.ToListAsync(ct))
            .ToDictionary(c => c.Name.ToLowerInvariant());
        var nominees = (await db.Nominees.ToListAsync(ct))
            .ToDictionary(n => NomineeKey(n.Name, n.Description));
        var nominations = (await db.Nominations.ToListAsync(ct))
            .Select(n => (n.Category, n.Nominee))
            .ToHashSet();

        int categoriesCreated = 0, categoriesUpdated = 0, nomineesCreated = 0, nomineesUpdated = 0, nominationsCreated = 0;

        foreach (var item in catalog)
        {
            var categoryName = item.Category.Trim();
            var categoryDescription = Normalize(item.Description);
            if (!categories.TryGetValue(categoryName.ToLowerInvariant(), out var category))
            {
                category = new Category
                {
                    Name = categoryName,
                    Description = categoryDescription,
                    DisplayOrder = item.DisplayOrder
                };
                db.Categories.Add(category);
                categories[categoryName.ToLowerInvariant()] = category;
                categoriesCreated++;
            }
            else
            {
                var changed = false;
                if (category.DisplayOrder != item.DisplayOrder)
                {
                    category.DisplayOrder = item.DisplayOrder;
                    changed = true;
                }
                if (categoryDescription is not null && category.Description != categoryDescription)
                {
                    category.Description = categoryDescription;
                    changed = true;
                }
                if (changed) categoriesUpdated++;
            }

            foreach (var n in item.Nominees)
            {
                var name = n.Name.Trim();
                var description = Normalize(n.Description);
                var imageUrl = Normalize(n.ImageUrl);
                var key = NomineeKey(name, description);

                if (!nominees.TryGetValue(key, out var nominee))
                {
                    nominee = new Nominee { Name = name, Description = description, ImageUrl = imageUrl };
                    db.Nominees.Add(nominee);
                    nominees[key] = nominee;
                    nomineesCreated++;
                }
                else if (imageUrl is not null && nominee.ImageUrl != imageUrl)
                {
                    nominee.ImageUrl = imageUrl;
                    nomineesUpdated++;
                }

                if (nominations.Add((category, nominee)))
                {
                    db.Nominations.Add(new Nomination { Category = category, Nominee = nominee });
                    nominationsCreated++;
                }
            }
        }

        // Um único SaveChanges roda numa transação: ou entra tudo, ou nada.
        await db.SaveChangesAsync(ct);

        return new CatalogImportResponse(
            categoriesCreated, categoriesUpdated, nomineesCreated, nomineesUpdated, nominationsCreated);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static (string, string) NomineeKey(string name, string? description) =>
        (name.Trim().ToLowerInvariant(), (description ?? "").Trim().ToLowerInvariant());
}
