using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Palpitheon.Api.Domain;
using Palpitheon.Api.Features.Catalog;
using Palpitheon.Api.Features.Categories;
using Palpitheon.Api.Features.Nominations;
using Palpitheon.Api.Features.Picks;
using Palpitheon.Api.Features.Ranking;
using Palpitheon.Api.Features.Users;
using Palpitheon.Api.Features.Voting;
using Palpitheon.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
           .UseSnakeCaseNamingConvention());

builder.Services.AddDataProtection()
    .SetApplicationName("Palpitheon")
    .PersistKeysToDbContext<AppDbContext>();

// Em produção o Caddy termina o HTTPS e repassa para a API em HTTP. Os headers
// X-Forwarded-* fazem a API enxergar o esquema original (e marcar o cookie como Secure).
// A API só é acessível pela rede interna do Docker, então dá para confiar no proxy sem fixar IP.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Identity com autenticação por cookie. Os endpoints de auth são todos próprios
// (Features/Auth/AuthController).
builder.Services.AddIdentity<User, IdentityRole<Guid>>(options =>
    {
        options.User.RequireUniqueEmail = true; // RN09 (o username já é único por padrão)
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireDigit = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders(); // token de reset de senha (admin hoje; RF03 no futuro)

// Remover usuário, mudar role ou resetar senha troca o security stamp. Validar o cookie
// a cada minuto (o padrão é 30) faz a mudança valer rápido na sessão já aberta.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "palpitheon.auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.SlidingExpiration = true;

    // É uma API: responder 401/403 em vez de redirecionar para uma página de login.
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// RF02: sem login, nada fica acessível. Endpoints públicos usam [AllowAnonymous];
// os de admin, [Authorize(Roles = Roles.Admin)].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddScoped<CategoriesService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<VotingService>();
builder.Services.AddScoped<NominationsService>();
builder.Services.AddScoped<PicksService>();
builder.Services.AddScoped<RankingService>();
builder.Services.AddScoped<UsersService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

await app.SeedAdminAsync();

app.UseForwardedHeaders(); // precisa vir antes de qualquer middleware que leia o esquema/IP
app.UseExceptionHandler();
app.UseStatusCodePages();

// Em produção o Swagger só liga com Swagger:Enabled=true. Lá a API não é exposta
// diretamente (o Caddy só repassa /api/*): o acesso é por túnel SSH até 127.0.0.1:8080 da VPS.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.MapOpenApi().AllowAnonymous(); // senão a fallback policy bloqueia o documento do Swagger
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Palpitheon v1");
    });
}

// Sem UseHttpsRedirection: em produção o Caddy redireciona HTTP → HTTPS.

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
