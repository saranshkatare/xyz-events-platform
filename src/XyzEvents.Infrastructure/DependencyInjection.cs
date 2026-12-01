using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using XyzEvents.Application.Services;
using XyzEvents.Domain.Repositories;
using XyzEvents.Infrastructure.Data;
using XyzEvents.Infrastructure.Identity;
using XyzEvents.Infrastructure.Repositories;
using XyzEvents.Infrastructure.Services;

namespace XyzEvents.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Data Source=XyzEvents.db";

        var dbProvider = configuration["DatabaseProvider"];
        bool isSqlServerConnection = connectionString.Contains("Initial Catalog=", StringComparison.OrdinalIgnoreCase)
            || connectionString.Contains("Database=", StringComparison.OrdinalIgnoreCase)
            || connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase);

        bool useSqlite = !isSqlServerConnection && (
            string.Equals(dbProvider, "Sqlite", StringComparison.OrdinalIgnoreCase)
            || connectionString.Contains(".db", StringComparison.OrdinalIgnoreCase)
            || connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase));

        if (useSqlite)
        {
            var effectiveConnectionString = connectionString;
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"))
                && string.Equals(connectionString.Trim(), "Data Source=XyzEvents.db", StringComparison.OrdinalIgnoreCase))
            {
                var azureTempDbPath = Path.Combine(Path.GetTempPath(), "XyzEvents.db");
                effectiveConnectionString = $"Data Source={azureTempDbPath}";
            }

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(effectiveConnectionString, b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));
        }
        else
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString, b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));
        }

        services.AddIdentity<AppIdentityUser, AppIdentityRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        var jwtSecret = configuration["Jwt:Secret"] 
            ?? "SuperSecretFallbackKeyForDevOnly1234567890!XYZEventsApp";
        var jwtIssuer = configuration["Jwt:Issuer"] ?? "XyzEventsAPI";
        var jwtAudience = configuration["Jwt:Audience"] ?? "XyzEventsClient";

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false;
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
                ClockSkew = TimeSpan.Zero
            };
        });

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IApplicationSettingRepository, ApplicationSettingRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ISettingService, SettingService>();

        return services;
    }
}
