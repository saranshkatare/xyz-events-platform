using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using XyzEvents.Application.Services;
using XyzEvents.Application.Validators;

namespace XyzEvents.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateEventRequestValidator>();

        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IEmailNotificationService, EmailNotificationService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
