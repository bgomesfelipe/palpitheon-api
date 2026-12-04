using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Palpitheon.Api.Domain;

namespace Palpitheon.Api.Features.Auth;

/// <summary>Cadastro, login, logout, usuário atual e troca de senha, com cookie.</summary>
[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public class AuthController(UserManager<User> userManager, SignInManager<User> signInManager) : ControllerBase
{
    /// <summary>Cria a conta com e-mail, username e senha (RF01) e já deixa o usuário logado.</summary>
    [AllowAnonymous]
    [HttpPost("signup")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SignUp(SignUpRequest request)
    {
        var user = new User { UserName = request.UserName.Trim(), Email = request.Email.Trim() };
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Code, error.Description);
            return ValidationProblem(ModelState);
        }

        await signInManager.SignInAsync(user, isPersistent: true);
        return CreatedAtAction(nameof(Me), ToResponse(user));
    }

    /// <summary>Login por e-mail ou username (RF02). Responde com o cookie de autenticação.</summary>
    [AllowAnonymous]
    [HttpPost("signin")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SignIn(SignInRequest request)
    {
        var login = request.Login.Trim();
        var user = login.Contains('@')
            ? await userManager.FindByEmailAsync(login) ?? await userManager.FindByNameAsync(login)
            : await userManager.FindByNameAsync(login);

        // Usuário removido responde igual a credencial errada (não revela que a conta existe).
        if (user is null || user.DeletedAt is not null)
            return InvalidCredentials();

        var result = await signInManager.PasswordSignInAsync(user, request.Password, isPersistent: true, lockoutOnFailure: true);
        if (result.IsLockedOut)
            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                detail: "Muitas tentativas erradas. Tente de novo em alguns minutos.");
        if (!result.Succeeded)
            return InvalidCredentials();

        return Ok(ToResponse(user));
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }

    /// <summary>Usuário logado (o front usa para saber se há sessão).</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var user = await userManager.GetUserAsync(User);
        return user is null || user.DeletedAt is not null ? Unauthorized() : Ok(ToResponse(user));
    }

    /// <summary>Troca a senha do usuário logado, exigindo a senha atual.</summary>
    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null || user.DeletedAt is not null)
            return Unauthorized();

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Code, error.Description);
            return ValidationProblem(ModelState);
        }

        // A troca de senha muda o security stamp; renovar o cookie mantém esta sessão válida.
        await signInManager.RefreshSignInAsync(user);
        return NoContent();
    }

    private ObjectResult InvalidCredentials() =>
        Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Login ou senha inválidos.");

    private static CurrentUserResponse ToResponse(User user) => new(user.Id, user.UserName!, user.Email!);
}
