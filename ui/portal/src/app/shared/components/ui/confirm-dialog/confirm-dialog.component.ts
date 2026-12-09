import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ButtonComponent } from '../button/button.component';
import { DialogShellComponent } from '../dialog-shell/dialog-shell.component';

export interface ConfirmOptions {
  title: string;
  message: string;
  confirmLabel?: string;
  cancelLabel?: string;
  /** `danger` shows a red confirm button. */
  tone?: 'default' | 'danger';
}

/** Yes/no question. Closes with true when confirmed. */
@Component({
  selector: 'app-confirm-dialog',
  imports: [ButtonComponent, DialogShellComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dialog-shell [title]="options.title">
      <p class="text-sm text-gray-600 dark:text-gray-300" data-testid="confirm-message">{{ options.message }}</p>
      <div dialogFooter class="contents">
        <button app-button variant="outline" type="button" (click)="answer(false)" data-testid="confirm-cancel">
          {{ options.cancelLabel || 'Cancel' }}
        </button>
        <button
          app-button
          type="button"
          [variant]="options.tone === 'danger' ? 'destructive' : 'default'"
          (click)="answer(true)"
          data-testid="confirm-ok"
        >
          {{ options.confirmLabel || 'Confirm' }}
        </button>
      </div>
    </app-dialog-shell>
  `,
})
export class ConfirmDialogComponent {
  private readonly dialogRef = inject<DialogRef<boolean>>(DialogRef);
  readonly options = inject<ConfirmOptions>(DIALOG_DATA);

  answer(confirmed: boolean): void {
    this.dialogRef.close(confirmed);
  }
}
