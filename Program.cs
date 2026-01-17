using DoAnCoSo.Models;
using DoAnCoSo.Repositories;
using DoAnCoSo.Services;
using DoAnCoSo.Utilities;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<WarehouseService>();
builder.Services.AddScoped<WarehousePositionRepository>();
// Add services to the container.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(builder.Configuration.GetConnectionString("DefaultConnection"), 
        new MySqlServerVersion(new Version(8, 0, 0))));

// Add session services
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
// đăng ký Email
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddHostedService<LowStockBackgroundService>();
// Add HttpContextAccessor
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllersWithViews();

// Add authentication services
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Seed the database with default admin user
if (app.Environment.IsProduction() || app.Environment.IsDevelopment())
{
    // Only run seeding in Production or Development, not during design-time operations like migrations
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        var context = services.GetRequiredService<AppDbContext>();
        var logger = services.GetService<ILogger<Program>>();
        
        try
        {
            // Check if admin user already exists
            var adminExists = context.Users.Any(u => u.Username == "admin");
            if (!adminExists)
            {
                // Create default admin user
                var salt = PasswordHasher.GenerateSalt();
                var adminUser = new User
                {
                    Username = "admin",
                    Role = "admin",
                    PasswordHash = PasswordHasher.HashPassword("admin123", salt),
                    PasswordSalt = salt
                };
                
                context.Users.Add(adminUser);
                context.SaveChanges();
                logger?.LogInformation("Default admin user created successfully. Username: admin, Password: admin123");
            }
            else
            {
                logger?.LogInformation("Admin user already exists.");
            }
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "An error occurred while seeding the database.");
        }
    }
}

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = new FileExtensionContentTypeProvider
    {
        Mappings =
        {
            [".glb"] = "model/gltf-binary",
            [".gltf"] = "model/gltf+json"
        }
    }
});
app.UseRouting();

// Use session middleware
app.UseSession();

// Use authentication middleware
app.UseAuthentication();

// Use custom authorization middleware
app.UseAuthorizationMiddleware();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
