using KeyFinder.Web.Components;
using KeyFinder.Web.Data;
using KeyFinder.Web.Models;
using KeyFinder.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Trust the Orchids/Cloudflare reverse proxy headers
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();
builder.Services.AddHttpClient();
builder.Services.AddControllers();

// CORS pentru extensia Chrome (chrome-extension:// și localhost)
builder.Services.AddCors(options =>
{
    options.AddPolicy("ChromeExtension", policy =>
        policy.SetIsOriginAllowed(origin =>
                origin.StartsWith("chrome-extension://") ||
                origin.StartsWith("http://localhost") ||
                origin.StartsWith("https://localhost"))
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// AddDbContextFactory registers both IDbContextFactory<T> (singleton) and
// AppDbContext (scoped) so Identity, GameService and components all work.
builder.Services.AddDbContextFactory<AppDbContext>(opt =>
    opt.UseSqlite("Data Source=keyfinder.db"), ServiceLifetime.Scoped);

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit           = false;
    options.Password.RequireLowercase       = false;
    options.Password.RequireUppercase       = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength         = 6;
    options.SignIn.RequireConfirmedAccount  = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(opts =>
{
    opts.LoginPath         = "/login";
    opts.LogoutPath        = "/logout";
    opts.AccessDeniedPath  = "/access-denied";
    opts.ExpireTimeSpan    = TimeSpan.FromDays(14);
    opts.SlidingExpiration = true;
    opts.Cookie.SameSite   = SameSiteMode.Lax;
    opts.Cookie.HttpOnly   = true;
    // Prevent cookie middleware from issuing 302 redirects from our auth endpoints
    opts.Events.OnRedirectToReturnUrl = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/auth"))
            return Task.CompletedTask; // suppress redirect — our handler writes response
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<GameService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<PriceScraperService>();
builder.Services.AddScoped<EmailService>();
// Singleton + AddHostedService so admin can resolve it directly to trigger manual runs
builder.Services.AddSingleton<PriceUpdateWorker>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<PriceUpdateWorker>());

var app = builder.Build();

// Seed database and create default admin
using (var scope = app.Services.CreateScope())
{
    var db      = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    db.Database.EnsureCreated();

    // Adaugare coloana AvatarUrl (sigur, doar daca nu exista deja)
    try { db.Database.ExecuteSqlRaw("ALTER TABLE AspNetUsers ADD COLUMN AvatarUrl TEXT NULL"); }
    catch { /* coloana exista deja — ignore */ }

    // Creare tabel PriceHistory daca nu exista (EnsureCreated nu adauga tabele noi)
    db.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS PriceHistories (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            GameId INTEGER NOT NULL,
            StoreId INTEGER NOT NULL,
            Price decimal(18,2) NOT NULL,
            Currency TEXT NOT NULL DEFAULT 'RON',
            RecordedAt TEXT NOT NULL,
            FOREIGN KEY(GameId) REFERENCES Games(Id) ON DELETE CASCADE,
            FOREIGN KEY(StoreId) REFERENCES Stores(Id) ON DELETE CASCADE
        )
    """);
    db.Database.ExecuteSqlRaw("""
        CREATE INDEX IF NOT EXISTS IX_PriceHistories_GameId_StoreId_RecordedAt
        ON PriceHistories(GameId, StoreId, RecordedAt)
    """);

    // Creare tabel GenreCategories daca nu exista
    db.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS GenreCategories (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL
        )
    """);

    // Creare tabel PlatformCategories daca nu exista
    db.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS PlatformCategories (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL
        )
    """);

    // Seed genre categories
    if (!db.GenreCategories.Any())
    {
        var defaultGenres = new[] { "Action", "Adventure", "Horror", "Platformer", "Puzzle",
                                    "RPG", "Racing", "Sandbox", "Shooter", "Simulation",
                                    "Strategy", "Survival" };
        foreach (var genre in defaultGenres)
            db.GenreCategories.Add(new GenreCategory { Name = genre });
        db.SaveChanges();
    }

    // Seed platform categories
    if (!db.PlatformCategories.Any())
    {
        var defaultPlatforms = new[]
        {
            "PC", "Steam Deck",
            "PlayStation 5", "PlayStation 5 Pro",
            "PlayStation 4", "PlayStation 4 Pro", "PlayStation 3",
            "Xbox Series X", "Xbox Series S",
            "Xbox One", "Xbox One X", "Xbox One S",
            "Nintendo Switch 2", "Nintendo Switch",
            "Nintendo 3DS / 2DS", "PlayStation Vita",
            "ASUS ROG Ally", "Lenovo Legion Go", "MSI Claw"
        };
        foreach (var platform in defaultPlatforms)
            db.PlatformCategories.Add(new PlatformCategory { Name = platform });
        db.SaveChanges();
    }

    // Seed default stores
    if (!db.Stores.Any())
    {
        var defaultStores = new (string Name, string Url, string Emoji)[]
        {
            ("Steam",          "https://store.steampowered.com",              "🟦"),
            ("Eneba",          "https://www.eneba.com",                       "🟢"),
            ("Kinguin",        "https://www.kinguin.net",                     "🟠"),
            ("G2A",            "https://www.g2a.com",                         "🔴"),
            ("CDKeys",         "https://www.cdkeys.com",                      "💚"),
            ("Instant-Gaming", "https://www.instant-gaming.com",              "⚡"),
            ("Gamivo",         "https://www.gamivo.com",                      "🔵"),
            ("HRK Game",       "https://www.hrkgame.com",                     "🟤"),
        };
        foreach (var (name, url, emoji) in defaultStores)
            db.Stores.Add(new Store { StoreName = name, BaseUrl = url, LogoEmoji = emoji, IsActive = true });
        db.SaveChanges();
    }

    foreach (var role in new[] { "Admin", "User" })
            await roleMgr.CreateAsync(new IdentityRole(role));

    const string adminEmail = "admin@keyfinder.ro";
    if (await userMgr.FindByEmailAsync(adminEmail) is null)
    {
        var admin = new ApplicationUser
        {
            UserName       = adminEmail,
            Email          = adminEmail,
            DisplayName    = "Administrator",
            EmailConfirmed = true
        };
        await userMgr.CreateAsync(admin, "admin123");
        await userMgr.AddToRoleAsync(admin, "Admin");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseForwardedHeaders();
app.UseCors("ChromeExtension");
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// ── Auth API endpoints (bypass Blazor antiforgery — plain HTML form POST) ──

app.MapPost("/auth/login", async (
    [FromForm] string email,
    [FromForm] string password,
    [FromForm] string? returnUrl,
    UserManager<ApplicationUser>   userMgr,
    SignInManager<ApplicationUser> signIn,
    HttpContext ctx) =>
{
    var dest = string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl;

    var user = await userMgr.FindByEmailAsync(email.Trim());
    if (user is null || !await userMgr.CheckPasswordAsync(user, password))
        return Results.Redirect("/login?error=1");

    // Build principal then sign in — we suppress the cookie middleware 302
    // by writing the response ourselves before the middleware can redirect.
    var principal = await signIn.CreateUserPrincipalAsync(user);
    var props = new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14) };

    // Serialize the ticket manually using the cookie handler's data protector
    var authService = ctx.RequestServices.GetRequiredService<IAuthenticationService>();

    // Start writing HTML response immediately so the status code is 200 (not 302)
    ctx.Response.StatusCode  = 200;
    ctx.Response.ContentType = "text/html; charset=utf-8";

    // Sign in writes the Set-Cookie header — must happen before body
    await authService.SignInAsync(ctx, Microsoft.AspNetCore.Identity.IdentityConstants.ApplicationScheme, principal, props);

    user.LastLogin = DateTime.UtcNow;
    await userMgr.UpdateAsync(user);

    var html = $"""
        <!DOCTYPE html><html><head><meta charset="utf-8"/>
        <meta http-equiv="refresh" content="0;url={dest}"/>
        </head><body style="background:#0F0F1A;color:#E2E8F0;font-family:Inter,sans-serif;display:flex;align-items:center;justify-content:center;height:100vh;margin:0;">
        <div style="text-align:center;">
          <div style="font-size:2rem;font-weight:800;margin-bottom:12px;"><span style="color:#A78BFA">Key</span><span style="color:#10B981">Finder</span></div>
          <p style="color:#64748B;">Autentificat! Se redirectioneaza...</p>
          <script>window.location.replace("{dest}")</script>
        </div></body></html>
        """;
    await ctx.Response.WriteAsync(html);
    return Results.Empty;
}).DisableAntiforgery();

app.MapPost("/auth/register", async (
    [FromForm] string displayName,
    [FromForm] string email,
    [FromForm] string password,
    [FromForm] string confirm,
    UserManager<ApplicationUser>   userMgr,
    SignInManager<ApplicationUser> signIn,
    EmailService                   emailSvc,
    HttpContext ctx) =>
{
    if (password != confirm)
        return Results.Redirect("/register?error=mismatch");

    var emailTrimmed = email.Trim();
    var nameTrimmed  = displayName.Trim();

    if (password.Length < 6)
        return Results.Redirect("/register?error=" + Uri.EscapeDataString("Parola trebuie să aibă cel puțin 6 caractere."));

    if (await userMgr.FindByEmailAsync(emailTrimmed) is not null)
        return Results.Redirect("/register?error=" + Uri.EscapeDataString("Adresa de email este deja înregistrată."));

    var user = new ApplicationUser
    {
        UserName       = emailTrimmed,
        Email          = emailTrimmed,
        DisplayName    = nameTrimmed,
        EmailConfirmed = true,
    };

    var result = await userMgr.CreateAsync(user, password);
    if (!result.Succeeded)
    {
        var msg = Uri.EscapeDataString(result.Errors.First().Description);
        return Results.Redirect($"/register?error={msg}");
    }

    await userMgr.AddToRoleAsync(user, "User");

    // Trimite email de bun venit (fire-and-forget, nu blocăm login-ul)
    _ = emailSvc.SendWelcomeEmailAsync(emailTrimmed, nameTrimmed);

    var principal   = await signIn.CreateUserPrincipalAsync(user);
    var props       = new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14) };
    var authService = ctx.RequestServices.GetRequiredService<IAuthenticationService>();

    ctx.Response.StatusCode  = 200;
    ctx.Response.ContentType = "text/html; charset=utf-8";
    await authService.SignInAsync(ctx, Microsoft.AspNetCore.Identity.IdentityConstants.ApplicationScheme, principal, props);

    var html = """
        <!DOCTYPE html><html><head><meta charset="utf-8"/>
        <meta http-equiv="refresh" content="0;url=/"/>
        </head><body style="background:#0F0F1A;color:#E2E8F0;font-family:Inter,sans-serif;display:flex;align-items:center;justify-content:center;height:100vh;margin:0;">
        <div style="text-align:center;">
          <div style="font-size:2rem;font-weight:800;margin-bottom:12px;"><span style="color:#A78BFA">Key</span><span style="color:#10B981">Finder</span></div>
          <p style="color:#64748B;">Cont creat! Bun venit pe KeyFinder!</p>
          <script>window.location.replace("/")</script>
        </div></body></html>
        """;
    await ctx.Response.WriteAsync(html);
    return Results.Empty;
}).DisableAntiforgery();

app.MapGet("/auth/logout", async (SignInManager<ApplicationUser> signIn, HttpContext ctx) =>
{
    await signIn.SignOutAsync();
    ctx.Response.StatusCode  = 200;
    ctx.Response.ContentType = "text/html; charset=utf-8";
    var html = """
        <!DOCTYPE html><html><head><meta charset="utf-8"/>
        <meta http-equiv="refresh" content="0;url=/"/>
        </head><body style="background:#0F0F1A;color:#E2E8F0;font-family:Inter,sans-serif;display:flex;align-items:center;justify-content:center;height:100vh;margin:0;">
        <div style="text-align:center;">
          <div style="font-size:2rem;font-weight:800;margin-bottom:12px;"><span style="color:#A78BFA">Key</span><span style="color:#10B981">Finder</span></div>
          <p style="color:#64748B;">Deconectat! Se redirectioneaza...</p>
          <script>window.location.replace("/")</script>
        </div></body></html>
        """;
    await ctx.Response.WriteAsync(html);
    return Results.Empty;
});

app.MapControllers();   // ScraperBridgeController + orice alt API controller

app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode();

app.Run();
