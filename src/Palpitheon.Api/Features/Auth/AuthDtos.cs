using System.ComponentModel.DataAnnotations;

namespace Palpitheon.Api.Features.Auth;

public record SignUpRequest(
    [Required, MinLength(3), MaxLength(30)] string UserName,
    [Required] string Password);

public record SignInRequest(
    [Required] string UserName,
    [Required] string Password);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required] string NewPassword);

public record CurrentUserResponse(Guid Id, string UserName);
