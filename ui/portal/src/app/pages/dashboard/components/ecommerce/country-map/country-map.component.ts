import { Component, ElementRef, Input, NgZone, OnDestroy, ViewChild, effect, signal } from '@angular/core';
import {
  VectorMapInstance,
  VectorMapMarker,
  VectorMapTooltip,
  createVectorMap,
} from '../../../../../shared/components/maps/vector-map/jvectormap';
import { worldMap } from '../../../../../shared/components/maps/vector-map/data/world';
import { injectBrandColors } from '../../../../../shared/utils/brand-colors';

/** The ISO-2 codes the world map can draw. */
const WORLD_REGIONS = new Set(Object.keys((worldMap as { paths: Record<string, unknown> }).paths));

@Component({
  selector: 'app-country-map',
  host: { class: 'block size-full' },
  template: `<div #chartdiv style="width: 100%; height: 100%; direction: ltr; text-align: left;"></div>`,
})
export class CountryMapComponent implements OnDestroy {
  @Input() mapColor?: string;
  @Input() markers: VectorMapMarker[] = [];
  /** Country codes (ISO-2, as in the legacy country table) to highlight; codes the map lacks are left out. */
  @Input() set regions(codes: string[]) {
    const known = (codes ?? []).map((c) => c.trim().toUpperCase()).filter((c) => WORLD_REGIONS.has(c));
    if (known.join() !== this.regionCodes().join()) this.regionCodes.set(known);
  }
  /** Active sites per country code, added to the hover tooltip after the country name. */
  @Input() siteCounts: Record<string, number> = {};
  @ViewChild('chartdiv', { static: true }) chartdiv!: ElementRef<HTMLElement>;
  private readonly brand = injectBrandColors();
  private readonly regionCodes = signal<string[]>([]);
  private map?: VectorMapInstance;

  constructor(private zone: NgZone) {
    // jsvectormap can't be restyled in place, so redraw it whenever the accent colour or the highlighted countries change.
    effect(() => this.drawMap(this.brand()[500], this.regionCodes()));
  }

  ngOnDestroy() {
    this.map?.destroy();
  }

  private drawMap(accent: string, regions: string[]) {
    this.zone.runOutsideAngular(() => {
      // destroy() leaves the previous SVG in place, so empty the container before redrawing.
      this.map?.destroy();
      this.chartdiv.nativeElement.replaceChildren();
      this.map = createVectorMap(this.chartdiv.nativeElement, {
        map: 'world',
        markers: this.markers,
        selectedRegions: regions,
        onRegionTooltipShow: (_event: Event, tooltip: VectorMapTooltip, code: string) => this.addSiteCount(tooltip, code),
        markerStyle: { initial: { fill: accent, r: 4 } },
        regionStyle: {
          initial: {
            fill: this.mapColor || '#D4D4D4',
            fillOpacity: 1,
            stroke: 'none',
            strokeWidth: 0,
            strokeOpacity: 0,
          },
          hover: { fillOpacity: 0.7, cursor: 'pointer', fill: accent, stroke: 'none' },
          selected: { fill: accent },
          selectedHover: {},
        },
      });
      this.paintRegions(regions, accent);
    });
  }

  /** "United States" becomes "United States: 1,234 sites"; countries without active sites keep the name only. */
  private addSiteCount(tooltip: VectorMapTooltip, code: string) {
    const sites = this.siteCounts[code];
    if (!sites) return;
    tooltip.text(`${tooltip.text()}: ${sites.toLocaleString()} ${sites === 1 ? 'site' : 'sites'}`);
  }

  /**
   * jsvectormap marks a selected region only with a fill attribute, which the global `.jvm-region.jvm-element` rule in
   * styles.css overrides with !important; an inline !important fill wins over it. The codes are known ISO-2 map keys.
   */
  private paintRegions(regions: string[], accent: string) {
    for (const code of regions) {
      this.chartdiv.nativeElement
        .querySelectorAll<SVGElement>(`.jvm-region[data-code="${code}"]`)
        .forEach((region) => region.style.setProperty('fill', accent, 'important'));
    }
  }
}
