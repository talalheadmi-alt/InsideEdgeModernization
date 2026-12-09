import { Signal, computed, inject } from '@angular/core';
import { CustomizeService } from '../../core/services/customize.service';

/** Shades of the active accent (brand) scale used by the dashboard charts. */
export interface BrandColors {
  300: string;
  400: string;
  500: string;
}

/** The default blue shades from styles.css, used when the CSS variables can't be read. */
const DEFAULT_BRAND_COLORS: BrandColors = { 300: '#8cc2ea', 400: '#4aa3dd', 500: '#0068b4' };

/**
 * The active accent shades as literal colours, for ApexCharts and jsvectormap, which can't
 * resolve CSS variables. Re-reads the `--color-brand-*` variables whenever the Customize panel
 * colour changes, so styles.css stays the only place the palettes are defined.
 * Call it in an injection context.
 */
export function injectBrandColors(): Signal<BrandColors> {
  const customize = inject(CustomizeService);
  return computed(() => {
    // Tracked for change only: CustomizeService has already switched data-color on <html>
    // by the time a template or effect reads this.
    customize.color();
    return readBrandColors();
  });
}

function readBrandColors(): BrandColors {
  if (typeof document === 'undefined') return DEFAULT_BRAND_COLORS;
  const style = getComputedStyle(document.documentElement);
  const read = (shade: keyof BrandColors) =>
    style.getPropertyValue(`--color-brand-${shade}`).trim() || DEFAULT_BRAND_COLORS[shade];
  return { 300: read(300), 400: read(400), 500: read(500) };
}
