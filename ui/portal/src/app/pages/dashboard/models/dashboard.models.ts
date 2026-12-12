/**
 * GET /api/dashboard. Dates are server local times ("2026-12-16T10:30:00"). A section is null when the user lacks View on
 * its screen: clients on Client Profile; orders, monthlyOrders, closure and recentOrders on Order Entry; sites on Sites.
 */
export interface DashboardSummary {
  generatedAt: string;
  clients: DashboardClients | null;
  orders: DashboardOrders | null;
  monthlyOrders: DashboardMonth[] | null;
  closure: DashboardClosure | null;
  sites: DashboardSites | null;
  recentOrders: DashboardRecentOrder[] | null;
}

/** Active clients, and clients whose initial date is in the current month. */
export interface DashboardClients {
  active: number;
  newThisMonth: number;
}

/** Orders entered this month, and in the same days of last month. */
export interface DashboardOrders {
  thisMonth: number;
  lastMonthToDate: number;
}

export interface DashboardMonth {
  year: number;
  month: number;
  count: number;
}

/** This month's orders by status, and the orders entered today. */
export interface DashboardClosure {
  entered: number;
  closed: number;
  open: number;
  cancelled: number;
  enteredToday: number;
}

export interface DashboardSites {
  total: number;
  countries: DashboardCountry[];
}

export interface DashboardCountry {
  code: string;
  name: string;
  sites: number;
}

export interface DashboardRecentOrder {
  orderNumber: number;
  siteName: string;
  city: string | null;
  state: string | null;
  clientName: string | null;
  enteredDate: string;
  statusCode: string;
  status: string;
}

/** GET /api/dashboard/activity: tickets entered per day (ranges up to 62 days) or per month. */
export interface DashboardActivity {
  from: string;
  to: string;
  granularity: 'day' | 'month';
  points: DashboardActivityPoint[];
}

export interface DashboardActivityPoint {
  period: string;
  labor: number;
  product: number;
}

/** A date range of the activity chart, both "yyyy-MM-dd" and inclusive. */
export interface DashboardRange {
  from: string;
  to: string;
}
