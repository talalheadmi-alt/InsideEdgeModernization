import { Component, ElementRef, Input, NgZone, OnDestroy, ViewChild, effect } from '@angular/core';
import {
  VectorMapInstance,
  VectorMapMarker,
  createVectorMap,
} from '../../../../../shared/components/maps/vector-map/jvectormap';
import { injectBrandColors } from '../../../../../shared/utils/brand-colors';

const defaultMarkers: VectorMapMarker[] = [
  { name: 'USA', coords: [37.2580397, -104.657039] },
  { name: 'France', coords: [46.2276, 2.2137] },
  { name: 'Yemen', coords: [1.3521, 103.8198] },
  { name: 'United Kingdom', coords: [55.3781, -3.436] },
];

@Component({
  selector: 'app-country-map',
  host: { class: 'block size-full' },
  template: `<div #chartdiv style="width: 100%; height: 100%; direction: ltr; text-align: left;"></div>`,
})
export class CountryMapComponent implements OnDestroy {
  @Input() mapColor?: string;
  @Input() markers: VectorMapMarker[] = defaultMarkers;
  @ViewChild('chartdiv', { static: true }) chartdiv!: ElementRef<HTMLElement>;
  private readonly brand = injectBrandColors();
  private map?: VectorMapInstance;

  constructor(private zone: NgZone) {
    // jsvectormap can't be restyled in place, so redraw it whenever the accent colour changes.
    effect(() => this.drawMap(this.brand()[500]));
  }

  ngOnDestroy() {
    this.map?.destroy();
  }

  private drawMap(accent: string) {
    this.zone.runOutsideAngular(() => {
      // destroy() leaves the previous SVG in place, so empty the container before redrawing.
      this.map?.destroy();
      this.chartdiv.nativeElement.replaceChildren();
      this.map = createVectorMap(this.chartdiv.nativeElement, {
        map: 'world',
        markers: this.markers,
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
    });
  }
}
