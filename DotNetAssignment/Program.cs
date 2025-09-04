using System.Globalization;
using DotNetAssignment.Data;
using DotNetAssignment.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configuration binding
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));

// DbContext
builder.Services.AddDbContext<AppDbContext>(opts =>
    opts.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// Localization
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddControllers()
    .AddDataAnnotationsLocalization()
    .AddViewLocalization()
    .AddJsonOptions(opts =>
     {
         opts.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
     }); ;

var supportedCultures = new[] { "en", "hi", "ta" };
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en");
    options.SupportedCultures = supportedCultures.Select(c => new CultureInfo(c)).ToList();
    options.SupportedUICultures = supportedCultures.Select(c => new CultureInfo(c)).ToList();
});

// Auth
builder.Services.AddScoped<IAuthService, AuthService>();

var jwtOpts = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()!;
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOpts.Key));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOpts.Issuer,
            ValidAudience = jwtOpts.Audience,
            IssuerSigningKey = key
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "DotNetAssignment API", Version = "v1" });
    var jwtScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme."
    };
    c.AddSecurityDefinition("Bearer", jwtScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { jwtScheme, Array.Empty<string>() }
    });
});

var app = builder.Build();

// Apply localization
var locOptions = app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>();
app.UseRequestLocalization(locOptions.Value);

// Dev tooling
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Seed initial data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // Seed roles
    if (!db.Roles.Any())
    {
        db.Roles.AddRange(
            new DotNetAssignment.Models.Role { Name = "Admin", Description = "Administrator" },
            new DotNetAssignment.Models.Role { Name = "User", Description = "General user" }
        );
        db.SaveChanges();
    }

    // ? Seed default admin user if none exists
    if (!db.Users.Any())
    {
        var admin = new DotNetAssignment.Models.User
        {
            Username = "adminnew",
            Email = "adminnew@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123")
        };
        db.Users.Add(admin);
        db.SaveChanges();

        // Assign Admin role
        var adminRole = db.Roles.First(r => r.Name == "Admin");
        db.UserRoles.Add(new DotNetAssignment.Models.UserRole
        {
            UserId = admin.Id,
            RoleId = adminRole.Id
        });
        db.SaveChanges();
    }
}

app.Run();

