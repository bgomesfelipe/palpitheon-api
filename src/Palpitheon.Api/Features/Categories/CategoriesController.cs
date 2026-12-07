using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Palpitheon.Api.Common;

namespace Palpitheon.Api.Features.Categories;

[ApiController]
[Route("api")]
[Tags("Categories")]
public class CategoriesController(CategoriesService service) : ControllerBase
{
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("categories/{id:int}", Name = nameof(GetCategoryById))]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCategoryById(int id, CancellationToken ct) =>
        this.ToOk(await service.GetByIdAsync(id, ct));

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("admin/categories")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CategoryRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return result.Status == ResultStatus.Ok
            ? CreatedAtRoute(nameof(GetCategoryById), new { id = result.Value!.Id }, result.Value)
            : this.ToProblem(result);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("admin/categories/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, CategoryRequest request, CancellationToken ct) =>
        this.ToNoContent(await service.UpdateAsync(id, request, ct));

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("admin/categories/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        this.ToNoContent(await service.DeleteAsync(id, ct));

    /// <summary>Remove todas as categorias, indicações, indicados e palpites.</summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("admin/categories")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAll(CancellationToken ct)
    {
        await service.DeleteAllAsync(ct);
        return NoContent();
    }
}
