
using MODELZONE.Application.Repositories;
using MODELZONE.Application.Interfaces.Services;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using MODELZONE.Application.Services;
using MODELZONE.Infrastructure.Identity;
using MODELZONE.Infrastructure.Persistence;
using MODELZONE.Infrastructure.Repositories;
using MODELZONE.Infrastructure.Services;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.API;
using MODELZONE.Domain.Entities;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Ide illeszd be a JWT tokent.",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

// Database connection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        connectionString,
        ServerVersion.AutoDetect(connectionString)
    )
);

// ASP.NET Identity
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<int>>(options =>
    {
        options.User.RequireUniqueEmail = true;
    })
    .AddErrorDescriber<HungarianIdentityErrorDescriber>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// JWT authentication
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT Key is missing.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)
            )
        };
    });



// CORS: a Vue frontend (Vite) címei. Éles környezetben a Cors:AllowedOrigins
// beállításban kell megadni a frontend tényleges címét.
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?? new[] { "http://localhost:5173", "http://127.0.0.1:5173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

// Feltöltött képek mappája (/uploads alatt érhető el)
var uploadRoot = UploadSettings.GetRootPath(builder.Configuration, builder.Environment);
Directory.CreateDirectory(Path.Combine(uploadRoot, "products"));

// Repositories
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IBrandRepository, BrandRepository>();
builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICouponRepository, CouponRepository>();
builder.Services.AddScoped<ISettingsRepository, SettingsRepository>();


// Services
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IBrandService, BrandService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICouponService, CouponService>();
builder.Services.AddScoped<ISettingsService, SettingsService>();
builder.Services.AddScoped<IUserAdminService, UserAdminService>();

var app = builder.Build();

// Create roles and Admin account automatically
using (var scope = app.Services.CreateScope())
{
    var serviceProvider = scope.ServiceProvider;

    var roleManager = serviceProvider
        .GetRequiredService<RoleManager<IdentityRole<int>>>();

    var userManager = serviceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    // Create roles
    string[] roles = { "Admin", "User" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(
                new IdentityRole<int>(role)
            );

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create role {role}: " +
                    string.Join(", ", result.Errors.Select(e => e.Description))
                );
            }
        }
    }

    // Read Admin account settings from User Secrets
    var adminUserName = builder.Configuration["AdminAccount:UserName"]
        ?? throw new InvalidOperationException("Admin username is missing.");

    var adminEmail = builder.Configuration["AdminAccount:Email"]
        ?? throw new InvalidOperationException("Admin email is missing.");

    var adminPassword = builder.Configuration["AdminAccount:Password"]
        ?? throw new InvalidOperationException("Admin password is missing.");

    // Check whether the Admin account already exists
    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        adminUser = new ApplicationUser
        {
            UserName = adminUserName,
            Email = adminEmail,
            FullName = adminUserName,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(
            adminUser,
            adminPassword
        );

        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Admin account creation failed: " +
                string.Join(", ", createResult.Errors.Select(e => e.Description))
            );
        }
    }

    // Make sure the account has the Admin role
    if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
    {
        var roleResult = await userManager.AddToRoleAsync(
            adminUser,
            "Admin"
        );

        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not assign Admin role: " +
                string.Join(", ", roleResult.Errors.Select(e => e.Description))
            );
        }
    }
}

// Seed the basic shop data (only when the tables are empty)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (!await db.Categories.AnyAsync())
    {
        db.Categories.AddRange(
            new Category
            {
                Name = "LEGO",
                Description = "LEGO készletek és építési élmények",
                IsFeatured = true
            },
            new Category
            {
                Name = "F1 modellek",
                Description = "Formula–1 modellek gyűjtőknek",
                IsFeatured = true
            });
    }

    if (!await db.Brands.AnyAsync())
    {
        db.Brands.Add(new Brand
        {
            Name = "LEGO",
            Description = "LEGO készletek"
        });
    }

    if (!await db.ShopSettings.AnyAsync())
    {
        db.ShopSettings.Add(new ShopSettings { Id = 1 });
    }

    await db.SaveChangesAsync();
}

// Swagger configuration
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// HTTP pipeline
// Fejlesztés közben nincs HTTPS-átirányítás: a böngésző a CORS előzetes (preflight)
// kérést nem követi átirányításon át, így a frontend a http://localhost:5175 címet is elérhesse.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("Frontend");

// A feltöltött termékképek kiszolgálása: /uploads/products/...
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadRoot),
    RequestPath = "/uploads"
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
