
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Application.Interfaces.Services;
using MODELZONE.Application.Services;
using MODELZONE.Domain.Entities;
using MODELZONE.Infrastructure.Identity;
using MODELZONE.Infrastructure.Persistence;
using MODELZONE.Infrastructure.Repositories;
using MODELZONE.Infrastructure.Services;

using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.FileProviders;

using System.Text;
using MODELZONE.API;
using MODELZONE.Application.Repositories;

var builder = WebApplication.CreateBuilder(args);

var isDevelopment = builder.Environment.IsDevelopment();

// CONTROLLERS
builder.Services.AddControllers();

// SWAGGER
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

// MYSQL DATABASE
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing."
    );

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        connectionString,
        ServerVersion.AutoDetect(connectionString)
    )
);

// ASP.NET IDENTITY
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<int>>(options =>
    {
        options.User.RequireUniqueEmail = true;
    })
    .AddErrorDescriber<HungarianIdentityErrorDescriber>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// JWT AUTHENTICATION
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT Key is missing.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT Issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT Audience is missing.");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "JWT Key must contain at least 32 bytes."
    );
}

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,

                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtKey)
                ),

                ClockSkew = TimeSpan.FromMinutes(1)
            };
    });

// CORS – csak fejlesztői környezetben
if (isDevelopment)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Frontend", policy =>
            policy
                .WithOrigins(
                    "http://localhost:5173",
                    "http://127.0.0.1:5173"
                )
                .AllowAnyHeader()
                .AllowAnyMethod());
    });
}

// UPLOAD SETTINGS
var uploadRoot = UploadSettings.GetRootPath(
    builder.Configuration,
    builder.Environment
);

Directory.CreateDirectory(
    Path.Combine(uploadRoot, "products")
);

// REPOSITORIES
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IBrandRepository, BrandRepository>();
builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICouponRepository, CouponRepository>();
builder.Services.AddScoped<ISettingsRepository, SettingsRepository>();

// SERVICES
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

// DATABASE MIGRATIONS
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await db.Database.MigrateAsync();
}

// ADMIN AND ROLE INITIALIZATION
using (var scope = app.Services.CreateScope())
{
    var serviceProvider = scope.ServiceProvider;

    var roleManager =
        serviceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();

    var userManager =
        serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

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
                    string.Join(", ",
                        result.Errors.Select(e => e.Description))
                );
            }
        }
    }

    var adminUserName =
        builder.Configuration["AdminAccount:UserName"]
        ?? throw new InvalidOperationException(
            "Admin username is missing."
        );

    var adminEmail =
        builder.Configuration["AdminAccount:Email"]
        ?? throw new InvalidOperationException(
            "Admin email is missing."
        );

    var adminPassword =
        builder.Configuration["AdminAccount:Password"]
        ?? throw new InvalidOperationException(
            "Admin password is missing."
        );

    var adminUser =
        await userManager.FindByEmailAsync(adminEmail);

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
                string.Join(", ",
                    createResult.Errors.Select(e => e.Description))
            );
        }
    }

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
                string.Join(", ",
                    roleResult.Errors.Select(e => e.Description))
            );
        }
    }
}

// SHOP DATA SEEDING
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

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
            }
        );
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

// HTTP PIPELINE
if (!isDevelopment)
{
    app.UseHttpsRedirection();
}
else
{
    app.UseCors("Frontend");
}

// SWAGGER
if (isDevelopment)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// VUE FRONTEND STATIC FILES
app.UseDefaultFiles();
app.UseStaticFiles();

// UPLOADED PRODUCT IMAGES
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadRoot),
    RequestPath = "/uploads"
});

// AUTHENTICATION AND AUTHORIZATION
app.UseAuthentication();
app.UseAuthorization();

// API CONTROLLERS
app.MapControllers();

// VUE ROUTER FALLBACK
app.MapFallback(async context =>
{
    var path = context.Request.Path.Value ?? "";

    if (path.StartsWith(
            "/api",
            StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith(
            "/uploads",
            StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    var indexPath = Path.Combine(
        app.Environment.WebRootPath ?? "wwwroot",
        "index.html"
    );

    if (File.Exists(indexPath))
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(indexPath);
    }
    else
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsync(
            "MODELZONE frontend is not deployed yet."
        );
    }
});

app.Run();
