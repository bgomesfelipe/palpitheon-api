using System.ComponentModel.DataAnnotations;

namespace Palpitheon.Api.Features.Auth;

public record SignUpRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(3), MaxLength(30)] string UserName,
    [Required] string Password);

/// <param name="Login">E-mail ou username.</param>
public record SignInRequest(
    [Required] string Login,
    [Required] string Password);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required] string NewPassword);

public record CurrentUserResponse(Guid Id, string UserName, string Email);
