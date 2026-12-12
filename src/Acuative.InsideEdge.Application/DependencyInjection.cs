using Acuative.InsideEdge.Application.Common.Registration;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Menus;
using Acuative.InsideEdge.Application.Identity.Profile;
using Acuative.InsideEdge.Application.ScrollingReports;
using Acuative.InsideEdge.Application.Setup.Administration.Services;
using Acuative.InsideEdge.Application.Setup.Employees;
using Acuative.InsideEdge.Application.Setup.Employees.Services;
using Acuative.InsideEdge.Application.Setup.Geography;
using Acuative.InsideEdge.Application.Setup.Inventory;
using Acuative.InsideEdge.Application.Setup.Labor;
using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Acuative.InsideEdge.Application.Setup.Products;
using Acuative.InsideEdge.Application.Setup.Scheduling;
using Acuative.InsideEdge.Application.Setup.Security.Services;
using Acuative.InsideEdge.Application.Setup.Sites;
using Acuative.InsideEdge.Application.Setup.Sites.Services;
using Acuative.InsideEdge.Application.Setup.Vendors.Services;
using Acuative.InsideEdge.Application.Dashboard;
using Acuative.InsideEdge.Application.Invoicing;
using Acuative.InsideEdge.Application.Utilities;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Acuative.InsideEdge.Application;

public static class DependencyInjection
{
    private static readonly Lazy<bool> ValidationConfigured = new(ApplyValidationOptions);

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ConfigureValidation();

        services.TryAddSingleton(TimeProvider.System);

        services.AddEntityServices(typeof(DependencyInjection).Assembly);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<LegacyPasswordVerifier>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISetupMetadataService, SetupMetadataService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ISetupLookupService, SetupLookupService>();
        services.AddScoped<IClientSiteLookupService, ClientSiteLookupService>();
        services.AddScoped<IBusinessDataService, BusinessDataService>();
        services.AddScoped<IEmployeePhoneService, EmployeePhoneService>();
        services.AddScoped<IEmployeeSkillAssignmentService, EmployeeSkillAssignmentService>();
        services.AddScoped<IEmployeeLoginActivityService, EmployeeLoginActivityService>();
        services.AddScoped<IPermissionCacheInvalidator, PermissionCacheInvalidator>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IMenuMasterService, MenuMasterService>();
        services.AddScoped<IOperationMasterService, OperationMasterService>();
        services.AddScoped<IRolePermissionService, RolePermissionService>();
        services.AddScoped<IRoleEmployeeAssociationService, RoleEmployeeAssociationService>();
        services.AddScoped<IEmployeeRoleDetailsService, EmployeeRoleDetailsService>();
        services.AddScoped<IVendorEmployeeService, VendorEmployeeService>();
        services.AddScoped<IVendorContactService, VendorContactService>();

        // Each screen registers its own services in Setup/{Module}/{Screen}ScreenRegistration.cs.
        services.AddEmployeeScreen();
        services.AddEmployeeSalesQuotaScreen();
        services.AddLaborCodeScreen();
        services.AddProductScreen();
        services.AddSiteScreen();
        services.AddTruckScreen();
        services.AddZipCodeAssignmentScreen();
        services.AddShiftTemplateScreen();
        services.AddUtilitiesScreens();
        services.AddScrollingReportsScreens();
        services.AddDashboardScreen();
        services.AddInvoiceTaxScreen();

        return services;
    }

    /// <summary>
    /// Sets FluentValidation's global options once per process: messages from Common/Resources/ErrorMessages.resx, the
    /// setup form labels as {PropertyName}, and one message per field (each rule stops at its first failure).
    /// AddApplication calls it; code that creates validators without the container (tests) calls it first.
    /// </summary>
    public static void ConfigureValidation() => _ = ValidationConfigured.Value;

    private static bool ApplyValidationOptions()
    {
        var defaultDisplayName = ValidatorOptions.Global.DisplayNameResolver;

        ValidatorOptions.Global.LanguageManager = new ResourceLanguageManager();
        ValidatorOptions.Global.DisplayNameResolver = (type, member, expression) =>
            SetupLabels.ForRequestMember(type, member, expression) ?? defaultDisplayName(type, member, expression);
        ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;

        return true;
    }
}
