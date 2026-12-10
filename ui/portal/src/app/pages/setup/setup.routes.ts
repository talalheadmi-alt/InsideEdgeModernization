import { Type, inject } from '@angular/core';
import { RedirectCommand, ResolveFn, Route, Router, Routes, UrlMatchResult, UrlSegment } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { toApiProblem } from '../../core/http/api-problem';
import { ToastService } from '../../core/services/toast.service';
import { SetupApiService } from '../../core/setup/setup-api.service';
import { SetupTableSchema } from '../../core/setup/setup.models';

/** The API route of a /setup/{route...} URL, keeping its slashes ("automated-reports/code-off"); null for other URLs. */
function tableRouteOf(segments: UrlSegment[]): string | null {
  if (segments.length < 2 || segments[0].path !== 'setup') return null;
  return segments
    .slice(1)
    .map((segment) => segment.path)
    .join('/');
}

function tableMatch(segments: UrlSegment[], tableRoute: string): UrlMatchResult {
  return { consumed: segments, posParams: { route: new UrlSegment(tableRoute, {}) } };
}

/** Matches /setup/{route...} and keeps the slashes of the API route ("automated-reports/code-off"). */
export function setupTableMatcher(segments: UrlSegment[]): UrlMatchResult | null {
  const tableRoute = tableRouteOf(segments);
  return tableRoute === null ? null : tableMatch(segments, tableRoute);
}

/** Matches /setup/{tableRoute} only, in any letter case (like the API); the route parameter is always lower case. */
export function setupScreenMatcher(tableRoute: string): (segments: UrlSegment[]) => UrlMatchResult | null {
  const expected = tableRoute.toLowerCase();
  return (segments) => (tableRouteOf(segments)?.toLowerCase() === expected ? tableMatch(segments, expected) : null);
}

/** Loads the table schema; unknown tables and tables without access go back to the dashboard. */
export const setupSchemaResolver: ResolveFn<SetupTableSchema | RedirectCommand> = (route) => {
  const api = inject(SetupApiService);
  const router = inject(Router);
  const toasts = inject(ToastService);
  const tableRoute = route.paramMap.get('route') ?? '';

  return api.schema(tableRoute).pipe(
    catchError((error: unknown) => {
      const problem = toApiProblem(error);
      if (problem.status === 404) {
        toasts.error('This setup table does not exist.');
      } else if (problem.status === 403) {
        toasts.error("You don't have access to this table.");
      } else if (problem.status !== 401) {
        toasts.error('The table could not be opened. Try again.', { description: problem.traceId ? `Reference: ${problem.traceId}` : undefined });
      }
      return of(new RedirectCommand(router.parseUrl('/')));
    }),
  );
};

export const setupTitleResolver: ResolveFn<string> = (route) =>
  inject(SetupApiService)
    .schema(route.paramMap.get('route') ?? '')
    .pipe(
      map((schema) => schema.title),
      catchError(() => of('Setup')),
    );

/** Route of a table that has its own screen component (tables/{name}/{name}.component.ts). */
export function setupScreenRoute(tableRoute: string, loadComponent: () => Promise<Type<unknown>>): Route {
  return {
    matcher: setupScreenMatcher(tableRoute),
    loadComponent,
    data: { setupRoute: tableRoute.toLowerCase() },
    resolve: { schema: setupSchemaResolver },
    title: setupTitleResolver,
  };
}

/**
 * One screen per setup table (the tables of the API's SetupCatalog). Customize a table in its screen component.
 * A table added to the API later opens the shared list page until it gets a screen and a line here.
 */
export const SETUP_SCREEN_ROUTES: Routes = [
  setupScreenRoute('activity-types', () => import('./tables/activity-types/activity-types.component').then((m) => m.ActivityTypesComponent)),
  setupScreenRoute('app-resources', () => import('./tables/app-resources/app-resources.component').then((m) => m.AppResourcesComponent)),
  setupScreenRoute('appointment-types', () => import('./tables/appointment-types/appointment-types.component').then((m) => m.AppointmentTypesComponent)),
  setupScreenRoute('automated-reports/client-inventory-levels', () =>
    import('./tables/automated-reports-client-inventory-levels/automated-reports-client-inventory-levels.component').then((m) => m.AutomatedReportsClientInventoryLevelsComponent),
  ),
  setupScreenRoute('automated-reports/code-off', () =>
    import('./tables/automated-reports-code-off/automated-reports-code-off.component').then((m) => m.AutomatedReportsCodeOffComponent),
  ),
  setupScreenRoute('automated-reports/open-labor', () =>
    import('./tables/automated-reports-open-labor/automated-reports-open-labor.component').then((m) => m.AutomatedReportsOpenLaborComponent),
  ),
  setupScreenRoute('automated-reports/project-status', () =>
    import('./tables/automated-reports-project-status/automated-reports-project-status.component').then((m) => m.AutomatedReportsProjectStatusComponent),
  ),
  setupScreenRoute('automated-reports/shipped', () =>
    import('./tables/automated-reports-shipped/automated-reports-shipped.component').then((m) => m.AutomatedReportsShippedComponent),
  ),
  setupScreenRoute('billing-periods', () => import('./tables/billing-periods/billing-periods.component').then((m) => m.BillingPeriodsComponent)),
  setupScreenRoute('billing-terms', () => import('./tables/billing-terms/billing-terms.component').then((m) => m.BillingTermsComponent)),
  setupScreenRoute('bins', () => import('./tables/bins/bins.component').then((m) => m.BinsComponent)),
  setupScreenRoute('carrier-pic-codes', () => import('./tables/carrier-pic-codes/carrier-pic-codes.component').then((m) => m.CarrierPicCodesComponent)),
  setupScreenRoute('carriers', () => import('./tables/carriers/carriers.component').then((m) => m.CarriersComponent)),
  setupScreenRoute('circuit-interface-types', () => import('./tables/circuit-interface-types/circuit-interface-types.component').then((m) => m.CircuitInterfaceTypesComponent)),
  setupScreenRoute('circuit-signaling-types', () => import('./tables/circuit-signaling-types/circuit-signaling-types.component').then((m) => m.CircuitSignalingTypesComponent)),
  setupScreenRoute('client-account-types', () => import('./tables/client-account-types/client-account-types.component').then((m) => m.ClientAccountTypesComponent)),
  setupScreenRoute('client-billing-frequencies', () =>
    import('./tables/client-billing-frequencies/client-billing-frequencies.component').then((m) => m.ClientBillingFrequenciesComponent),
  ),
  setupScreenRoute('client-billing-types', () => import('./tables/client-billing-types/client-billing-types.component').then((m) => m.ClientBillingTypesComponent)),
  setupScreenRoute('client-business-types', () => import('./tables/client-business-types/client-business-types.component').then((m) => m.ClientBusinessTypesComponent)),
  setupScreenRoute('comment-types', () => import('./tables/comment-types/comment-types.component').then((m) => m.CommentTypesComponent)),
  setupScreenRoute('compensation-types', () => import('./tables/compensation-types/compensation-types.component').then((m) => m.CompensationTypesComponent)),
  setupScreenRoute('contact-types', () => import('./tables/contact-types/contact-types.component').then((m) => m.ContactTypesComponent)),
  setupScreenRoute('contract-approvals', () => import('./tables/contract-approvals/contract-approvals.component').then((m) => m.ContractApprovalsComponent)),
  setupScreenRoute('contract-coverages', () => import('./tables/contract-coverages/contract-coverages.component').then((m) => m.ContractCoveragesComponent)),
  setupScreenRoute('countries', () => import('./tables/countries/countries.component').then((m) => m.CountriesComponent)),
  setupScreenRoute('country-shipping-methods', () => import('./tables/country-shipping-methods/country-shipping-methods.component').then((m) => m.CountryShippingMethodsComponent)),
  setupScreenRoute('country-shipping-requirements', () =>
    import('./tables/country-shipping-requirements/country-shipping-requirements.component').then((m) => m.CountryShippingRequirementsComponent),
  ),
  setupScreenRoute('credit-card-types', () => import('./tables/credit-card-types/credit-card-types.component').then((m) => m.CreditCardTypesComponent)),
  setupScreenRoute('departments', () => import('./tables/departments/departments.component').then((m) => m.DepartmentsComponent)),
  setupScreenRoute('email-formats', () => import('./tables/email-formats/email-formats.component').then((m) => m.EmailFormatsComponent)),
  setupScreenRoute('employee-phone-types', () => import('./tables/employee-phone-types/employee-phone-types.component').then((m) => m.EmployeePhoneTypesComponent)),
  setupScreenRoute('employee-skills', () => import('./tables/employee-skills/employee-skills.component').then((m) => m.EmployeeSkillsComponent)),
  setupScreenRoute('employee-titles', () => import('./tables/employee-titles/employee-titles.component').then((m) => m.EmployeeTitlesComponent)),
  setupScreenRoute('employee-types', () => import('./tables/employee-types/employee-types.component').then((m) => m.EmployeeTypesComponent)),
  setupScreenRoute('equipment-mountings', () => import('./tables/equipment-mountings/equipment-mountings.component').then((m) => m.EquipmentMountingsComponent)),
  setupScreenRoute('holidays', () => import('./tables/holidays/holidays.component').then((m) => m.HolidaysComponent)),
  setupScreenRoute('inventory-tracking-codes', () => import('./tables/inventory-tracking-codes/inventory-tracking-codes.component').then((m) => m.InventoryTrackingCodesComponent)),
  setupScreenRoute('labor-classes', () => import('./tables/labor-classes/labor-classes.component').then((m) => m.LaborClassesComponent)),
  setupScreenRoute('labor-ticket-types', () => import('./tables/labor-ticket-types/labor-ticket-types.component').then((m) => m.LaborTicketTypesComponent)),
  setupScreenRoute('labor-types', () => import('./tables/labor-types/labor-types.component').then((m) => m.LaborTypesComponent)),
  setupScreenRoute('line-number-options', () => import('./tables/line-number-options/line-number-options.component').then((m) => m.LineNumberOptionsComponent)),
  setupScreenRoute('line-types', () => import('./tables/line-types/line-types.component').then((m) => m.LineTypesComponent)),
  setupScreenRoute('offices', () => import('./tables/offices/offices.component').then((m) => m.OfficesComponent)),
  setupScreenRoute('packages', () => import('./tables/packages/packages.component').then((m) => m.PackagesComponent)),
  setupScreenRoute('payroll-schedules', () => import('./tables/payroll-schedules/payroll-schedules.component').then((m) => m.PayrollSchedulesComponent)),
  setupScreenRoute('product-classes', () => import('./tables/product-classes/product-classes.component').then((m) => m.ProductClassesComponent)),
  setupScreenRoute('product-market-value-factors', () =>
    import('./tables/product-market-value-factors/product-market-value-factors.component').then((m) => m.ProductMarketValueFactorsComponent),
  ),
  setupScreenRoute('product-types', () => import('./tables/product-types/product-types.component').then((m) => m.ProductTypesComponent)),
  setupScreenRoute('reason-codes', () => import('./tables/reason-codes/reason-codes.component').then((m) => m.ReasonCodesComponent)),
  setupScreenRoute('service-types', () => import('./tables/service-types/service-types.component').then((m) => m.ServiceTypesComponent)),
  setupScreenRoute('severity-levels', () => import('./tables/severity-levels/severity-levels.component').then((m) => m.SeverityLevelsComponent)),
  setupScreenRoute('ship-to-locations', () => import('./tables/ship-to-locations/ship-to-locations.component').then((m) => m.ShipToLocationsComponent)),
  setupScreenRoute('ship-via', () => import('./tables/ship-via/ship-via.component').then((m) => m.ShipViaComponent)),
  setupScreenRoute('shipping-carriers', () => import('./tables/shipping-carriers/shipping-carriers.component').then((m) => m.ShippingCarriersComponent)),
  setupScreenRoute('shipping-methods', () => import('./tables/shipping-methods/shipping-methods.component').then((m) => m.ShippingMethodsComponent)),
  setupScreenRoute('states', () => import('./tables/states/states.component').then((m) => m.StatesComponent)),
  setupScreenRoute('status-codes', () => import('./tables/status-codes/status-codes.component').then((m) => m.StatusCodesComponent)),
  setupScreenRoute('stocking-codes', () => import('./tables/stocking-codes/stocking-codes.component').then((m) => m.StockingCodesComponent)),
  setupScreenRoute('unit-cost-adjustments', () => import('./tables/unit-cost-adjustments/unit-cost-adjustments.component').then((m) => m.UnitCostAdjustmentsComponent)),
  setupScreenRoute('vendor-types', () => import('./tables/vendor-types/vendor-types.component').then((m) => m.VendorTypesComponent)),
  setupScreenRoute('versions', () => import('./tables/versions/versions.component').then((m) => m.VersionsComponent)),
  setupScreenRoute('zones', () => import('./tables/zones/zones.component').then((m) => m.ZonesComponent)),
];

/**
 * Entities with their own component set (list, form dialog, API service), not the shared list page.
 * They come first so they win over the generic matcher. Permissions come from the legacy menu
 * (MenuPermissionService); the API enforces them as well.
 */
export const SETUP_DEDICATED_ROUTES: Routes = [
  {
    matcher: setupScreenMatcher('warehouses'),
    loadComponent: () => import('./warehouses/components/warehouses-list.component').then((m) => m.WarehousesListComponent),
    data: { setupRoute: 'warehouses' },
    title: 'Warehouses',
  },
  {
    matcher: setupScreenMatcher('warehouse-bins'),
    loadComponent: () => import('./warehouse-bins/components/warehouse-bins-list.component').then((m) => m.WarehouseBinsListComponent),
    data: { setupRoute: 'warehouse-bins' },
    title: 'Warehouse Bin Locations',
  },
  {
    matcher: setupScreenMatcher('manufacturers'),
    loadComponent: () => import('./manufacturers/components/manufacturers-list.component').then((m) => m.ManufacturersListComponent),
    data: { setupRoute: 'manufacturers' },
    title: 'Manufacturers',
  },
  {
    matcher: setupScreenMatcher('automated-reports/client-inventory'),
    loadComponent: () => import('./automated-reports/client-inventory/components/client-inventory-list.component').then((m) => m.ClientInventoryListComponent),
    data: { setupRoute: 'automated-reports/client-inventory' },
    title: 'Client Inventory Report',
  },
  {
    matcher: setupScreenMatcher('automated-reports/client-receiving'),
    loadComponent: () => import('./automated-reports/client-receiving/components/client-receiving-list.component').then((m) => m.ClientReceivingListComponent),
    data: { setupRoute: 'automated-reports/client-receiving' },
    title: 'Client Receiving Report',
  },
  {
    matcher: setupScreenMatcher('client-site-lookups'),
    loadComponent: () => import('./client-site-lookups/components/client-site-lookups-list.component').then((m) => m.ClientSiteLookupsListComponent),
    data: { setupRoute: 'client-site-lookups' },
    title: 'Client Site Lookups',
  },
  {
    matcher: setupScreenMatcher('business-data'),
    loadComponent: () => import('./business-data/components/business-data-list.component').then((m) => m.BusinessDataListComponent),
    data: { setupRoute: 'business-data' },
    title: 'Business Data Maintenance',
  },
  {
    matcher: setupScreenMatcher('client-shipping-markup'),
    loadComponent: () => import('./client-shipping-markup/components/client-shipping-markup-list.component').then((m) => m.ClientShippingMarkupListComponent),
    data: { setupRoute: 'client-shipping-markup' },
    title: 'Client Shipping Markup',
  },
  {
    matcher: setupScreenMatcher('employee-phone-numbers'),
    loadComponent: () => import('./employee-phone-numbers/components/employee-phone-numbers-list.component').then((m) => m.EmployeePhoneNumbersListComponent),
    data: { setupRoute: 'employee-phone-numbers' },
    title: 'Employee Phone Numbers',
  },
  {
    matcher: setupScreenMatcher('employee-skill-assignment'),
    loadComponent: () => import('./employee-skill-assignment/components/employee-skill-assignment-list.component').then((m) => m.EmployeeSkillAssignmentListComponent),
    data: { setupRoute: 'employee-skill-assignment' },
    title: 'Assign Skill Codes',
  },
  {
    matcher: setupScreenMatcher('employee-login-activity'),
    loadComponent: () => import('./employee-login-activity/components/employee-login-activity-list.component').then((m) => m.EmployeeLoginActivityListComponent),
    data: { setupRoute: 'employee-login-activity' },
    title: 'Employee Login Activity',
  },
  {
    matcher: setupScreenMatcher('roles'),
    loadComponent: () => import('./roles/components/roles-list.component').then((m) => m.RolesListComponent),
    data: { setupRoute: 'roles' },
    title: 'Role Master',
  },
  {
    matcher: setupScreenMatcher('menus'),
    loadComponent: () => import('./menus/components/menus-list.component').then((m) => m.MenusListComponent),
    data: { setupRoute: 'menus' },
    title: 'Menu Master',
  },
  {
    matcher: setupScreenMatcher('operations'),
    loadComponent: () => import('./operations/components/operations-list.component').then((m) => m.OperationsListComponent),
    data: { setupRoute: 'operations' },
    title: 'Operations Master',
  },
  {
    matcher: setupScreenMatcher('role-permissions'),
    loadComponent: () => import('./role-permissions/components/role-permissions.component').then((m) => m.RolePermissionsComponent),
    data: { setupRoute: 'role-permissions' },
    title: 'Role Permissions',
  },
  {
    matcher: setupScreenMatcher('role-employee-association'),
    loadComponent: () => import('./role-employee-association/components/role-employee-association.component').then((m) => m.RoleEmployeeAssociationComponent),
    data: { setupRoute: 'role-employee-association' },
    title: 'Employee Role Association',
  },
  {
    matcher: setupScreenMatcher('employee-role-details'),
    loadComponent: () => import('./employee-role-details/components/employee-role-details.component').then((m) => m.EmployeeRoleDetailsComponent),
    data: { setupRoute: 'employee-role-details' },
    title: 'Employee Role Details',
  },
  {
    matcher: setupScreenMatcher('vendors'),
    loadComponent: () => import('./vendors/components/vendors-list.component').then((m) => m.VendorsListComponent),
    data: { setupRoute: 'vendors' },
    title: 'Vendors',
  },
  {
    matcher: setupScreenMatcher('employees'),
    loadComponent: () => import('./employees/components/employees-list.component').then((m) => m.EmployeesListComponent),
    data: { setupRoute: 'employees' },
    title: 'Employees',
  },
  {
    matcher: setupScreenMatcher('employee-sales-quota'),
    loadComponent: () => import('./employee-sales-quota/components/employee-sales-quota-list.component').then((m) => m.EmployeeSalesQuotaListComponent),
    data: { setupRoute: 'employee-sales-quota' },
    title: 'Employee Sales Quota',
  },
  {
    matcher: setupScreenMatcher('labor-codes'),
    loadComponent: () => import('./labor-codes/components/labor-codes-list.component').then((m) => m.LaborCodesListComponent),
    data: { setupRoute: 'labor-codes' },
    title: 'Labor Codes',
  },
  {
    matcher: setupScreenMatcher('products'),
    loadComponent: () => import('./products/components/products-list.component').then((m) => m.ProductsListComponent),
    data: { setupRoute: 'products' },
    title: 'Products',
  },
  {
    matcher: setupScreenMatcher('sites'),
    loadComponent: () => import('./sites/components/sites-list.component').then((m) => m.SitesListComponent),
    data: { setupRoute: 'sites' },
    title: 'Sites',
  },
  {
    matcher: setupScreenMatcher('trucks'),
    loadComponent: () => import('./trucks/components/trucks-list.component').then((m) => m.TrucksListComponent),
    data: { setupRoute: 'trucks' },
    title: 'Trucks',
  },
  {
    matcher: setupScreenMatcher('zip-code-assignment'),
    loadComponent: () => import('./zip-code-assignment/components/zip-code-assignment-list.component').then((m) => m.ZipCodeAssignmentListComponent),
    data: { setupRoute: 'zip-code-assignment' },
    title: 'Zip Code Assignment',
  },
  {
    matcher: setupScreenMatcher('shift-templates'),
    loadComponent: () => import('./shift-templates/components/shift-templates-list.component').then((m) => m.ShiftTemplatesListComponent),
    data: { setupRoute: 'shift-templates' },
    title: 'Shift Template',
  },
];

export const SETUP_ROUTES: Routes = [
  ...SETUP_DEDICATED_ROUTES,
  ...SETUP_SCREEN_ROUTES,
  // Any other table: the shared list page.
  {
    matcher: setupTableMatcher,
    loadComponent: () => import('./setup-table/setup-table.component').then((m) => m.SetupTableComponent),
    resolve: { schema: setupSchemaResolver },
    title: setupTitleResolver,
  },
];
