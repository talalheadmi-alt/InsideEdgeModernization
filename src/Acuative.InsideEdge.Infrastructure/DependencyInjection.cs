using Acuative.InsideEdge.Application.Common.Registration;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Interfaces.Identity;
using Acuative.InsideEdge.Application.Interfaces.Notifications;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Persistence;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Acuative.InsideEdge.Application.Setup.Security.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Persistence;
using Acuative.InsideEdge.Application.Setup.Sites.Persistence;
using Acuative.InsideEdge.Application.Setup.Vendors.Persistence;
using Acuative.InsideEdge.Caching;
using Acuative.InsideEdge.Infrastructure.BusinessData;
using Acuative.InsideEdge.Infrastructure.Identity;
using Acuative.InsideEdge.Infrastructure.Notifications;
using Acuative.InsideEdge.Infrastructure.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Dapper;
using Acuative.InsideEdge.Infrastructure.Persistence.Interceptors;
using Acuative.InsideEdge.Infrastructure.Persistence.Metadata;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;
using Acuative.InsideEdge.Infrastructure.Persistence.Dashboard;
using Acuative.InsideEdge.Infrastructure.Persistence.Invoicing;
using Acuative.InsideEdge.Infrastructure.Persistence.ScrollingReports;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.AutomatedReports.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Repositories;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Geography;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Labor;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Scheduling;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Security.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Shipping.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Sites.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Queries;
using Acuative.InsideEdge.Infrastructure.Persistence.Utilities;
using Acuative.InsideEdge.Integrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "DefaultConnection";

    private static readonly TimeSpan DatabaseHealthTimeout = TimeSpan.FromSeconds(15);

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        AddPersistence(services);
        AddIdentity(services);

        services.AddInsideEdgeCaching(configuration);

        services.AddOptions<SmtpOptions>().BindConfiguration(SmtpOptions.SectionName).ValidateDataAnnotations();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        services.AddOptions<BusinessDataOptions>().BindConfiguration(BusinessDataOptions.SectionName);
        services.AddSingleton<IBusinessDataStore, XmlBusinessDataStore>();

        services.AddIntegrations();

        return services;
    }

    private static void AddPersistence(IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate<IConfiguration>(
                (_, configuration) => !string.IsNullOrWhiteSpace(configuration.GetConnectionString(ConnectionStringName)),
                $"ConnectionStrings:{ConnectionStringName} is not configured.")
            .ValidateOnStart();

        services.TryAddScoped<ICurrentUser, SystemCurrentUser>();
        services.AddScoped<AuditInterceptor>();

        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            var database = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException($"ConnectionStrings:{ConnectionStringName} is not configured.");
            }

            options.UseSqlServer(connectionString, sql =>
            {
                sql.CommandTimeout(database.CommandTimeoutSeconds);
                sql.UseCompatibilityLevel(database.CompatibilityLevel);
                sql.ExecutionStrategy(dependencies => new TransactionAwareRetryingExecutionStrategy(dependencies, database.MaxRetryCount));
                sql.MigrationsHistoryTable("__EFMigrationsHistory", AppDbContext.AuthSchema);
            });
            options.AddInterceptors(provider.GetRequiredService<AuditInterceptor>());
        });

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>(
            "database",
            customTestQuery: static async (context, ct) =>
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(DatabaseHealthTimeout);
                return await context.Database.CanConnectAsync(timeout.Token);
            });

        services.AddSingleton<IDistributedLock, SqlDistributedLock>();
        services.AddScoped<IDapperContext, DapperContext>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped(typeof(IReadRepository<>), typeof(DapperReadRepository<>));
        services.AddOverrides(typeof(DependencyInjection).Assembly, typeof(GenericRepository<>), typeof(IGenericRepository<>));
        services.AddOverrides(typeof(DependencyInjection).Assembly, typeof(DapperReadRepository<>), typeof(IReadRepository<>));
        services.AddScoped<IEmployeeAccountRepository, EmployeeAccountRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<ISetupSchemaProvider, SetupSchemaProvider>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<IProfileRepository, ProfileRepository>();
        services.AddScoped<ILookupReader, LookupReader>();
        services.AddScoped<IWarehouseQueries, WarehouseQueries>();
        services.AddScoped<IAutomatedReportQueries, AutomatedReportQueries>();
        services.AddScoped<ICcShipMethodQueries, CcShipMethodQueries>();
        services.AddScoped<IClientSiteLookupQueries, ClientSiteLookupQueries>();
        services.AddScoped<IEmployeeSearchQueries, EmployeeSearchQueries>();
        services.AddScoped<IEmployeePhoneQueries, EmployeePhoneQueries>();
        services.AddScoped<IEmployeePhoneRepository, EmployeePhoneRepository>();
        services.AddScoped<IEmployeeSkillQueries, EmployeeSkillQueries>();
        services.AddScoped<ILoginActivityQueries, LoginActivityQueries>();
        services.AddScoped<ILoginActivityStore, LoginActivityQueries>();
        services.AddScoped<SecurityQueries>();
        services.AddScoped<ISecurityQueries>(provider => provider.GetRequiredService<SecurityQueries>());
        services.AddScoped<ISecurityStore>(provider => provider.GetRequiredService<SecurityQueries>());
        services.AddScoped<VendorQueries>();
        services.AddScoped<IVendorQueries>(provider => provider.GetRequiredService<VendorQueries>());
        services.AddScoped<IVendorStore>(provider => provider.GetRequiredService<VendorQueries>());

        // Each screen registers its own queries and stores in Persistence/Setup/{Module}/{Screen}PersistenceRegistration.cs.
        services.AddEmployeePersistence();
        services.AddEmployeeSalesQuotaPersistence();
        services.AddLaborCodePersistence();
        services.AddProductPersistence();
        services.AddSitePersistence();
        services.AddTruckPersistence();
        services.AddZipCodeAssignmentPersistence();
        services.AddShiftTemplatePersistence();
        services.AddUtilitiesPersistence();
        services.AddScrollingReportsPersistence();
        services.AddDashboardPersistence();
        services.AddInvoicingPersistence();
    }

    private static void AddIdentity(IServiceCollection services)
    {
        services.AddOptions<LoginOptions>()
            .BindConfiguration(LoginOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(o => o.ChangedPasswordLifetime.IsValid && o.TemporaryPasswordLifetime.IsValid,
                "Password lifetimes need a date part of yy, mm, ww, dd, hh or mi and a positive value.");

        services.AddOptions<LegacyPasswordOptions>().BindConfiguration(LegacyPasswordOptions.SectionName).ValidateDataAnnotations();
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName).ValidateDataAnnotations();
        services.AddOptions<ActiveDirectoryOptions>().BindConfiguration(ActiveDirectoryOptions.SectionName).ValidateDataAnnotations();

        services.AddSingleton<IPasswordCipher, DesPasswordCipher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordGenerator, RandomPasswordGenerator>();
        services.AddScoped<IActiveDirectoryAuthenticator, ActiveDirectoryAuthenticator>();
    }
}
