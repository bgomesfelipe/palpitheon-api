using System.ComponentModel.DataAnnotations;

namespace Palpitheon.Api.Features.Users;

/// <param name="DeletedAt">Preenchido quando o usuário foi removido (soft delete).</param>
public record AdminUserResponse(Guid Id, string UserName, string Email, bool IsAdmin, DateTimeOffset? DeletedAt);

public record ResetPasswordRequest([Required] string NewPassword);

public record ChangeUserNameRequest([Required, MinLength(3), MaxLength(30)] string UserName);
