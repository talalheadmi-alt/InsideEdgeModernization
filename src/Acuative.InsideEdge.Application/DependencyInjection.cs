using Acuative.InsideEdge.Application.Common.Registration;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Application.Identity.Menus;
using Acuative.InsideEdge.Application.Identity.Profile;
using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Acuative.InsideEdge.Application.Setup.Registration;
using Acuative.InsideEdge.Application.ScrollingReports.Registration;
using Acuative.InsideEdge.Application.Utilities.Registration;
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
        services.AddScoped<Setup.Services.IClientSiteLookupService, Setup.Services.Setup.ClientSiteLookupService>();
        services.AddScoped<Setup.Services.IBusinessDataService, Setup.Services.Setup.BusinessDataService>();
        services.AddScoped<Setup.Services.IEmployeePhoneService, Setup.Services.Setup.EmployeePhoneService>();
        services.AddScoped<Setup.Services.IEmployeeSkillAssignmentService, Setup.Services.Setup.EmployeeSkillAssignmentService>();
        services.AddScoped<Setup.Services.IEmployeeLoginActivityService, Setup.Services.Setup.EmployeeLoginActivityService>();
        services.AddScoped<IPermissionCacheInvalidator, PermissionCacheInvalidator>();
        services.AddScoped<Setup.Services.IRoleService, Setup.Services.Setup.RoleService>();
        services.AddScoped<Setup.Services.IMenuMasterService, Setup.Services.Setup.MenuMasterService>();
        services.AddScoped<Setup.Services.IOperationMasterService, Setup.Services.Setup.OperationMasterService>();
        services.AddScoped<Setup.Services.IRolePermissionService, Setup.Services.Setup.RolePermissionService>();
        services.AddScoped<Setup.Services.IRoleEmployeeAssociationService, Setup.Services.Setup.RoleEmployeeAssociationService>();
        services.AddScoped<Setup.Services.IEmployeeRoleDetailsService, Setup.Services.Setup.EmployeeRoleDetailsService>();
        services.AddScoped<Setup.Services.IVendorEmployeeService, Setup.Services.Setup.VendorEmployeeService>();
        services.AddScoped<Setup.Services.IVendorContactService, Setup.Services.Setup.VendorContactService>();

        // Each screen registers its own services in Setup/Registration/{Screen}ScreenRegistration.cs.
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
