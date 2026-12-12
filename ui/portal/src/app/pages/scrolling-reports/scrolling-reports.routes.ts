import { Routes } from '@angular/router';
import { setupScreenMatcher } from '../setup/setup.routes';

/**
 * Scrolling Reports menu screens at /setup/scrolling-reports/{screen} (the setupRoute the menu API returns for them).
 * Listed before the setup routes so the generic setup-table matcher never sees them.
 */
export const SCROLLING_REPORTS_ROUTES: Routes = [
  {
    matcher: setupScreenMatcher('scrolling-reports/critical-shipments'),
    loadComponent: () => import('./critical-shipments/components/critical-shipments.component').then((m) => m.CriticalShipmentsComponent),
    data: { setupRoute: 'scrolling-reports/critical-shipments' },
    title: 'Critical Shipments',
  },
  {
    matcher: setupScreenMatcher('scrolling-reports/open-staging-tickets'),
    loadComponent: () => import('./open-staging-tickets/components/open-staging-tickets.component').then((m) => m.OpenStagingTicketsComponent),
    data: { setupRoute: 'scrolling-reports/open-staging-tickets' },
    title: 'Staging Tickets',
  },
  {
    matcher: setupScreenMatcher('scrolling-reports/pending-cabinet-assemblies'),
    loadComponent: () =>
      import('./pending-cabinet-assemblies/components/pending-cabinet-assemblies.component').then((m) => m.PendingCabinetAssembliesComponent),
    data: { setupRoute: 'scrolling-reports/pending-cabinet-assemblies' },
    title: 'Pending Cabinet Assemblies',
  },
  {
    matcher: setupScreenMatcher('scrolling-reports/released-product-tickets'),
    loadComponent: () =>
      import('./released-product-tickets/components/released-product-tickets.component').then((m) => m.ReleasedProductTicketsComponent),
    data: { setupRoute: 'scrolling-reports/released-product-tickets' },
    title: 'Released Product Tickets',
  },
];
