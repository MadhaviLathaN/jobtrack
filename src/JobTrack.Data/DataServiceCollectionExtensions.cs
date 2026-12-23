using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobTrack.Data;

public static class DataServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="AppDbContext"/> on PostgreSQL with pgvector support.
    /// The connection string "Default" is read when the context is first created,
    /// so tests can supply it through configuration.
    /// </summary>
    public static IServiceCollection AddJobTrackData(this IServiceCollection services)
    {
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var connectionString = sp.GetRequiredService<IConfiguration>().GetConnectionString("Default")
                ?? throw new InvalidOperationException(
                    "Connection string 'Default' is missing. Set it with: dotnet user-secrets set \"ConnectionStrings:Default\" \"...\"");

            options.UseNpgsql(connectionString, npgsql => npgsql.UseVector());
        });

        return services;
    }
}
