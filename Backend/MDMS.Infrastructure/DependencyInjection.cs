using MDMS.Application.Interfaces;
using MDMS.Application.Settings;
using MDMS.Infrastructure.Data;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Messaging;
using MDMS.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. Set it via User Secrets or environment variables.");

        services.AddDbContext<MdmsDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddDataProtection();

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<MdmsDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<RabbitMqSettings>(configuration.GetSection(RabbitMqSettings.SectionName));
        services.Configure<RazorpaySettings>(configuration.GetSection(RazorpaySettings.SectionName));
        services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
        services.AddHttpContextAccessor();
        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ICrudWriteService, CrudWriteService>();
        services.AddScoped<IOperationsService, OperationsService>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IMockPaymentService, MockPaymentService>();
        services.AddScoped<IRazorpayPaymentService, RazorpayPaymentService>();
        services.AddScoped<IBulkCommandService, BulkCommandService>();
        services.AddScoped<IEndUserReadService, EndUserReadService>();
        services.AddScoped<IZoneAdminReadService, ZoneAdminReadService>();
        services.AddScoped<IEnterpriseAdminReadService, EnterpriseAdminReadService>();

        return services;
    }
}
