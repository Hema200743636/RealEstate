using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Data.Seed;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Web.Controllers;
using Makany.Web.Infrastructure;
using Makany.Web.Resources;
using Makany.Web.Services;

var builder = WebApplication.CreateBuilder(args);

var provider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var useSqlite = provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase);

builder.Services.AddDbContext<MakanyDbContext>(options =>
{
    if (useSqlite)
    {
        options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=makany.db");
    }
    else
    {
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("DefaultConnection"),
            sql => sql.MigrationsAssembly(typeof(MakanyDbContext).Assembly.FullName)
                      .EnableRetryOnFailure(3));
    }
});

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddEntityFrameworkStores<MakanyDbContext>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>()
    .AddErrorDescriber<MakanyIdentityErrorDescriber>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Cookie.Name = "Makany.Auth";
});

// A deactivated account is signed out within five minutes (FR-07).
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(5));

builder.Services.AddScoped<FriendlyDbErrorFilter>();
builder.Services.AddControllersWithViews(o => o.Filters.Add<FriendlyDbErrorFilter>())
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(o =>
        o.DataAnnotationLocalizerProvider = (type, factory) => factory.Create(typeof(SharedResource)));

// Bilingual interface: English (default) and Arabic. The choice is kept in a cookie set by
// LanguageController, and the views read the strings from Resources/SharedResource*.resx.
var supportedCultures = new[]
{
    new CultureInfo("en"),
    new CultureInfo("ar-EG")
};
// The demo account list on the login page is a development convenience only.
builder.Services.AddSingleton(new Makany.Web.Options.DemoOptions
{
    ShowAccounts = builder.Configuration.GetValue("Demo:ShowAccounts", builder.Environment.IsDevelopment())
});

builder.Services.AddScoped<Makany.Web.Services.Email.IEmailSender, Makany.Web.Services.Email.SmtpEmailSender>();

// Keep the DataProtection keys on disk so password reset links and auth cookies survive an
// app pool recycle on a shared host. The folder is outside source control.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (string.IsNullOrWhiteSpace(keysPath))
    keysPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys");
Directory.CreateDirectory(keysPath);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
    .SetApplicationName("Makany");

builder.Services.AddSingleton<LocalizedDisplayNameProvider>();
builder.Services.AddOptions<Microsoft.AspNetCore.Mvc.MvcOptions>()
    .Configure<LocalizedDisplayNameProvider>((o, provider) => o.ModelMetadataDetailsProviders.Add(provider));

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en", "en");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.RequestCultureProviders.Insert(0, new CookieRequestCultureProvider
    {
        CookieName = LanguageController.CultureCookieName
    });
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = "Makany.Session";
});

builder.Services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
builder.Services.AddScoped<IUnitSearchService, UnitSearchService>();
builder.Services.AddScoped<ILeadService, LeadService>();
builder.Services.AddScoped<IVisitService, VisitService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IPaymentCalculator, PaymentCalculator>();
builder.Services.AddScoped<IRatingService, RatingService>();
builder.Services.AddScoped<IMediaStorage, MediaStorage>();
builder.Services.AddScoped<CompareList>();

builder.Services.AddAuthorization(options =>
{
    // Every page requires a signed-in user unless it is explicitly marked [AllowAnonymous] (BR-01, FR-04).
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.AddPolicy(Policies.AdminOnly, p => p.RequireRole(Roles.Admin));
    options.AddPolicy(Policies.Management, p => p.RequireRole(Roles.Admin, Roles.Manager));
    options.AddPolicy(Policies.Staff, p => p.RequireRole(Roles.Admin, Roles.Manager, Roles.Sales));
    // Customer-only screens: a staff or admin session is refused even when the account also
    // carries the customer role (AD-44, AD-45).
    options.AddPolicy(Policies.CustomerOnly, p => p.RequireAssertion(context =>
        context.User.IsInRole(Roles.Customer) &&
        !context.User.IsInRole(Roles.Admin) &&
        !context.User.IsInRole(Roles.Manager) &&
        !context.User.IsInRole(Roles.Sales)));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseRequestLocalization();

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "areas", pattern: "{area:exists}/{controller=Projects}/{action=Index}/{id?}");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

// Create the database and seed roles / demo data.
if (app.Configuration.GetValue("Database:InitializeOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    var db = services.GetRequiredService<MakanyDbContext>();
    try
    {
        if (useSqlite)
        {
            logger.LogInformation("Using SQLite database (development mode).");
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            logger.LogInformation("Applying SQL Server migrations...");
            await db.Database.MigrateAsync();
        }

        await DbSeeder.SeedAsync(services, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database initialization failed. Check the connection string in appsettings.json, " +
                            "or set Database:Provider to \"Sqlite\" to run without SQL Server.");
        throw;
    }
}

app.Run();
