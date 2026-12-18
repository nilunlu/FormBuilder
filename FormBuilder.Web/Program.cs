using FormBuilder.Business.Services;
using FormBuilder.Business.Validation;
using FormBuilder.Common.Interfaces;
using FormBuilder.Data.Context;
using FormBuilder.Data.Entities;
using FormBuilder.DataAccess.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ASP.NET Core MVC + CSRF protection for every unsafe HTTP method.
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var databaseDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(databaseDirectory);
var databaseFile = Path.Combine(databaseDirectory, "formbuilder.sqlite");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Data Source={databaseFile}"));

builder.Services.AddIdentity<AppUser, IdentityRole<int>>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.SignIn.RequireConfirmedEmail = false; // local prototype; configure email confirmation before production.
}).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    options.AccessDeniedPath = "/account/denied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// A modest per-IP rate limit protects the anonymous iframe submission endpoint.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("embedded-submissions", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// DIP + DI: controllers/services require abstractions, not concrete storage classes.
builder.Services.AddScoped<IFormRepository, FormRepository>();
builder.Services.AddScoped<IResponseRepository, ResponseRepository>();
builder.Services.AddScoped<IFormService, FormService>();
builder.Services.AddScoped<FormResponseValidator>();
builder.Services.AddScoped<IFieldRule, RequiredRule>();
builder.Services.AddScoped<IFieldRule, EmailRule>();
builder.Services.AddScoped<IFieldRule, CharacterRule>();
builder.Services.AddScoped<IFieldRule, LengthRule>();
builder.Services.AddScoped<IFieldRule, NumberRule>();
builder.Services.AddScoped<IFieldRule, DateRule>();
builder.Services.AddScoped<IFieldRule, OptionsRule>();
builder.Services.AddScoped<IFieldRule, CheckboxRule>();
builder.Services.AddScoped<IFieldRule, MatchRule>();

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
// Prevent framing of the administration UI; only public /embed pages are frameable.
app.Use(async (context, next) =>
{
    context.Response.Headers["Content-Security-Policy"] =
        context.Request.Path.StartsWithSegments("/embed") ? "frame-ancestors *" : "frame-ancestors 'self'";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

// Zero-config local prototype: EnsureCreated initializes SQLite on first run.
// See README before switching to EF migrations or deploying publicly.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
    foreach (var role in new[] { "Admin", "Creator", "User" })
        if (!await roles.RoleExistsAsync(role))
            await roles.CreateAsync(new IdentityRole<int>(role));

    // Optional secure provisioning: export both environment variables before first launch.
    var adminEmail = Environment.GetEnvironmentVariable("FORMBUILDER_ADMIN_EMAIL");
    var adminPassword = Environment.GetEnvironmentVariable("FORMBUILDER_ADMIN_PASSWORD");
    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var exists = await users.FindByEmailAsync(adminEmail);
        if (exists is null)
        {
            var admin = new AppUser { UserName = adminEmail, Email = adminEmail, FullName = "FormBuilder Admin" };
            var created = await users.CreateAsync(admin, adminPassword);
            if (created.Succeeded) await users.AddToRoleAsync(admin, "Admin");
            else app.Logger.LogWarning("Admin seeding failed: {Errors}",
                string.Join(", ", created.Errors.Select(e => e.Description)));
        }
    }
}
app.Run();
