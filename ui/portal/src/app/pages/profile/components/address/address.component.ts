import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { ProfileAddress } from '../../models/profile.models';
import { AddressItemComponent } from './address-item.component';

/** Address from the employee record. Read-only in the portal. */
@Component({
  selector: 'app-address',
  imports: [AddressItemComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'block',
  },
  template: `
    <div class="flex flex-col gap-5 rounded-2xl border border-gray-200 bg-white p-5 lg:p-6 dark:border-gray-800 dark:bg-gray-900">
      <div class="flex-1">
        <div class="mb-4 flex flex-wrap items-center gap-3 lg:mb-6">
          <h4 class="text-lg font-semibold text-gray-800 dark:text-white/90">
            Address
          </h4>
          <span class="rounded-full bg-gray-100 px-2.5 py-0.5 text-xs font-medium text-gray-600 dark:bg-white/5 dark:text-gray-400">
            Read-only
          </span>
        </div>

        <div class="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:gap-7 2xl:gap-x-32">
          <app-address-item label="Address line 1" [value]="address.line1 ?? ''" data-testid="address-line1" />
          <app-address-item label="Address line 2" [value]="address.line2 ?? ''" data-testid="address-line2" />
          <app-address-item label="City" [value]="address.city ?? ''" data-testid="address-city" />
          <app-address-item label="State" [value]="address.state ?? ''" data-testid="address-state" />
          <app-address-item label="Postal code" [value]="address.zip ?? ''" data-testid="address-zip" />
          <app-address-item label="Country" [value]="address.country ?? ''" data-testid="address-country" />
        </div>
      </div>
    </div>
  `,
})
export class AddressComponent {
  @Input({ required: true }) address!: ProfileAddress;
}
