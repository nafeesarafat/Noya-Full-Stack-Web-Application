
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NewProject.Api.Data;
using NewProject.Api.Services;
using Microsoft.OpenApi.Models;



var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();


builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString(
            "DefaultConnection"),
        sqlOptions => sqlOptions.CommandTimeout(120)));

// services
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ProfileImageStorage>();
builder.Services.AddScoped<GmailEmailSender>();
builder.Services.AddScoped<AdminAccountSeeder>();
builder.Services.AddScoped<NotificationService>();

// invoice service
builder.Services.AddScoped<InvoicePdfService>();
builder.Services.AddScoped<OrderInvoiceEmailService>();

// jwt
string jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT key is missing.");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "JWT key must be at least 32 bytes.");
}

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],

                ValidateAudience = true,
                ValidAudience = builder.Configuration["Jwt:Audience"],

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtKey)),

                RoleClaimType = ClaimTypes.Role,

                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Apply pending schema changes when the configured database is reachable.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    // Apply pending schema changes when database is reachable.
    using (var serviceScope = app.Services.CreateScope())
    {
        var database = serviceScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        try
        {
            await database.Database.OpenConnectionAsync();
            await database.Database.CloseConnectionAsync();

            app.Logger.LogInformation(
                "Successfully connected to SQL Server database.");

            app.Logger.LogInformation(
                "Applying pending EF Core migrations...");

            await database.Database.MigrateAsync();

            app.Logger.LogInformation(
                "Database migrations completed.");

            var seeder = serviceScope.ServiceProvider
                .GetRequiredService<AdminAccountSeeder>();

            await seeder.SeedAsync();
        }
        catch (Exception ex)
        {
            app.Logger.LogError(
                ex,
                "Database initialization failed. Check SQL Server connection or migrations.");
        }
    }
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
