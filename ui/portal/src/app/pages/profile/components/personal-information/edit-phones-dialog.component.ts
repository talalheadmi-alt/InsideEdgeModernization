import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { ApiProblem, ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ToastService } from '../../../../core/services/toast.service';
import { maxTrimmedLength, requiredValue } from '../../../../shared/components/form/dynamic-form/dynamic-form.models';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { ProfileApiService } from '../../services/profile-api.service';
import { Profile, ProfilePhone, UpdatePhoneRequest } from '../../models/profile.models';

/** Column sizes of emp_phone_num (the API checks them too). */
export const PHONE_NUMBER_MAX_LENGTH = 20;
export const PHONE_EXTENSION_MAX_LENGTH = 10;

export interface EditPhonesDialogData {
  phones: ProfilePhone[];
  /** Called when the dialog loads newer values (after a conflict), so the page behind it shows them too. */
  reloaded?: (profile: Profile) => void;
}

type PhoneField = 'number' | 'extension';
type PhoneForm = FormGroup<{ number: FormControl<string>; extension: FormControl<string> }>;
type PhonesForm = FormGroup<{ phones: FormArray<PhoneForm> }>;

const CONFLICT_MESSAGE =
  'Your phone numbers were changed somewhere else after you opened this window. Reload to see the current values, then make your changes again.';

/**
 * Maps the API's validation keys ("phones[0].Number") to form paths ("phones.2.number").
 * The request holds only the changed phones, so request index 0 may be form row 2.
 */
export function phoneErrorFieldMap(problem: ApiProblem, sentIndexes: readonly number[]): Record<string, string> {
  const map: Record<string, string> = {};
  for (const key of Object.keys(problem.errors ?? {})) {
    const match = /^phones\[(\d+)\]\.(number|extension)$/i.exec(key);
    const formIndex = match ? sentIndexes[Number(match[1])] : undefined;
    if (match && formIndex !== undefined) {
      map[key] = `phones.${formIndex}.${match[2].toLowerCase()}`;
    }
  }
  return map;
}

/** Changes the number and extension of the phones on the employee record. Closes with the updated profile. */
@Component({
  selector: 'app-edit-phones-dialog',
  imports: [ReactiveFormsModule, AlertComponent, ButtonComponent, DialogShellComponent, FormFieldComponent, InputDirective, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dialog-shell title="Edit phone numbers" description="Change the number or extension of the phones on your employee record.">
      <div class="space-y-5">
        @if (conflict()) {
          <app-alert variant="warning" title="Your phone numbers changed" [message]="conflict()!" data-testid="phones-conflict">
            <button app-button variant="outline" size="sm" type="button" className="mt-3" (click)="reload()" [disabled]="reloading()" data-testid="phones-reload">
              @if (reloading()) {
                <app-spinner size="sm" label="Reloading" />
              }
              Reload
            </button>
          </app-alert>
        }

        @if (formError()) {
          <app-alert variant="error" [message]="formError()!" data-testid="phones-error" />
        }

        <form id="edit-phones-form" [formGroup]="form()" (ngSubmit)="save()" novalidate>
          <div formArrayName="phones" class="space-y-5">
            @for (phone of phones(); track phone.phoneId; let i = $index) {
              <fieldset [formGroupName]="i" class="rounded-xl border border-gray-200 p-4 dark:border-gray-800">
                <legend class="px-1 text-sm font-semibold text-gray-800 dark:text-white/90">
                  {{ phone.typeName || phone.typeCode || 'Phone' }}
                </legend>
                <div class="grid grid-cols-1 gap-4 sm:grid-cols-3">
                  <app-form-field
                    class="sm:col-span-2"
                    label="Number"
                    [fieldId]="'phone-' + i + '-number'"
                    [required]="true"
                    [error]="fieldError(i, 'number')"
                  >
                    <input
                      app-input
                      [id]="'phone-' + i + '-number'"
                      type="tel"
                      formControlName="number"
                      autocomplete="tel"
                      [attr.maxlength]="numberMaxLength"
                      [error]="!!fieldError(i, 'number')"
                      [attr.aria-invalid]="fieldError(i, 'number') ? 'true' : null"
                    />
                  </app-form-field>
                  <app-form-field label="Extension" [fieldId]="'phone-' + i + '-extension'" [error]="fieldError(i, 'extension')">
                    <input
                      app-input
                      [id]="'phone-' + i + '-extension'"
                      type="text"
                      formControlName="extension"
                      autocomplete="off"
                      [attr.maxlength]="extensionMaxLength"
                      [error]="!!fieldError(i, 'extension')"
                      [attr.aria-invalid]="fieldError(i, 'extension') ? 'true' : null"
                    />
                  </app-form-field>
                </div>
              </fieldset>
            }
          </div>
        </form>
      </div>

      <div dialogFooter class="contents">
        <button app-button variant="outline" type="button" (click)="close()" [disabled]="saving()">Cancel</button>
        <button app-button type="submit" form="edit-phones-form" [disabled]="saving() || reloading()" data-testid="phones-save">
          @if (saving()) {
            <app-spinner size="sm" label="Saving" />
          }
          Save changes
        </button>
      </div>
    </app-dialog-shell>
  `,
})
export class EditPhonesDialogComponent {
  private readonly api = inject(ProfileApiService);
  private readonly toasts = inject(ToastService);
  private readonly dialogRef = inject<DialogRef<Profile>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly data = inject<EditPhonesDialogData>(DIALOG_DATA);

  readonly numberMaxLength = PHONE_NUMBER_MAX_LENGTH;
  readonly extensionMaxLength = PHONE_EXTENSION_MAX_LENGTH;

  readonly phones = signal<ProfilePhone[]>(this.data.phones);
  readonly form = signal<PhonesForm>(buildPhonesForm(this.data.phones));
  readonly saving = signal(false);
  readonly reloading = signal(false);
  readonly formError = signal<string | null>(null);
  /** Set when the saved values no longer match the database (409 or a removed phone). */
  readonly conflict = signal<string | null>(null);

  fieldError(index: number, field: PhoneField): string | null {
    const control = this.form().controls.phones.at(index)?.controls[field];
    if (!control || !control.invalid || !(control.touched || control.dirty)) return null;
    const fromServer = serverError(control);
    if (fromServer) return fromServer;
    if (control.errors?.['required']) return 'Enter the phone number.';
    if (control.errors?.['maxlength']) {
      return `Use at most ${field === 'number' ? PHONE_NUMBER_MAX_LENGTH : PHONE_EXTENSION_MAX_LENGTH} characters.`;
    }
    return 'This value is not valid.';
  }

  close(): void {
    this.dialogRef.close();
  }

  save(): void {
    if (this.saving() || this.reloading()) return;
    const form = this.form();
    if (form.invalid) {
      form.markAllAsTouched();
      return;
    }

    const phones = this.phones();
    const sentIndexes: number[] = [];
    const changes: UpdatePhoneRequest[] = [];
    form.controls.phones.getRawValue().forEach((value, index) => {
      const phone = phones[index];
      const number = value.number.trim();
      const extension = value.extension.trim() || null;
      if (number === phone.number && extension === (phone.extension || null)) return;
      sentIndexes.push(index);
      changes.push({ phoneId: phone.phoneId, number, extension, rowVersion: phone.rowVersion });
    });

    if (!changes.length) {
      this.dialogRef.close();
      return;
    }

    this.saving.set(true);
    this.formError.set(null);
    this.conflict.set(null);
    this.api
      .updatePhones({ phones: changes })
      .pipe(
        finalize(() => {
          this.saving.set(false);
          this.cdr.markForCheck();
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (profile) => {
          this.toasts.success('Your phone numbers were saved.');
          this.dialogRef.close(profile);
        },
        error: (error: unknown) => this.handleSaveError(toApiProblem(error), sentIndexes),
      });
  }

  /** Loads the current phones (discarding the edits) after a conflict. */
  reload(): void {
    if (this.reloading()) return;
    this.reloading.set(true);
    this.api
      .get()
      .pipe(
        finalize(() => {
          this.reloading.set(false);
          this.cdr.markForCheck();
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (profile) => {
          this.data.reloaded?.(profile);
          if (!profile.phones.length) {
            this.toasts.info('There are no phone numbers on your employee record any more.');
            this.dialogRef.close(profile);
            return;
          }
          this.phones.set(profile.phones);
          this.form.set(buildPhonesForm(profile.phones));
          this.conflict.set(null);
          this.formError.set(null);
        },
        error: (error: unknown) => {
          this.formError.set(problemMessage(toApiProblem(error), 'Your phone numbers could not be loaded. Try again.'));
        },
      });
  }

  private handleSaveError(problem: ApiProblem, sentIndexes: readonly number[]): void {
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const unmatched = applyProblemToForm(this.form(), problem, phoneErrorFieldMap(problem, sentIndexes));
      this.formError.set(unmatched.length ? unmatched.join(' ') : null);
      return;
    }
    if (problem.code === ProblemCodes.concurrencyConflict) {
      this.conflict.set(CONFLICT_MESSAGE);
      return;
    }
    if (problem.status === 404) {
      this.conflict.set(`${problem.detail || 'A phone number was removed from your employee record.'} Reload to see the current values.`);
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'Your phone numbers could not be saved. Try again.') + reference);
  }
}

function buildPhonesForm(phones: readonly ProfilePhone[]): PhonesForm {
  return new FormGroup({
    phones: new FormArray(
      phones.map(
        (phone): PhoneForm =>
          new FormGroup({
            number: new FormControl(phone.number, {
              nonNullable: true,
              validators: [requiredValue, maxTrimmedLength(PHONE_NUMBER_MAX_LENGTH)],
            }),
            extension: new FormControl(phone.extension ?? '', {
              nonNullable: true,
              validators: [maxTrimmedLength(PHONE_EXTENSION_MAX_LENGTH)],
            }),
          }),
      ),
    ),
  });
}
