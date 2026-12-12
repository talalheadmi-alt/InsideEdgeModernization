import { Routes } from '@angular/router';
import { setupScreenMatcher } from '../setup/setup.routes';

/**
 * Utilities menu screens at /setup/utilities/{screen} (the setupRoute the menu API returns for them). Listed before
 * the setup routes so the generic setup-table matcher never sees them. Dispatch Scheduling Utility has no web screen.
 */
export const UTILITIES_ROUTES: Routes = [
  {
    matcher: setupScreenMatcher('utilities/sales-commission'),
    loadComponent: () => import('./sales-commission/components/sales-commission.component').then((m) => m.SalesCommissionComponent),
    data: { setupRoute: 'utilities/sales-commission' },
    title: 'Calculate Sales Commission',
  },
  {
    matcher: setupScreenMatcher('utilities/change-password'),
    loadComponent: () => import('./change-password/components/change-password-utility.component').then((m) => m.ChangePasswordUtilityComponent),
    data: { setupRoute: 'utilities/change-password' },
    title: 'Change Password',
  },
  {
    matcher: setupScreenMatcher('utilities/export-invoices'),
    loadComponent: () => import('./export-invoices/components/export-invoices.component').then((m) => m.ExportInvoicesComponent),
    data: { setupRoute: 'utilities/export-invoices' },
    title: 'Export Invoices',
  },
  {
    matcher: setupScreenMatcher('utilities/labor-comments'),
    loadComponent: () => import('./labor-comments/components/labor-comments.component').then((m) => m.LaborCommentsComponent),
    data: { setupRoute: 'utilities/labor-comments' },
    title: 'Mass Update Labor Comments',
  },
  {
    matcher: setupScreenMatcher('utilities/payroll-export'),
    loadComponent: () => import('./payroll-export/components/payroll-export.component').then((m) => m.PayrollExportComponent),
    data: { setupRoute: 'utilities/payroll-export' },
    title: 'Payroll Export',
  },
  {
    matcher: setupScreenMatcher('utilities/shipment-tracking'),
    loadComponent: () => import('./shipment-tracking/components/shipment-tracking.component').then((m) => m.ShipmentTrackingComponent),
    data: { setupRoute: 'utilities/shipment-tracking' },
    title: 'Shipment Tracking',
  },
  {
    matcher: setupScreenMatcher('utilities/site-utility'),
    loadComponent: () => import('./site-utility/components/site-utility.component').then((m) => m.SiteUtilityComponent),
    data: { setupRoute: 'utilities/site-utility' },
    title: 'Site Utility',
  },
];
