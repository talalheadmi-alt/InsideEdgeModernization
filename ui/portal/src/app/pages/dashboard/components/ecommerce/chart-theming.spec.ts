import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ChartComponent } from 'ng-apexcharts';
import { CustomizeService } from '../../../../core/services/customize.service';
import { ThemeService } from '../../../../core/services/theme.service';
import { CountryMapComponent } from './country-map/country-map.component';
import { MonthlySalesChartComponent } from './monthly-sales-chart/monthly-sales-chart.component';
import { MonthlyTargetComponent } from './monthly-target/monthly-target.component';
import { StatisticsChartComponent } from './statistics-chart/statistics-chart.component';

// The default blue and the orange accent shades from styles.css.
const BLUE = { 300: '#8cc2ea', 400: '#4aa3dd', 500: '#0068b4' };
const ORANGE = { 300: '#fdba74', 400: '#fb923c', 500: '#f97316' };

function apexChart(fixture: ComponentFixture<unknown>): ChartComponent {
  return fixture.debugElement.query(By.directive(ChartComponent)).componentInstance;
}

function stopColors(chart: ChartComponent): string[] {
  const stops = (chart.fill()?.gradient?.colorStops ?? []) as { color: string }[];
  return stops.map((stop) => stop.color);
}

describe('Dashboard charts and the Customize panel', () => {
  let customize: CustomizeService;
  let theme: ThemeService;

  beforeEach(() => {
    customize = TestBed.inject(CustomizeService);
    theme = TestBed.inject(ThemeService);
    customize.setColor('blue');
    theme.setTheme('light');
  });

  afterEach(() => {
    customize.setColor('blue');
    theme.setTheme('light');
    localStorage.removeItem('customize-settings');
  });

  it('colours the Monthly Sales bars with the accent', () => {
    const fixture = TestBed.createComponent(MonthlySalesChartComponent);
    fixture.detectChanges();
    expect(apexChart(fixture).colors()).toEqual([BLUE[500]]);
    expect(stopColors(apexChart(fixture))).toEqual([BLUE[400], BLUE[500]]);

    customize.setColor('orange');
    fixture.detectChanges();

    expect(apexChart(fixture).colors()).toEqual([ORANGE[500]]);
    expect(stopColors(apexChart(fixture))).toEqual([ORANGE[400], ORANGE[500]]);
  });

  it('switches the Monthly Sales labels and grid with Light/Dark', () => {
    const fixture = TestBed.createComponent(MonthlySalesChartComponent);
    fixture.detectChanges();

    theme.setTheme('dark');
    fixture.detectChanges();

    expect(apexChart(fixture).dataLabels()?.style?.colors).toEqual(['#94A3B8']);
    expect(apexChart(fixture).grid()?.borderColor).toBe('#1E2640');
  });

  it('colours the Monthly Target gauge with the accent', () => {
    const fixture = TestBed.createComponent(MonthlyTargetComponent);
    fixture.detectChanges();
    expect(stopColors(apexChart(fixture))).toEqual([BLUE[300], BLUE[500]]);

    customize.setColor('orange');
    fixture.detectChanges();

    expect(apexChart(fixture).colors()).toEqual([ORANGE[300]]);
    expect(stopColors(apexChart(fixture))).toEqual([ORANGE[300], ORANGE[500]]);
  });

  it('colours the Statistics series and crosshair with the accent', () => {
    const fixture = TestBed.createComponent(StatisticsChartComponent);
    fixture.detectChanges();
    expect(apexChart(fixture).colors()).toEqual([BLUE[500], BLUE[300]]);

    customize.setColor('orange');
    fixture.detectChanges();

    expect(apexChart(fixture).colors()).toEqual([ORANGE[500], ORANGE[300]]);
    expect(apexChart(fixture).xaxis()?.crosshairs?.fill?.gradient?.colorTo).toBe(ORANGE[300]);

    const revenueTab = Array.from<HTMLButtonElement>(
      fixture.nativeElement.querySelectorAll('button'),
    ).find((button) => button.textContent?.trim() === 'Revenue');
    revenueTab?.click();
    fixture.detectChanges();
    expect(apexChart(fixture).colors()).toEqual([ORANGE[300]]);
  });

  it('redraws the Customers Demographic map markers in the accent', () => {
    const fixture = TestBed.createComponent(CountryMapComponent);
    fixture.detectChanges();
    const host: HTMLElement = fixture.nativeElement;
    expect(host.querySelector('.jvm-marker')?.getAttribute('fill')).toBe(BLUE[500]);

    customize.setColor('orange');
    fixture.detectChanges();

    const markers = Array.from(host.querySelectorAll('.jvm-marker'));
    expect(markers.length).toBeGreaterThan(0);
    expect(markers.every((marker) => marker.getAttribute('fill') === ORANGE[500])).toBeTrue();
    expect(host.querySelectorAll('svg').length).toBe(1);
  });
});
