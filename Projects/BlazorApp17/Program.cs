using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using System.Globalization;
using Localization;
using Microsoft.AspNetCore.Authorization;
using Navigation;
using IdentityManagement;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BlazorApp17.Components;
using BlazorApp17.Components.Account;
using BlazorApp17.Data;
using DbContexts;
using DbModels;
using DbProviders;
using Logging;
using Modals;

var seedAdmin = args.Contains("--seed-admin");
var builder = WebApplication.CreateBuilder(args.Where(x=>x!="--seed-admin").ToArray());

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
    builder.Services.AddDbContextFactory<XDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// EF Core veri erişimi, DbProvider, DbModel
builder.Services.AddScoped(typeof(IDbProvider<>), typeof(DbProvider<>));
builder.Services.AddTransient(typeof(IDbModel<>), typeof(DbModel<>));

//Logging
builder.Services.AddSingleton<FileLogger>();
builder.Services.AddScoped<DbLogger>();
builder.Services.AddScoped<LogService>();
builder.Services.AddScoped<LogReader>();

//Modal
builder.Services.AddScoped<ModalService>();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequiredUniqueChars = 1;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();
// Statik dosyalar ve kalıcı uygulama verileri
builder.Services.AddSingleton<FileStorage.ExternalFileStorageService>();
builder.Services.AddScoped<UserAdministrationService>();

builder.Services.AddAuthorization();

builder.Services.AddSingleton<NavMenuService>();

builder.Services.AddSingleton<UserAccessService>();

builder.Services.AddSingleton<IAuthorizationPolicyProvider, NavMenuAuthorizationPolicyProvider>();

builder.Services.AddSingleton<IAuthorizationHandler, NavMenuAuthorizationHandler>();

builder.Services.AddLocalization();

builder.Services.AddSingleton<ResxLanguageCatalog>();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = CultureInfo.GetCultures(CultureTypes.AllCultures).Where(culture => culture.Name.Length > 0).ToArray();
    options.DefaultRequestCulture = new("tr");
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
    options.RequestCultureProviders = [new CookieRequestCultureProvider(), new AcceptLanguageHeaderRequestCultureProvider()];
});

builder.Services.AddSingleton<LanguageFiles>();
builder.Services.AddSingleton<JsonLocalizer>();
builder.Services.AddScoped<LanguageAdministrationService>();

builder.Services.AddHttpClient("GivingApi", client => client.Timeout = TimeSpan.FromSeconds(60))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
builder.Services.AddScoped<Authorization.OperationAuthorization>();
builder.Services.AddScoped<ApiServices.ApiSessionState>();
builder.Services.AddScoped<ApiServices.ApiService>();
builder.Services.AddSingleton<ApiServices.VolunteerApiDefinition>();
builder.Services.AddScoped<ApiServices.VolunteerApiService>();
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();

builder.Services.AddSingleton<FileStorage.FileUploadStore>();
builder.Services.AddScoped<FileStorage.UploadFileService>();
builder.Services.AddScoped<FileStorage.VolunteerImageService>();

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
builder.Services.AddSingleton<Reports.ReportImageReader>();
builder.Services.AddSingleton<Reports.ReportRenderer>();
builder.Services.AddSingleton<Reports.VolunteerReport>();
builder.Services.AddSingleton<Reports.VolunteerTeamReport>();

builder.Services.AddSingleton<Charts.ScottPlotChartService>();
builder.Services.AddScoped<GivingServices.GivingService>();
builder.Services.AddSingleton<Reports.DonationReport>();

// Aynı tarayıcıda iki sitenin oturum çerezleri birbirinin üzerine yazılmaz.
var siteSuffix = builder.Configuration["Site:Suffix"] ?? "";
var applicationName = $"{builder.Environment.ApplicationName}{siteSuffix}";
// Cookies are host-scoped, not port-scoped: local 5217 and Docker A 8171
// must not overwrite each other's Identity and antiforgery cookies.
var cookieNamePrefix = builder.Environment.IsDevelopment() ? $"{applicationName}.Local" : applicationName;
foreach (var scheme in new[]
{
    IdentityConstants.ApplicationScheme,
    IdentityConstants.ExternalScheme,
    IdentityConstants.TwoFactorRememberMeScheme,
    IdentityConstants.TwoFactorUserIdScheme
})
{
    builder.Services.Configure<CookieAuthenticationOptions>(scheme, options =>
    {
        options.Cookie.Name = $"{cookieNamePrefix}.{scheme}";
    });
}

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = $"{cookieNamePrefix}.Antiforgery";
});
var dataProtection = builder.Services.AddDataProtection().SetApplicationName(applicationName);
var keyPath = builder.Configuration["DataProtection:KeyPath"];
if (!string.IsNullOrWhiteSpace(keyPath))
{
    Directory.CreateDirectory(keyPath);
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keyPath));
}

var app = builder.Build();

// Yalnız kurulum komutunda; parola ortam değişkeninden gelir, kaynakta tutulmaz.
if (seedAdmin)
{
    await using var scope = app.Services.CreateAsyncScope();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    foreach (var role in new[]{"SystemAdmin","Admin","User","Coordinator","DonationOfficer","Volunteer","Donor"})
    {
        if (!await roles.RoleExistsAsync(role))
        {
            var roleResult = await roles.CreateAsync(new IdentityRole(role));
            if (!roleResult.Succeeded) throw new InvalidOperationException("Rol oluşturulamadı.");
        }
    }
    var admin = await users.FindByNameAsync("sa");
    if (admin is null)
    {
        var password = Environment.GetEnvironmentVariable("BLAZOR17_ADMIN_PASSWORD")
            ?? throw new InvalidOperationException("Kurulum için yönetici parolası gerekli.");
        admin = new ApplicationUser { UserName = "sa", Email = "sa@mail", EmailConfirmed = true };
        var result = await users.CreateAsync(admin, password);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(" | ",result.Errors.Select(e=>e.Description)));
    }
    if (!await users.IsInRoleAsync(admin,"SystemAdmin"))
    {
        var result=await users.AddToRoleAsync(admin,"SystemAdmin");
        if (!result.Succeeded) throw new InvalidOperationException("Yönetici rolü atanamadı.");
    }
    Console.WriteLine("BlazorApp17 yönetici ve roller hazır.");
    return;
}


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    if (app.Configuration.GetValue("HttpsRedirection:Enabled", true))
        app.UseHsts();
}

if (app.Configuration.GetValue("HttpsRedirection:Enabled", true))
    app.UseHttpsRedirection();

app.UseStaticFiles();
var storage = app.Services.GetRequiredService<FileStorage.ExternalFileStorageService>();
app.UseStaticFiles(new StaticFileOptions { FileProvider = storage.Provider, RequestPath = FileStorage.ExternalFileStorageService.RequestPath });
app.UseRequestLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

app.MapResxLanguageEndpoint();
app.MapJsonLanguageEndpoint();
app.MapControllers();
app.Run();
