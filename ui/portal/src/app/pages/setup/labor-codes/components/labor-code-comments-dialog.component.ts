import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';

/** Legacy PopupComments "LaborCodesandRates": comments.MaxLength (the column size). */
export const LABOR_CODE_COMMENTS_MAX_LENGTH = 255;

export interface LaborCodeCommentsDialogData {
  comments: string;
  /** Legacy Mode "V" without the Update permission: the comments are shown only. */
  readOnly: boolean;
}

/**
 * Labor Codes Comments popup (legacy CommonScreens\PopupComments.cs for LaborCodesandRates): one text of at most 255
 * characters. Ok hands the text back to the form, which saves it with the labor code; Cancel keeps the old text.
 */
@Component({
  selector: 'app-labor-code-comments-dialog',
  imports: [ButtonComponent, DialogShellComponent, TextareaDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './labor-code-comments-dialog.component.html',
})
export class LaborCodeCommentsDialogComponent {
  private readonly dialogRef = inject<DialogRef<string>>(DialogRef);
  readonly data = inject<LaborCodeCommentsDialogData>(DIALOG_DATA);
  readonly maxLength = LABOR_CODE_COMMENTS_MAX_LENGTH;
  readonly text = signal((this.data.comments ?? '').slice(0, LABOR_CODE_COMMENTS_MAX_LENGTH));
  readonly remaining = computed(() => this.maxLength - this.text().length);

  onInput(event: Event): void {
    this.text.set((event.target as HTMLTextAreaElement).value.slice(0, this.maxLength));
  }

  ok(): void {
    if (this.data.readOnly) {
      this.dialogRef.close();
      return;
    }
    this.dialogRef.close(this.text());
  }

  cancel(): void {
    this.dialogRef.close();
  }
}
