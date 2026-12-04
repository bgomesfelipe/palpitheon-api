using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Palpitheon.Api.Common;
using Palpitheon.Api.Domain;

namespace Palpitheon.Api.Features.Users;

/// <summary>Gestão de usuários pelo admin.</summary>
[ApiController]
[Route("api/admin/users")]
[Tags("Users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController(UsersService service, UserManager<User> userManager) : ControllerBase
{
    /// <summary>Lista os usuários. Com <c>includeDeleted=true</c>, inclui os removidos.</summary>
    [HttpGet]
    [ProducesResponseType<List<AdminUserResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] bool includeDeleted, CancellationToken ct) =>
        Ok(await service.ListAsync(includeDeleted, ct));

    /// <summary>Remove o usuário (soft delete): some do ranking, não loga mais e a sessão cai em até 1 min.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id) =>
        this.ToNoContent(await service.SoftDeleteAsync(id, CurrentUserId));

    /// <summary>Restaura um usuário removido, com os palpites que ele já tinha.</summary>
    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(Guid id) =>
        this.ToNoContent(await service.RestoreAsync(id));

    /// <summary>Torna o usuário admin.</summary>
    [HttpPut("{id:guid}/admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Promote(Guid id) =>
        this.ToNoContent(await service.SetAdminAsync(id, isAdmin: true, CurrentUserId));

    /// <summary>Tira o acesso de admin do usuário (não vale para si mesmo).</summary>
    [HttpDelete("{id:guid}/admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Demote(Guid id) =>
        this.ToNoContent(await service.SetAdminAsync(id, isAdmin: false, CurrentUserId));

    /// <summary>Define uma senha nova para o usuário, sem precisar da atual. Derruba as sessões dele.</summary>
    [HttpPut("{id:guid}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetPassword(Guid id, ResetPasswordRequest request)
    {
        var result = await service.ResetPasswordAsync(id, request.NewPassword);
        return ToResponse(result);
    }

    /// <summary>Troca o username do usuário. A sessão dele continua valendo; o próximo login já usa o nome novo.</summary>
    [HttpPut("{id:guid}/username")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeUserName(Guid id, ChangeUserNameRequest request)
    {
        var result = await service.ChangeUserNameAsync(id, request.UserName);
        return ToResponse(result);
    }

    /// <summary>204 quando deu certo; 404 do Result ou 400 com os erros do Identity.</summary>
    private IActionResult ToResponse(Result<IdentityResult> result)
    {
        if (result.Status != ResultStatus.Ok)
            return this.ToProblem(result);

        if (!result.Value!.Succeeded)
        {
            foreach (var error in result.Value.Errors)
                ModelState.AddModelError(error.Code, error.Description);
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }

    private Guid CurrentUserId => Guid.Parse(userManager.GetUserId(User)!);
}
