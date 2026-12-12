import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, EventEmitter, Input, OnDestroy, OnInit, Output, computed } from '@angular/core';
import { Subscription } from 'rxjs';
import {
  ApexAxisChartSeries,
  ApexChart,
  ApexDataLabels,
  ApexFill,
  ApexGrid,
  ApexLegend,
  ApexPlotOptions,
  ApexStroke,
  ApexTooltip,
  ApexXAxis,
  ApexYAxis,
  NgApexchartsModule,
} from 'ng-apexcharts';
import { ThemeService } from '../../../../../core/services/theme.service';
import { DropdownItemComponent } from '../../../../../shared/components/ui/dropdown/dropdown-item/dropdown-item.component';
import { DropdownComponent } from '../../../../../shared/components/ui/dropdown/dropdown.component';
import { ButtonComponent } from '../../../../../shared/components/ui/button/button.component';
import { injectBrandColors } from '../../../../../shared/utils/brand-colors';
import { DashboardMonth } from '../../../models/dashboard.models';

const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

/** Orders entered per month, the last 12 months (the current one last). */
@Component({
  selector: 'app-monthly-sales-chart',
  host: { class: 'block' },
  imports: [ButtonComponent,
    CommonModule,
    NgApexchartsModule,
    DropdownComponent,
    DropdownItemComponent,
  ],
  templateUrl: './monthly-sales-chart.component.html',
})
export class MonthlySalesChartComponent implements OnInit, OnDestroy {
  private themeSub?: Subscription;
  private readonly brand = injectBrandColors();
  private labels: string[] = [];

  /** Refresh in the card menu: reload the dashboard now. */
  @Output() refresh = new EventEmitter<void>();

  constructor(
    private themeService: ThemeService,
    private cdr: ChangeDetectorRef,
  ) {}

  @Input() set months(value: DashboardMonth[]) {
    const months = value ?? [];
    this.labels = months.map((m) => `${MONTH_NAMES[m.month - 1]} ${m.year}`);
    this.series = [{ name: 'Orders', data: months.map((m) => m.count) }];
    this.xaxis = { ...this.xaxis, categories: months.map((m) => MONTH_NAMES[m.month - 1]) };
  }

  public series: ApexAxisChartSeries = [{ name: 'Orders', data: [] }];

  public chart: ApexChart = {
    fontFamily: 'Outfit, sans-serif',
    type: 'bar',
    height: 200,
    toolbar: { show: false },
  };

  public plotOptions: ApexPlotOptions = {
    bar: {
      horizontal: false,
      columnWidth: '38%',
      borderRadius: 8,
      borderRadiusApplication: 'around',
      dataLabels: {
        position: 'top',
      },
    },
  };

  public dataLabels: ApexDataLabels = {
    enabled: true,
    formatter: (val: number) => compact(val),
    offsetY: -20,
    style: {
      fontSize: '12px',
      fontFamily: 'Outfit, sans-serif',
      fontWeight: '400',
      colors: ['#364153'],
    },
    dropShadow: {
      enabled: false,
    },
  };

  public stroke: ApexStroke = {
    show: false,
  };

  public xaxis: ApexXAxis = {
    categories: [],
    axisBorder: { show: false },
    axisTicks: { show: false },
    labels: {
      style: {
        colors: '#364153',
        fontFamily: 'Outfit, sans-serif',
      },
    },
  };

  public legend: ApexLegend = {
    show: false,
  };

  // Headroom above the tallest bar for its label.
  public yaxis: ApexYAxis = {
    min: 0,
    max: (max: number) => Math.max(10, Math.ceil(max * 1.2)),
    tickAmount: 4,
    labels: {
      show: false,
    },
  };

  public grid: ApexGrid = {
    borderColor: '#F3F4F6',
    strokeDashArray: 0,
    padding: {
      left: -10,
      right: 0,
    },
    yaxis: {
      lines: {
        show: true,
      },
    },
    xaxis: {
      lines: {
        show: false,
      },
    },
  };

  // Signals, so the bars follow the Customize panel accent colour.
  public readonly fill = computed<ApexFill>(() => ({
    type: 'gradient',
    gradient: {
      type: 'vertical',
      shadeIntensity: 1,
      opacityFrom: 1,
      opacityTo: 1,
      stops: [0, 100],
      colorStops: [
        {
          offset: 0,
          color: this.brand()[400],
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

  public tooltip: ApexTooltip = {
    x: { show: true, formatter: (_val: number, opts?: { dataPointIndex: number }) => this.labels[opts?.dataPointIndex ?? -1] ?? '' },
    y: {
      formatter: (val: number) => `${val.toLocaleString()} orders`,
      title: { formatter: () => '' },
    },
  };

  public readonly colors = computed(() => [this.brand()[500]]);

  isOpen = false;

  toggleDropdown() {
    this.isOpen = !this.isOpen;
  }

  closeDropdown() {
    this.isOpen = false;
  }

  ngOnInit(): void {
    this.themeSub = this.themeService.isDarkMode$.subscribe((isDark: boolean) => {
      const labelColor = isDark ? '#94A3B8' : '#364153';
      this.dataLabels = {
        ...this.dataLabels,
        style: { ...this.dataLabels.style, colors: [labelColor] },
      };
      this.xaxis = {
        ...this.xaxis,
        labels: { ...this.xaxis.labels, style: { ...this.xaxis.labels?.style, colors: labelColor } },
      };
      this.grid = { ...this.grid, borderColor: isDark ? '#1E2640' : '#F3F4F6' };
      this.cdr.markForCheck();
    });
  }

  ngOnDestroy(): void {
    this.themeSub?.unsubscribe();
  }
}

/** "3,836", or "12.4k" from 10,000 up, so the labels fit above the bars. */
function compact(value: number): string {
  return value >= 10000 ? `${(value / 1000).toFixed(1)}k` : value.toLocaleString();
}
