using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;

namespace Benday.EfCore.Registration;

/// <summary>
/// SQL Server-specific conveniences layered on top of the provider-agnostic
/// <see cref="EfCoreRegistrationHelper{TDbContext}"/>.
/// </summary>
public static class SqlServerRegistrationExtensions
{
    /// <summary>
    /// Configure the DbContext to use SQL Server with the supplied connection
    /// string. Sugar over <see cref="EfCoreRegistrationHelper{TDbContext}.ConfigureDbContext"/>.
    /// </summary>
    /// <param name="helper">The registration helper.</param>
    /// <param name="connectionString">The SQL Server connection string.</param>
    /// <param name="sqlServerOptions">
    /// Optional SQL Server provider configuration, e.g. <c>o => o.UseCompatibilityLevel(150)</c>.
    /// EF Core 11 assumes compatibility level 160 (SQL Server 2022) by default, so databases on
    /// SQL Server 2019 or with a lower compatibility level need to set it here.
    /// </param>
    public static EfCoreRegistrationHelper<TDbContext> UseConnectionString<TDbContext>(
        this EfCoreRegistrationHelper<TDbContext> helper,
        string connectionString,
        Action<SqlServerDbContextOptionsBuilder>? sqlServerOptions = null)
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(helper);
        return helper.ConfigureDbContext(
            options => options.UseSqlServer(connectionString, sqlServerOptions));
    }

    /// <summary>
    /// Configure the DbContext to use SQL Server with a named connection string
    /// from configuration. Sugar over <see cref="UseConnectionString{TDbContext}(EfCoreRegistrationHelper{TDbContext}, string, Action{SqlServerDbContextOptionsBuilder})"/>.
    /// </summary>
    /// <param name="helper">The registration helper.</param>
    /// <param name="configuration">The configuration to read the connection string from.</param>
    /// <param name="connectionStringName">
    /// The name of the connection string in the ConnectionStrings section. Defaults to "default".
    /// </param>
    /// <param name="sqlServerOptions">
    /// Optional SQL Server provider configuration, e.g. <c>o => o.UseCompatibilityLevel(150)</c>.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the connection string is not found or is empty/whitespace.
    /// </exception>
    public static EfCoreRegistrationHelper<TDbContext> UseConnectionString<TDbContext>(
        this EfCoreRegistrationHelper<TDbContext> helper,
        IConfiguration configuration,
        string connectionStringName = "default",
        Action<SqlServerDbContextOptionsBuilder>? sqlServerOptions = null)
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(helper);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString(connectionStringName);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{connectionStringName}' not found or is empty in configuration.");
        }

        return helper.UseConnectionString(connectionString, sqlServerOptions);
    }
}
