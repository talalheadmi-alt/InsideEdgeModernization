import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { DropdownItemComponent } from '../../../../../shared/components/ui/dropdown/dropdown-item/dropdown-item.component';
import { DropdownComponent } from '../../../../../shared/components/ui/dropdown/dropdown.component';
import { CountryMapComponent } from '../country-map/country-map.component';
import { ButtonComponent } from '../../../../../shared/components/ui/button/button.component';
import { DashboardSites } from '../../../models/dashboard.models';

interface SiteCountryRow {
  code: string;
  name: string;
  sites: string;
  percentage: string;
}

/** Active sites per country: the top five, highlighted on the world map, with their share of all active sites. */
@Component({
  selector: 'app-demographic-card',
  imports: [ButtonComponent,
    CommonModule,
    CountryMapComponent,
    DropdownComponent,
    DropdownItemComponent,
  ],
  templateUrl: './demographic-card.component.html',
})
export class DemographicCardComponent {
  isOpen = false;
  countries: SiteCountryRow[] = [];
  regions: string[] = [];
  siteCounts: Record<string, number> = {};
  total = '—';

  /** Refresh in the card menu: reload the dashboard now. */
  @Output() refresh = new EventEmitter<void>();

  @Input() set sites(value: DashboardSites | null) {
    const total = value?.total ?? 0;
    this.total = value ? total.toLocaleString() : '—';
    this.regions = (value?.countries ?? []).map((c) => c.code);
    this.siteCounts = Object.fromEntries((value?.countries ?? []).map((c) => [c.code.trim().toUpperCase(), c.sites]));
    this.countries = (value?.countries ?? []).map((c) => ({
      code: c.code,
      name: c.name,
      sites: `${c.sites.toLocaleString()} ${c.sites === 1 ? 'Site' : 'Sites'}`,
      percentage: total > 0 ? `${((c.sites / total) * 100).toFixed(2)}%` : '0.00%',
    }));
  }

  toggleDropdown() {
    this.isOpen = !this.isOpen;
  }

  closeDropdown() {
    this.isOpen = false;
  }
}
