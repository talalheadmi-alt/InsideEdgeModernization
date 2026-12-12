import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';
import { BadgeComponent } from '../../../../../shared/components/ui/badge/badge.component';
import { TABLE_IMPORTS } from '../../../../../shared/components/ui/table';
import { formatDateTime } from '../../../../../shared/utils/format';
import { DashboardRecentOrder } from '../../../models/dashboard.models';

/** The newest orders (by order number) with their site, client, entry time and status. */
@Component({
  selector: 'app-recent-orders',
  imports: [...TABLE_IMPORTS, CommonModule, BadgeComponent],
  templateUrl: './recent-orders.component.html',
})
export class RecentOrdersComponent {
  @Input() orders: DashboardRecentOrder[] = [];
  @Input() loaded = false;

  readonly formatDateTime = formatDateTime;

  place(order: DashboardRecentOrder): string {
    return [order.siteName, [order.city, order.state].filter(Boolean).join(', ')].filter(Boolean).join(' · ');
  }

  /** Legacy order statuses: C closed, O open, X cancelled. */
  getBadgeColor(statusCode: string): 'success' | 'warning' | 'error' | 'light' {
    if (statusCode === 'C') return 'success';
    if (statusCode === 'O') return 'warning';
    if (statusCode === 'X') return 'error';
    return 'light';
  }
}
