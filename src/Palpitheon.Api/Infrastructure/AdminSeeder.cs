using Microsoft.AspNetCore.Identity;
using Palpitheon.Api.Common;
using Palpitheon.Api.Domain;

namespace Palpitheon.Api.Infrastructure;

/// <summary>
/// Cria a role Admin e o usuário admin na subida da API, a partir de Admin:UserName,
/// Admin:Email e Admin:Password (user-secrets em dev, variáveis Admin__* em produção).
/// Idempotente: não recria nada e nunca sobrescreve a senha.
/// </summary>
public static class AdminSeeder
{
    public static async Task SeedAdminAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<User>>();
        var config = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(AdminSeeder));

        if (!await roleManager.RoleExistsAsync(Roles.Admin))
            EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole<Guid>(Roles.Admin)), "criar a role Admin");

        var userName = config["Admin:UserName"];
        var email = config["Admin:Email"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Admin:UserName, Admin:Email ou Admin:Password não configurados; admin não foi criado.");
            return;
        }

        var user = await userManager.FindByNameAsync(userName);
        if (user is null)
        {
            user = new User { UserName = userName, Email = email };
            EnsureSucceeded(await userManager.CreateAsync(user, password), "criar o usuário admin");
            logger.LogInformation("Usuário admin '{UserName}' criado.", userName);
        }

        if (!await userManager.IsInRoleAsync(user, Roles.Admin))
            EnsureSucceeded(await userManager.AddToRoleAsync(user, Roles.Admin), "adicionar o admin à role");
    }

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Falha ao {action}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
    }
}
