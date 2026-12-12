import { DOCUMENT } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable, Subject, catchError, filter, fromEvent, interval, map, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../core/http/api-problem';
import { AlertComponent } from '../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';
import { parseLocalDateTime } from '../../../shared/utils/format';
import { EcommerceMetricsComponent } from '../components/ecommerce/metrics/ecommerce-metrics.component';
import { MonthlySalesChartComponent } from '../components/ecommerce/monthly-sales-chart/monthly-sales-chart.component';
import { MonthlyTargetComponent } from '../components/ecommerce/monthly-target/monthly-target.component';
import { StatisticsChartComponent } from '../components/ecommerce/statistics-chart/statistics-chart.component';
import { DemographicCardComponent } from '../components/ecommerce/demographic-card/demographic-card.component';
import { RecentOrdersComponent } from '../components/ecommerce/recent-orders/recent-orders.component';
import { DashboardActivity, DashboardRange, DashboardSummary } from '../models/dashboard.models';
import { DashboardApiService } from '../services/dashboard-api.service';

/** How often the dashboard reloads itself while the browser tab is visible (the server caches 30 seconds too). */
export const DASHBOARD_REFRESH_MS = 30_000;

/**
 * The home dashboard: live counts from the legacy tables (GET /api/dashboard and /api/dashboard/activity). It reloads
 * every 30 seconds while the tab is visible and at once when the tab becomes visible again; a section whose figures did
 * not change keeps its object, so its chart does not redraw. Without View on the "Dashboard" menu the API answers 403
 * and the page says so instead; each card also needs View on its own screen (Client Profile, Order Entry, Sites) and is
 * left out when the API leaves its section out.
 */
@Component({
  selector: 'app-ecommerce',
  imports: [
    AlertComponent,
    ButtonComponent,
    EcommerceMetricsComponent,
    MonthlySalesChartComponent,
    MonthlyTargetComponent,
    StatisticsChartComponent,
    DemographicCardComponent,
    RecentOrdersComponent,
  ],
  templateUrl: './ecommerce.component.html',
})
export class EcommerceComponent {
  private readonly api = inject(DashboardApiService);
  private readonly document = inject(DOCUMENT);

  readonly summary = signal<DashboardSummary | null>(null);
  readonly activity = signal<DashboardActivity | null>(null);
  readonly forbidden = signal(false);
  readonly error = signal<string | null>(null);
  readonly updatedAt = computed(() => {
    const at = parseLocalDateTime(this.summary()?.generatedAt);
    return at ? at.toLocaleTimeString() : null;
  });

  // A section shows while loading and afterwards only if the API sent it (null: no View on its screen).
  readonly showClients = computed(() => this.summary()?.clients !== null);
  readonly showOrders = computed(() => this.summary()?.orders !== null);
  readonly showSites = computed(() => this.summary()?.sites !== null);
  /** The ticket activity chart also needs View on Order Entry; a 403 of its own hides just the chart. */
  readonly activityDenied = signal(false);
  readonly showActivity = computed(() => this.showOrders() && !this.activityDenied());
  readonly nothingToShow = computed(() => !this.showClients() && !this.showOrders() && !this.showSites());

  private range: DashboardRange | null = null;
  private lastLoad = 0;
  private readonly summaryLoads = new Subject<boolean>();
  private readonly activityLoads = new Subject<boolean>();

  constructor() {
    // switchMap: a newer load (or a new date range) cancels the one still running.
    this.summaryLoads
      .pipe(
        switchMap((automatic) =>
          this.guard(this.api.summary(automatic), () => this.forbidden.set(true)).pipe(map((next) => ({ next, automatic }))),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(({ next, automatic }) => {
        this.error.set(null);
        this.summary.set(keepUnchanged(this.summary(), next));
        // The activity chart follows the summary, and only for users who may see orders.
        if (next.orders !== null && !this.activityDenied()) this.activityLoads.next(automatic);
      });

    this.activityLoads
      .pipe(
        switchMap((automatic) => this.guard(this.api.activity(this.range, automatic), () => this.activityDenied.set(true))),
        takeUntilDestroyed(),
      )
      .subscribe((next) => {
        if (JSON.stringify(next) !== JSON.stringify(this.activity())) this.activity.set(next);
      });

    interval(DASHBOARD_REFRESH_MS)
      .pipe(
        filter(() => this.visible()),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.load(true));

    // Back on the tab after a while: catch up at once instead of waiting for the next tick.
    fromEvent(this.document, 'visibilitychange')
      .pipe(
        filter(() => this.visible() && Date.now() - this.lastLoad > DASHBOARD_REFRESH_MS / 2),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.load(true));

    this.load(false);
  }

  /** The Refresh button and the card menus. */
  refresh(): void {
    this.load(false);
  }

  /** A range picked in the activity chart. */
  changeRange(range: DashboardRange): void {
    this.range = range;
    this.activityLoads.next(false);
  }

  private load(automatic: boolean): void {
    if (this.forbidden()) return;
    this.lastLoad = Date.now();
    this.summaryLoads.next(automatic);
  }

  private visible(): boolean {
    return this.document.visibilityState === 'visible';
  }

  /** A failed load keeps the figures already shown; a 403 runs <paramref name="forbidden"/>. */
  private guard<T>(request: Observable<T>, forbidden: () => void): Observable<T> {
    return request.pipe(
      catchError((error: unknown) => {
        const problem = toApiProblem(error);
        if (problem.status === 403) {
          forbidden();
        } else {
          this.error.set(problemMessage(problem, 'The dashboard could not be refreshed.'));
        }
        return EMPTY;
      }),
    );
  }
}

/** The new summary, with every section that did not change taken from the previous one (same object: no redraw). */
function keepUnchanged(previous: DashboardSummary | null, next: DashboardSummary): DashboardSummary {
  if (!previous) return next;
  const merged = { ...next } as Record<string, unknown>;
  for (const key of Object.keys(next) as (keyof DashboardSummary)[]) {
    if (JSON.stringify(previous[key]) === JSON.stringify(next[key])) merged[key] = previous[key];
  }
  return merged as unknown as DashboardSummary;
}
