using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

string dbFolder;

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HOME")))
{
    dbFolder = Path.Combine(Environment.GetEnvironmentVariable("HOME")!, "data");
}
else
{
    dbFolder = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
}

Directory.CreateDirectory(dbFolder);

string dbPath = Path.Combine(dbFolder, "notlcccrm.db");
string connectionString = $"Data Source={dbPath}";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddDbContext<ChamberContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;
    options.Password.RequiredUniqueChars = 1;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    options.User.AllowedUserNameCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
    options.User.RequireUniqueEmail = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    options.SlidingExpiration = true;

    options.LoginPath = "/Account/StaffLogin";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.LogoutPath = "/Account/StaffLogout";
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole(SystemRoles.Admin));

    options.AddPolicy("StaffOnly", policy =>
        policy.RequireRole(
            SystemRoles.Admin,
            SystemRoles.Staff,
            SystemRoles.Sales,
            SystemRoles.Finance,
            SystemRoles.Manager));

    options.AddPolicy("SalesOrAdmin", policy =>
        policy.RequireRole(
            SystemRoles.Admin,
            SystemRoles.Sales));

    options.AddPolicy("FinanceOrAdmin", policy =>
        policy.RequireRole(
            SystemRoles.Admin,
            SystemRoles.Finance));

    options.AddPolicy("ManagerOrAdmin", policy =>
        policy.RequireRole(
            SystemRoles.Admin,
            SystemRoles.Manager));

    options.AddPolicy("MemberOnly", policy =>
        policy.RequireRole(SystemRoles.Member));
});

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
        var identityDb = services.GetRequiredService<ApplicationDbContext>();
        identityDb.Database.Migrate();

        var chamberDb = services.GetRequiredService<ChamberContext>();
        chamberDb.Database.Migrate();

        ChamberInitializer.Initialize(
            services,
            DeleteDatabase: false,
            UseMigrations: true,
            SeedSampleData: true);

        await ApplicationDbInitializer.Initialize(
            services,
            SeedRoles: true,
            SeedDefaultUsers: true);

        logger.LogInformation("Database migration and seeding completed successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database startup failed.");
        throw;
    }
}

app.Run();