import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SiteLookupCode } from '../models/client-site-lookups.models';

export interface SiteLookupAddDialogData {
  /** "Site Status" or "Site Type". */
  label: string;
  /** Codes the client does not use yet (the legacy left-hand list). */
  available: SiteLookupCode[];
}

/** Picks codes to add to the client (legacy "copy right" / "copy all right" buttons). Returns the picked codes. */
@Component({
  selector: 'app-site-lookup-add-dialog',
  imports: [ButtonComponent, DialogShellComponent, InputDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dialog-shell [title]="'Add ' + data.label + ' Codes'" description="Select the codes this client uses." (closeRequest)="dialogRef.close()">
      <div class="space-y-4">
        <input app-input type="search" placeholder="Filter" aria-label="Filter codes" (input)="filterText.set($any($event.target).value)" data-testid="add-filter" />
        <div class="flex items-center justify-between text-sm text-gray-600 dark:text-gray-400">
          <span>{{ picked().length }} selected</span>
          <button app-button variant="outline" size="sm" type="button" (click)="pickAll()" data-testid="add-all">Select all</button>
        </div>
        <div class="custom-scrollbar max-h-80 space-y-1 overflow-y-auto">
          @for (item of visible(); track item.code) {
            <label class="flex items-center gap-3 rounded-lg px-2 py-1.5 text-sm text-gray-700 hover:bg-gray-100 dark:text-gray-300 dark:hover:bg-white/[0.04]">
              <input type="checkbox" class="size-4 rounded border-gray-300 dark:border-gray-700" [checked]="picked().includes(item.code)" (change)="toggle(item.code, $any($event.target).checked)" />
              <span class="w-12 font-medium">{{ item.code }}</span>
              <span>{{ item.description }}</span>
            </label>
          } @empty {
            <p class="text-sm text-gray-500 dark:text-gray-400">Every code is already assigned.</p>
          }
        </div>
      </div>
      <div dialogFooter class="contents">
        <button app-button variant="outline" type="button" (click)="dialogRef.close()" data-testid="add-cancel">Cancel</button>
        <button app-button type="button" [disabled]="!picked().length" (click)="dialogRef.close(picked())" data-testid="add-confirm">Add</button>
      </div>
    </app-dialog-shell>
  `,
})
export class SiteLookupAddDialogComponent {
  readonly dialogRef = inject<DialogRef<string[]>>(DialogRef);
  readonly data = inject<SiteLookupAddDialogData>(DIALOG_DATA);
  readonly filterText = signal('');
  readonly picked = signal<string[]>([]);
  readonly visible = computed(() => {
    const text = this.filterText().trim().toUpperCase();
    return this.data.available.filter((item) => !text || item.code.toUpperCase().includes(text) || item.description.toUpperCase().includes(text));
  });

  toggle(code: string, checked: boolean): void {
    const without = this.picked().filter((c) => c !== code);
    this.picked.set(checked ? [...without, code] : without);
  }

  pickAll(): void {
    this.picked.set(this.data.available.map((item) => item.code));
  }
}
