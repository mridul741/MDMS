using MDMS.Application.Interfaces;
using MDMS.Infrastructure.Data;
using MDMS.Infrastructure.Services;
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

        services.AddScoped<IEndUserReadService, EndUserReadService>();
        services.AddScoped<IZoneAdminReadService, ZoneAdminReadService>();
        services.AddScoped<IEnterpriseAdminReadService, EnterpriseAdminReadService>();

        return services;
    }
}
