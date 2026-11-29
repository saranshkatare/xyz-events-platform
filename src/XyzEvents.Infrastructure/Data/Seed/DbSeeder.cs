using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Infrastructure.Data;
using XyzEvents.Infrastructure.Identity;

namespace XyzEvents.Infrastructure.Data.Seed;

public static class DbSeeder
{
    public static async Task SeedDatabaseAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppIdentityRole>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        try
        {
            // Seed Roles
            var roles = new[] { UserRole.SuperAdmin.ToString(), UserRole.EventOrganiser.ToString(), UserRole.Participant.ToString() };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new AppIdentityRole(role));
                    logger.LogInformation("Seeded role: {Role}", role);
                }
            }

            // Seed SuperAdmin
            var adminEmail = configuration["SuperAdmin:Email"] ?? "admin@xyzevents.com";
            var adminPassword = configuration["SuperAdmin:Password"] ?? "Admin@XYZ2026!";
            var adminName = configuration["SuperAdmin:FullName"] ?? "System SuperAdmin";

            var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
            if (existingAdmin == null)
            {
                var adminUser = new AppIdentityUser
                {
                    Id = Guid.NewGuid(),
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = adminName,
                    IsActive = true,
                    EmailConfirmed = true,
                    CreatedAtUtc = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(adminUser, adminPassword);
                if (createResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, UserRole.SuperAdmin.ToString());
                    logger.LogInformation("Seeded default SuperAdmin account: {Email}", adminEmail);
                }
                else
                {
                    logger.LogWarning("Failed to seed SuperAdmin account: {Errors}", string.Join(", ", createResult.Errors.Select(e => e.Description)));
                }
            }

            // Seed sample Organiser account for testing
            var organiserEmail = "organiser@xyzevents.com";
            var existingOrganiser = await userManager.FindByEmailAsync(organiserEmail);
            AppIdentityUser organiserUser;
            if (existingOrganiser == null)
            {
                organiserUser = new AppIdentityUser
                {
                    Id = Guid.NewGuid(),
                    UserName = organiserEmail,
                    Email = organiserEmail,
                    FullName = "Event Lead Organiser",
                    IsActive = true,
                    EmailConfirmed = true,
                    CreatedAtUtc = DateTime.UtcNow
                };
                await userManager.CreateAsync(organiserUser, "Organiser@XYZ2026!");
                await userManager.AddToRoleAsync(organiserUser, UserRole.EventOrganiser.ToString());
                logger.LogInformation("Seeded demo EventOrganiser account: {Email}", organiserEmail);
            }
            else
            {
                organiserUser = existingOrganiser;
            }

            // Seed sample Participant account
            var participantEmail = "participant@xyzevents.com";
            var existingParticipant = await userManager.FindByEmailAsync(participantEmail);
            if (existingParticipant == null)
            {
                var participantUser = new AppIdentityUser
                {
                    Id = Guid.NewGuid(),
                    UserName = participantEmail,
                    Email = participantEmail,
                    FullName = "Sample Participant",
                    IsActive = true,
                    EmailConfirmed = true,
                    CreatedAtUtc = DateTime.UtcNow
                };
                await userManager.CreateAsync(participantUser, "Participant@XYZ2026!");
                await userManager.AddToRoleAsync(participantUser, UserRole.Participant.ToString());
                logger.LogInformation("Seeded demo Participant account: {Email}", participantEmail);
            }

            // Seed ApplicationSettings
            if (!await context.ApplicationSettings.AnyAsync())
            {
                var defaultSettings = new List<ApplicationSetting>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Key = "System:MaxCapacityLimit",
                        Value = "5000",
                        Description = "Maximum allowed capacity per individual event venue",
                        CreatedAtUtc = DateTime.UtcNow
                    },
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Key = "System:WaitlistLimitPercentage",
                        Value = "50",
                        Description = "Maximum waitlist slots as a percentage of total event capacity",
                        CreatedAtUtc = DateTime.UtcNow
                    },
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Key = "System:NotificationSenderEmail",
                        Value = "notifications@xyzevents.com",
                        Description = "Default sender address for transactional event notices",
                        CreatedAtUtc = DateTime.UtcNow
                    }
                };

                await context.ApplicationSettings.AddRangeAsync(defaultSettings);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded default application settings.");
            }

            // Seed Sample Real Events if none exist
            if (!await context.Events.AnyAsync())
            {
                var now = DateTime.UtcNow;
                var sampleEvents = new List<Event>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Title = "Wipro Cloud & AI Architecture Summit 2026",
                        Description = "Deep dive into enterprise microservices, event-driven systems, and cloud-native solutions with .NET 8 and Azure.",
                        Category = EventCategory.TechnicalConference,
                        LocationOrMeetingLink = "Auditorium A, Electronic City Campus, Bengaluru",
                        StartDateUtc = now.AddDays(7),
                        EndDateUtc = now.AddDays(8),
                        Capacity = 150,
                        Status = EventStatus.Published,
                        OrganiserId = organiserUser.Id,
                        CreatedAtUtc = now
                    },
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Title = "Hands-On Advanced Microservices Workshop",
                        Description = "Intensive architecture lab covering distributed transactions, saga patterns, and resilient messaging queues.",
                        Category = EventCategory.Workshop,
                        LocationOrMeetingLink = "Lab 4, Innovation Tower, Pune",
                        StartDateUtc = now.AddDays(14),
                        EndDateUtc = now.AddDays(14).AddHours(6),
                        Capacity = 25,
                        Status = EventStatus.Published,
                        OrganiserId = organiserUser.Id,
                        CreatedAtUtc = now
                    },
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Title = "Global Tech Innovation Hackathon",
                        Description = "48-hour competitive engineering hackathon solving real-world enterprise sustainability and workflow automation challenges.",
                        Category = EventCategory.Hackathon,
                        LocationOrMeetingLink = "Innovation Wing, Hyderabad Campus",
                        StartDateUtc = now.AddDays(21),
                        EndDateUtc = now.AddDays(23),
                        Capacity = 200,
                        Status = EventStatus.Draft,
                        OrganiserId = organiserUser.Id,
                        CreatedAtUtc = now
                    }
                };

                await context.Events.AddRangeAsync(sampleEvents);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded initial sample events.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during database seeding.");
            throw;
        }
    }
}
