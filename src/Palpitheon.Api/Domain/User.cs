using Microsoft.AspNetCore.Identity;

namespace Palpitheon.Api.Domain;

public class User : IdentityUser<Guid>
{
    /// <summary>Soft delete: preenchido quando um admin remove o usuário. Os palpites ficam no banco.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<UserPick> Picks { get; } = [];
}
