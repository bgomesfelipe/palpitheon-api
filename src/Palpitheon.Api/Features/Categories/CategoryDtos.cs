using System.ComponentModel.DataAnnotations;

namespace Palpitheon.Api.Features.Categories;

public record CategoryRequest(
    [Required, MaxLength(100)] string Name,
    int DisplayOrder,
    [MaxLength(300)] string? Description);

public record CategoryResponse(
    int Id,
    string Name,
    string? Description,
    int DisplayOrder,
    IReadOnlyList<CategoryNomineeResponse> Nominees);

public record CategoryNomineeResponse(
    int Id,
    string Name,
    string? Description,
    string? ImageUrl,
    bool IsWinner);
