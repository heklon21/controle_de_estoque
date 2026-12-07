using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using ControleEstoque.Components;
using ControleEstoque.Data;
using ControleEstoque.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile(
        "appsettings.Local.json",
        optional: true,
        reloadOnChange: true);
}

// Environment variables override JSON settings and hold server-side secrets.
builder.Configuration.AddEnvironmentVariables();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Connection string 'Default' is not configured. " +
        "Use appsettings.Local.json locally or ConnectionStrings__Default on the server.");

builder.Services.AddDbContextFactory<StockDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<StockInventory>();
builder.Services.AddScoped<StockMovementService>();
builder.Services.AddScoped<AgendaRepository>();
builder.Services.AddHttpClient<WeatherService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("ControleEstoque/1.0");
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "ControleEstoque.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.LoginPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<StockDbContext>>();
    await using var db = await dbFactory.CreateDbContextAsync();
    await db.Database.MigrateAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

// Keep public assets (login CSS and logo) available before the auth policy.
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// The health endpoint is protected like the rest of the application.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .RequireAuthorization();

app.MapGet("/login", (HttpContext context, IAntiforgery antiforgery, IConfiguration configuration) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        return Results.Redirect("/");
    }

    var configured = !string.IsNullOrWhiteSpace(configuration["Login:Username"])
        && !string.IsNullOrEmpty(configuration["Login:Password"]);
    var isInvalid = context.Request.Query["error"] == "1";
    var returnUrl = GetLocalReturnUrl(context.Request.Query["ReturnUrl"]);
    var token = HtmlEncoder.Default.Encode(
        antiforgery.GetAndStoreTokens(context).RequestToken ?? string.Empty);
    var encodedReturnUrl = HtmlEncoder.Default.Encode(returnUrl);
    var message = !configured
        ? "Configure Login__Username e Login__Password no servidor para habilitar o acesso."
        : isInvalid
            ? "Usu&aacute;rio ou senha inv&aacute;lidos."
            : string.Empty;
    var messageClass = configured ? "login-message login-message-error" : "login-message login-message-info";
    var disabled = configured ? string.Empty : "disabled";

    var html = $$"""
        <!DOCTYPE html>
        <html lang="pt-BR">
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1" />
            <meta name="theme-color" content="#80090d" />
            <title>Entrar | Controle de Estoque</title>
            <link rel="stylesheet" href="/app.css?v=55" />
        </head>
        <body class="login-body">
            <main class="login-page">
                <section class="login-card" aria-labelledby="login-title">
                    <img class="login-logo" src="/images/mhelbeef-logo-white.png" alt="Mhelbeef Churrasco Defumado" />
                    <div class="login-avatar" aria-hidden="true">
                        <svg viewBox="0 0 64 64" fill="none">
                            <circle cx="32" cy="32" r="32" />
                            <path d="M32 34c7.2 0 13-5.8 13-13S39.2 8 32 8 19 13.8 19 21s5.8 13 13 13Z" />
                            <path d="M10 58c2.4-11.3 11.4-18 22-18s19.6 6.7 22 18" />
                        </svg>
                    </div>
                    <p class="login-eyebrow">ACESSO RESTRITO</p>
                    <h1 id="login-title">Bem-vindo de volta</h1>
                    <p class="login-subtitle">Entre para acessar o controle de estoque.</p>
                    {{(message.Length == 0 ? string.Empty : $"<p class=\"{messageClass}\" role=\"alert\">{message}</p>")}}
                    <form method="post" action="/login" class="login-form">
                        <input type="hidden" name="__RequestVerificationToken" value="{{token}}" />
                        <input type="hidden" name="ReturnUrl" value="{{encodedReturnUrl}}" />
                        <label class="login-visually-hidden" for="login-username">Usu&aacute;rio</label>
                        <div class="login-input-wrap">
                            <svg viewBox="0 0 24 24" fill="none" aria-hidden="true">
                                <circle cx="12" cy="8" r="3.5" />
                                <path d="M4.5 20c.7-3.5 3.4-5.5 7.5-5.5s6.8 2 7.5 5.5" />
                            </svg>
                            <input id="login-username" name="Username" type="text" placeholder="Usu&aacute;rio" autocomplete="username" required autofocus />
                        </div>
                        <label class="login-visually-hidden" for="login-password">Senha</label>
                        <div class="login-input-wrap">
                            <svg viewBox="0 0 24 24" fill="none" aria-hidden="true">
                                <rect x="4.5" y="10" width="15" height="11" rx="2" />
                                <path d="M8 10V7a4 4 0 0 1 8 0v3M12 14v3" />
                            </svg>
                            <input id="login-password" name="Password" type="password" placeholder="Senha" autocomplete="current-password" required />
                        </div>
                        <button class="login-submit" type="submit" {{disabled}}>Entrar</button>
                    </form>
                    <p class="login-footer">Mhelbeef Churrasco Defumado</p>
                </section>
            </main>
        </body>
        </html>
        """;

    return Results.Content(html, "text/html; charset=utf-8");
}).AllowAnonymous();

app.MapPost("/login", async (
    HttpContext context,
    IConfiguration configuration,
    IAntiforgery antiforgery) =>
{
    try
    {
        await antiforgery.ValidateRequestAsync(context);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest("Formulario expirado. Recarregue a pagina de login.");
    }

    var configuredUsername = configuration["Login:Username"];
    var configuredPassword = configuration["Login:Password"];
    if (string.IsNullOrWhiteSpace(configuredUsername) || string.IsNullOrEmpty(configuredPassword))
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    var form = await context.Request.ReadFormAsync();
    var suppliedUsername = Encoding.UTF8.GetBytes(form["Username"].ToString());
    var expectedUsername = Encoding.UTF8.GetBytes(configuredUsername);
    var suppliedPassword = Encoding.UTF8.GetBytes(form["Password"].ToString());
    var expectedPassword = Encoding.UTF8.GetBytes(configuredPassword);
    var credentialsMatch = CryptographicOperations.FixedTimeEquals(suppliedUsername, expectedUsername)
        & CryptographicOperations.FixedTimeEquals(suppliedPassword, expectedPassword);

    var returnUrl = GetLocalReturnUrl(form["ReturnUrl"]);
    if (!credentialsMatch)
    {
        return Results.Redirect($"/login?error=1&ReturnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, configuredUsername),
        new Claim(ClaimTypes.Name, configuredUsername)
    };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity));

    return Results.LocalRedirect(returnUrl);
}).AllowAnonymous();

app.MapGet("/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
}).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .RequireAuthorization();

app.Run();

static string GetLocalReturnUrl(string? value)
{
    if (string.IsNullOrWhiteSpace(value)
        || !value.StartsWith('/')
        || value.StartsWith("//", StringComparison.Ordinal)
        || value.StartsWith("/\\", StringComparison.Ordinal))
    {
        return "/";
    }

    return value;
}
