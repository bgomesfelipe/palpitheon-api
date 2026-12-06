using System.ComponentModel.DataAnnotations;

namespace Palpitheon.Api.Features.Catalog;

public record CatalogCategoryImport(
    [Required, MaxLength(100)] string Category,
    [MaxLength(300)] string? Description,
    int DisplayOrder,
    [Required] IReadOnlyList<CatalogNomineeImport> Nominees);

public record CatalogNomineeImport(
    [Required, MaxLength(150)] string Name,
    [MaxLength(200)] string? Description,
    [MaxLength(500), Url] string? ImageUrl);

public record CatalogImportResponse(
    int CategoriesCreated,
    int CategoriesUpdated,
    int NomineesCreated,
    int NomineesUpdated,
    int NominationsCreated);
