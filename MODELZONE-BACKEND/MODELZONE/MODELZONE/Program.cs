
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
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing."
    );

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

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT Issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT Audience is missing.");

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
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)
            )
        };
    });

// CORS
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?? new[]
    {
        "http://localhost:5173",
        "http://127.0.0.1:5173"
    };

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

// Uploaded images
var uploadRoot = UploadSettings.GetRootPath(
    builder.Configuration,
    builder.Environment
);

Directory.CreateDirectory(
    Path.Combine(uploadRoot, "products")
);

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

// Apply pending database migrations before seeding data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await db.Database.MigrateAsync();
}

// Create roles and Admin account automatically
using (var scope = app.Services.CreateScope())
{
    var serviceProvider = scope.ServiceProvider;

    var roleManager = serviceProvider
        .GetRequiredService<RoleManager<IdentityRole<int>>>();

    var userManager = serviceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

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
                    string.Join(", ", result.Errors.Select(
                        e => e.Description
                    ))
                );
            }
        }
    }

    // Admin account settings from environment variables / configuration
    var adminUserName = builder.Configuration[
        "AdminAccount:UserName"
    ] ?? throw new InvalidOperationException(
        "Admin username is missing."
    );

    var adminEmail = builder.Configuration[
        "AdminAccount:Email"
    ] ?? throw new InvalidOperationException(
        "Admin email is missing."
    );

    var adminPassword = builder.Configuration[
        "AdminAccount:Password"
    ] ?? throw new InvalidOperationException(
        "Admin password is missing."
    );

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
                string.Join(", ", createResult.Errors.Select(
                    e => e.Description
                ))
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
                string.Join(", ", roleResult.Errors.Select(
                    e => e.Description
                ))
            );
        }
    }
}

// Seed basic shop data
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

// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// HTTPS
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// CORS
app.UseCors("Frontend");

// Uploaded product images: /uploads/products/...
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadRoot),
    RequestPath = "/uploads"
});

// Vue frontend static files
app.UseDefaultFiles();
app.UseStaticFiles();

// Authentication and authorization
app.UseAuthentication();
app.UseAuthorization();

// API controllers
app.MapControllers();

// Vue Router fallback
app.MapFallback(async context =>
{
    var path = context.Request.Path;

    if (path.StartsWithSegments("/api") ||
        path.StartsWithSegments("/uploads"))
    {
        context.Response.StatusCode =
            StatusCodes.Status404NotFound;

        return;
    }

    var indexPath = Path.Combine(
        app.Environment.WebRootPath ?? "wwwroot",
        "index.html"
    );

    if (!File.Exists(indexPath))
    {
        context.Response.StatusCode =
            StatusCodes.Status404NotFound;

        return;
    }

    context.Response.ContentType = "text/html; charset=utf-8";

    await context.Response.SendFileAsync(indexPath);
});

app.Run();
