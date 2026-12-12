/**
 * Hand-built web screens of legacy menu items, keyed by the legacy menu_name (lower case).
 * Setup tables are linked automatically (the API returns their setupRoute); add other screens here
 * together with their route in app.routes.ts, for example: 'order entry': '/orders/new'.
 */
export const MENU_SCREENS: Readonly<Record<string, string>> = {
  warehouse: '/setup/warehouses',
  manufacturer: '/setup/manufacturers',
  'client inventory report': '/setup/automated-reports/client-inventory',
  'client receiving report': '/setup/automated-reports/client-receiving',
  clientsiteinfo: '/setup/client-site-lookups',
  'businessdata maintenance': '/setup/business-data',
  'client shipping methods': '/setup/client-shipping-markup',
  empphone: '/setup/employee-phone-numbers',
  'employee skill assignment': '/setup/employee-skill-assignment',
  emploginactivity: '/setup/employee-login-activity',
  'role master': '/setup/roles',
  'menu master': '/setup/menus',
  'operations master': '/setup/operations',
  'assign permission': '/setup/role-permissions',
  'role employee association': '/setup/role-employee-association',
  'employee role details': '/setup/employee-role-details',
  vendor: '/setup/vendors',
  employee: '/setup/employees',
  empsalescommission: '/setup/employee-sales-quota',
  'labor codes': '/setup/labor-codes',
  'product maintain': '/setup/products',
  sites: '/setup/sites',
  trucks: '/setup/trucks',
  'technician area assignment': '/setup/zip-code-assignment',
  empshifttemplate: '/setup/shift-templates',
  utilsalescommission: '/setup/utilities/sales-commission',
  changepassword: '/setup/utilities/change-password',
  utilexportinvoices: '/setup/utilities/export-invoices',
  updatelaborcomments: '/setup/utilities/labor-comments',
  payrollexport: '/setup/utilities/payroll-export',
  shipmenttracking: '/setup/utilities/shipment-tracking',
  siteutility: '/setup/utilities/site-utility',
};
