import { CommonModule } from '@angular/common';
import { AfterViewInit, Component, ElementRef, EventEmitter, Input, OnDestroy, Output, ViewChild, computed, signal } from '@angular/core';
import flatpickr from 'flatpickr';
import { Instance as FlatpickrInstance } from 'flatpickr/dist/types/instance';
import {
  ApexAxisChartSeries,
  ApexChart,
  ApexDataLabels,
  ApexFill,
  ApexGrid,
  ApexLegend,
  ApexMarkers,
  ApexStroke,
  ApexTooltip,
  ApexXAxis,
  ApexYAxis,
  NgApexchartsModule,
} from 'ng-apexcharts';
import { areaChartCrosshairs, areaChartTooltip } from '../../../../../shared/utils/apex-tooltip';
import { injectBrandColors } from '../../../../../shared/utils/brand-colors';
import { ButtonComponent } from '../../../../../shared/components/ui/button/button.component';
import { InputDirective } from '../../../../../shared/components/ui/input/input.directive';
import { isoDay } from '../../../../utilities/utility-errors';
import { DashboardActivity, DashboardRange } from '../../../models/dashboard.models';

type StatisticTab = 'overview' | 'labor' | 'product';

const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

/** Labor and product tickets entered per month (or per day for ranges up to 62 days) in the picked range. */
@Component({
  selector: 'app-statistics-chart',
  imports: [InputDirective, ButtonComponent, CommonModule, NgApexchartsModule],
  templateUrl: './statistics-chart.component.html',
})
export class StatisticsChartComponent implements AfterViewInit, OnDestroy {
  @ViewChild('datepicker') datepicker!: ElementRef<HTMLInputElement>;

  /** A complete range was picked: reload the chart for it. */
  @Output() rangeChange = new EventEmitter<DashboardRange>();

  @Input() set activity(value: DashboardActivity | null) {
    this.activityState.set(value);
  }

  private readonly activityState = signal<DashboardActivity | null>(null);
  readonly selectedTab = signal<StatisticTab>('overview');

  tabs: { key: StatisticTab; label: string }[] = [
    { key: 'overview', label: 'Overview' },
    { key: 'labor', label: 'Labor' },
    { key: 'product', label: 'Product' },
  ];

  private readonly categories = computed(() => {
    const activity = this.activityState();
    const daily = activity?.granularity === 'day';
    return (activity?.points ?? []).map((p) => periodLabel(p.period, daily));
  });
  private picker?: FlatpickrInstance;

  private readonly brand = injectBrandColors();

  public chart: ApexChart = {
    fontFamily: 'Outfit, sans-serif',
    height: 310,
    type: 'area',
    toolbar: { show: false },
  };

  public markers: ApexMarkers = {
    size: 0,
    strokeColors: '#fff',
    strokeWidth: 2,
    hover: { size: 6 },
  };

  public grid: ApexGrid = {
    borderColor: '#F3F4F6',
    strokeDashArray: 0,
    xaxis: { lines: { show: false } },
    yaxis: { lines: { show: true } },
  };

  public dataLabels: ApexDataLabels = { enabled: false };

  public fill: ApexFill = {
    type: 'gradient',
    gradient: {
      opacityFrom: 0.55,
      opacityTo: 0,
    },
  };

  public tooltip: ApexTooltip = {
    enabled: true,
    shared: true,
    intersect: false,
    custom: areaChartTooltip,
  };

  // A signal, so the crosshair follows the Customize panel accent colour.
  private readonly crosshairs = computed(() =>
    areaChartCrosshairs(
      typeof document !== 'undefined' &&
        document.documentElement.classList.contains('dark'),
      this.brand()[300],
    ),
  );

  readonly xaxis = computed<ApexXAxis>(() => {
    const categories = this.categories();
    return {
      type: 'category',
      categories,
      axisBorder: { show: false },
      axisTicks: { show: false },
      crosshairs: this.crosshairs(),
      tooltip: { enabled: false },
      tickAmount: categories.length > 16 ? 12 : undefined,
      labels: {
        rotate: 0,
        hideOverlappingLabels: true,
        style: {
          fontSize: '12px',
          fontFamily: 'Outfit, sans-serif',
          colors: ['#6B7280'],
        },
      },
    };
  });

  public yaxis: ApexYAxis = {
    min: 0,
    labels: {
      formatter: (val: number) => Math.round(val).toLocaleString(),
      style: {
        fontSize: '12px',
        fontFamily: 'Outfit, sans-serif',
        colors: ['#6B7280'],
      },
    },
    title: {
      text: '',
      style: { fontSize: '0px' },
    },
  };

  public legend: ApexLegend = {
    show: false,
  };

  readonly colors = computed<string[]>(() => {
    switch (this.selectedTab()) {
      case 'labor':
        return [this.brand()[500]];
      case 'product':
        return [this.brand()[300]];
      case 'overview':
      default:
        return [this.brand()[500], this.brand()[300]];
    }
  });

  readonly stroke = computed<ApexStroke>(() => ({
    curve: 'straight',
    width: this.selectedTab() === 'overview' ? [2, 2] : [2],
  }));

  readonly series = computed<ApexAxisChartSeries>(() => {
    const points = this.activityState()?.points ?? [];
    const labor = { name: 'Labor tickets', data: points.map((p) => p.labor) };
    const product = { name: 'Product tickets', data: points.map((p) => p.product) };
    switch (this.selectedTab()) {
      case 'labor':
        return [labor];
      case 'product':
        return [product];
      case 'overview':
      default:
        return [labor, product];
    }
  });

  setTab(tab: StatisticTab) {
    this.selectedTab.set(tab);
  }

  ngAfterViewInit() {
    if (!this.datepicker?.nativeElement) return;

    // The server's default range: the first of the month eleven months back through today.
    const today = new Date();
    const startDate = new Date(today.getFullYear(), today.getMonth() - 11, 1);

    this.picker = flatpickr(this.datepicker.nativeElement, {
      mode: 'range',
      static: true,
      monthSelectorType: 'static',
      dateFormat: 'd M Y',
      defaultDate: [startDate, today],
      maxDate: today,
      clickOpens: true,
      prevArrow:
        '<svg class="stroke-current" width="20" height="20" viewBox="0 0 20 20" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M12.5 15L7.5 10L12.5 5" stroke="" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/></svg>',
      nextArrow:
        '<svg class="stroke-current" width="20" height="20" viewBox="0 0 20 20" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M7.5 15L12.5 10L7.5 5" stroke="" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/></svg>',
      onChange: (selectedDates: Date[]) => {
        if (selectedDates.length === 2) {
          this.rangeChange.emit({ from: isoDay(selectedDates[0]), to: isoDay(selectedDates[1]) });
        }
      },
    }) as FlatpickrInstance;
  }

  ngOnDestroy() {
    this.picker?.destroy();
  }
}

/** "Jan 26" per month, "16 Dec" per day ("2026-12-16" is a calendar day, read without a time zone). */
function periodLabel(period: string, daily: boolean): string {
  const [year, month, day] = period.split('-').map(Number);
  return daily ? `${day} ${MONTH_NAMES[month - 1]}` : `${MONTH_NAMES[month - 1]} ${String(year).slice(2)}`;
}
