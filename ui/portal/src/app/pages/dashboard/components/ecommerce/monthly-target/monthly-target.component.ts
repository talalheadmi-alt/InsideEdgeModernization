import { Component, EventEmitter, Input, OnInit, OnDestroy, Output, ChangeDetectorRef, computed } from '@angular/core';
import {
  ApexChart,
  ApexFill,
  ApexNonAxisChartSeries,
  ApexPlotOptions,
  ApexStroke,
  NgApexchartsModule,
} from 'ng-apexcharts';
import { DropdownItemComponent } from '../../../../../shared/components/ui/dropdown/dropdown-item/dropdown-item.component';
import { DropdownComponent } from '../../../../../shared/components/ui/dropdown/dropdown.component';
import { CommonModule } from '@angular/common';
import { ThemeService } from '../../../../../core/services/theme.service';
import { Subscription } from 'rxjs';
import { ButtonComponent } from '../../../../../shared/components/ui/button/button.component';
import { injectBrandColors } from '../../../../../shared/utils/brand-colors';
import { DashboardClosure } from '../../../models/dashboard.models';

/** Share of the orders entered this month that are closed, with this month's counts and today's orders. */
@Component({
  selector: 'app-monthly-target',
  imports: [ButtonComponent, 
    CommonModule,
    NgApexchartsModule,
    DropdownComponent,
    DropdownItemComponent,
  ],
  templateUrl: './monthly-target.component.html',
})
export class MonthlyTargetComponent implements OnInit, OnDestroy {
  public series: ApexNonAxisChartSeries = [0];
  public closure: DashboardClosure | null = null;

  /** Refresh in the card menu: reload the dashboard now. */
  @Output() refresh = new EventEmitter<void>();

  @Input() set data(value: DashboardClosure | null) {
    this.closure = value;
    this.series = [value && value.entered > 0 ? Math.round((value.closed / value.entered) * 1000) / 10 : 0];
  }

  get message(): string {
    const c = this.closure;
    if (!c) return 'Loading this month’s orders…';
    if (c.entered === 0) return 'No orders have been entered this month yet.';
    return `${c.closed.toLocaleString()} of the ${c.entered.toLocaleString()} orders entered this month are closed; ${c.open.toLocaleString()} are still open.`;
  }

  count(value: number | undefined): string {
    return value == null ? '—' : value.toLocaleString();
  }

  public chart: ApexChart = {
    fontFamily: 'Outfit, sans-serif',
    type: 'radialBar',
    height: 330,
    sparkline: {
      enabled: true,
    },
  };

  public plotOptions: ApexPlotOptions = {
    radialBar: {
      startAngle: -90,
      endAngle: 90,
      hollow: {
        size: '80%',
      },
      track: {
        background: '#E5E5E5',
        strokeWidth: '100%',
        margin: 5,
      },
      dataLabels: {
        name: {
          show: false,
        },
        value: {
          fontSize: '36px',
          fontWeight: '600',
          offsetY: -35,
          color: '#262626',
          formatter: function (val: number) {
            return val + '%';
          },
        },
      },
    },
  };

  private readonly brand = injectBrandColors();

  // Signals, so the gauge follows the Customize panel accent colour.
  public readonly fill = computed<ApexFill>(() => ({
    type: 'gradient',
    gradient: {
      shade: 'light',
      type: 'horizontal',
      shadeIntensity: 0.5,
      gradientToColors: [this.brand()[500]],
      inverseColors: false,
      opacityFrom: 1,
      opacityTo: 1,
      stops: [0, 100],
      colorStops: [
        {
          offset: 0,
          color: this.brand()[300],
          opacity: 1,
        },
        {
          offset: 100,
          color: this.brand()[500],
          opacity: 1,
        },
      ],
    },
  }));

  public stroke: ApexStroke = {
    lineCap: 'round',
  };

  public labels: string[] = ['Progress'];
  public readonly colors = computed(() => [this.brand()[300]]);

  isOpen = false;
  private themeSubscription?: Subscription;

  constructor(
    private themeService: ThemeService,
    private cdr: ChangeDetectorRef,
  ) {}

  ngOnInit(): void {
    this.updateThemeSettings(this.themeService.isDarkMode());
    this.themeSubscription = this.themeService.isDarkMode$.subscribe((isDark) => {
      this.updateThemeSettings(isDark);
      this.cdr.markForCheck();
    });
  }

  ngOnDestroy(): void {
    this.themeSubscription?.unsubscribe();
  }

  public updateThemeSettings(isDark: boolean): void {
    this.plotOptions = {
      radialBar: {
        startAngle: -90,
        endAngle: 90,
        hollow: {
          size: '80%',
        },
        track: {
          background: isDark ? '#262626' : '#E5E5E5',
          strokeWidth: '100%',
          margin: 5,
        },
        dataLabels: {
          name: {
            show: false,
          },
          value: {
            fontSize: '36px',
            fontWeight: '600',
            offsetY: -35,
            color: isDark ? '#FFFFFF' : '#262626',
            formatter: function (val: number) {
              return val + '%';
            },
          },
        },
      },
    };
  }

  toggleDropdown() {
    this.isOpen = !this.isOpen;
  }

  closeDropdown() {
    this.isOpen = false;
  }
}
