import { ChangeDetectionStrategy, Component, EventEmitter, Input, OnChanges, Output } from '@angular/core';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { formatDateTime, initialsOf } from '../../../../shared/utils/format';
import { Profile, ProfilePhone, codeAndName } from '../../models/profile.models';
import { InfoFieldComponent } from './info-field.component';

export interface InfoItem {
  id: string;
  label: string;
  value: string;
}

/** "Mobile: 555-0100 ext. 12". */
export function phoneDisplay(phone: ProfilePhone): InfoItem {
  return {
    id: String(phone.phoneId),
    label: phone.typeName || phone.typeCode || 'Phone',
    value: phone.extension ? `${phone.number} ext. ${phone.extension}` : phone.number,
  };
}

/** The signed-in employee's details (read-only) and phone numbers (editable through `editPhones`). */
@Component({
  selector: 'app-personal-information',
  imports: [ButtonComponent, InfoFieldComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'block',
  },
  template: `
    <div class="flex flex-col gap-5 overflow-hidden rounded-xl border border-gray-200 bg-white p-5 sm:p-6 lg:p-7 dark:border-gray-800 dark:bg-gray-900">
      <div class="flex items-center justify-between gap-4">
        <h2 class="text-base font-semibold text-gray-800 sm:text-lg dark:text-white/90">
          Personal Information
        </h2>

        @if (phones.length) {
          <button app-button variant="unstyled"
            type="button"
            (click)="editPhones.emit()"
            data-testid="edit-phones"
            class="shadow-theme-xs flex h-9 items-center justify-center gap-2 rounded-lg border border-gray-300 bg-white px-3.5 text-sm font-medium text-gray-700 hover:bg-gray-50 hover:text-gray-800 cursor-pointer dark:border-gray-700 dark:bg-gray-800 dark:text-gray-400 dark:hover:bg-white/3 dark:hover:text-gray-200"
          >
            <svg width="18" height="18" viewBox="0 0 21 21" fill="none" xmlns="http://www.w3.org/2000/svg" class="size-4.5" aria-hidden="true">
              <path fill-rule="evenodd" clip-rule="evenodd" d="M17.091 3.532a2.25 2.25 0 00-3.182 0l-8.302 8.302c-.308.308-.52.7-.61 1.126l-.735 3.485a.75.75 0 00.888.889l3.485-.735a2.25 2.25 0 001.127-.611l8.301-8.302a2.25 2.25 0 000-3.182l-.972-.972zm-2.121 1.06a.75.75 0 011.06 0l.973.973a.75.75 0 010 1.06l-.899.899-2.033-2.033.899-.898zm-1.96 1.96l-6.342 6.342a.75.75 0 00-.203.376l-.498 2.358 2.358-.497a.75.75 0 00.376-.204l6.343-6.342-2.033-2.033z" fill="currentColor"/>
            </svg>
            <span>Edit phones</span>
          </button>
        }
      </div>

      <div class="mt-2 flex items-center gap-4 sm:gap-6">
        <div
          class="flex size-16 shrink-0 items-center justify-center rounded-full bg-brand-400 text-xl font-medium text-white sm:size-20 sm:text-2xl dark:bg-brand-400 dark:text-white"
          aria-hidden="true"
          data-testid="profile-initials"
        >
          {{ initials }}
        </div>

        <div class="flex flex-col gap-1">
          <h3 class="text-base font-semibold text-gray-800 sm:text-lg dark:text-white/90" data-testid="profile-name">
            {{ profile.displayName }}
          </h3>

          @if (meta.length) {
            <div class="flex flex-wrap items-center gap-2 text-xs text-gray-500 sm:text-sm dark:text-gray-400">
              @for (part of meta; track $index; let last = $last) {
                <span>{{ part }}</span>
                @if (!last) {
                  <span class="inline-block h-3.5 w-px bg-gray-300 dark:bg-gray-700" aria-hidden="true"></span>
                }
              }
            </div>
          }
        </div>
      </div>

      <div class="mt-2 grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
        @for (item of details; track item.id) {
          <app-info-field [label]="item.label" [value]="item.value" [attr.data-testid]="'info-' + item.id" />
        }
      </div>

      <div class="border-t border-gray-200 pt-5 dark:border-gray-700">
        <h3 class="mb-4 text-sm font-semibold text-gray-800 dark:text-white/90">Phone numbers</h3>
        @if (phones.length) {
          <ul class="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4" data-testid="phone-list">
            @for (phone of phones; track phone.id) {
              <li>
                <app-info-field [label]="phone.label" [value]="phone.value" />
              </li>
            }
          </ul>
        } @else {
          <p class="text-sm text-gray-500 dark:text-gray-400" data-testid="no-phones">
            There are no phone numbers on your employee record.
          </p>
        }
      </div>
    </div>
  `,
})
export class PersonalInformationComponent implements OnChanges {
  @Input({ required: true }) profile!: Profile;
  /** The Edit phones button was clicked (shown only when the employee has phone numbers). */
  @Output() editPhones = new EventEmitter<void>();

  initials = '';
  meta: string[] = [];
  details: InfoItem[] = [];
  phones: InfoItem[] = [];

  ngOnChanges(): void {
    const profile = this.profile;
    this.initials = initialsOf(profile.displayName);
    this.meta = [profile.titleName, profile.departmentName].filter((part): part is string => !!part);
    this.details = [
      { id: 'first-name', label: 'First name', value: profile.firstName },
      { id: 'last-name', label: 'Last name', value: profile.lastName },
      { id: 'email', label: 'Email address', value: profile.email ?? '' },
      { id: 'employee-id', label: 'Employee ID', value: String(profile.employeeId) },
      { id: 'lan-id', label: 'Windows user name', value: profile.lanId ?? '' },
      { id: 'title', label: 'Job title', value: codeAndName(profile.titleCode, profile.titleName) },
      { id: 'department', label: 'Department', value: codeAndName(profile.departmentCode, profile.departmentName) },
      { id: 'sign-in-mode', label: 'Signed in with', value: profile.authenticationMode === 'Windows' ? 'Windows account' : 'InsidEdge ID' },
      { id: 'previous-sign-in', label: 'Previous sign-in', value: previousSignIn(profile) },
    ];
    this.phones = profile.phones.map(phoneDisplay);
  }
}

function previousSignIn(profile: Profile): string {
  const at = formatDateTime(profile.previousLoginAt);
  if (!at) return '';
  return profile.previousLoginIpAddress ? `${at} from ${profile.previousLoginIpAddress}` : at;
}
