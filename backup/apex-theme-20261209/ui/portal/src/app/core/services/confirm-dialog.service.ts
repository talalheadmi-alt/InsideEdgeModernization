import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ConfirmDialogComponent, ConfirmOptions } from '../../shared/components/ui/confirm-dialog/confirm-dialog.component';
import { DialogService } from './dialog.service';

/** Asks the user to confirm an action. Emits true when confirmed, false when cancelled or dismissed. */
@Injectable({ providedIn: 'root' })
export class ConfirmDialogService {
  private readonly dialogs = inject(DialogService);

  confirm(options: ConfirmOptions): Observable<boolean> {
    return this.dialogs
      .open<boolean, ConfirmOptions>(ConfirmDialogComponent, {
        data: options,
        size: 'sm',
        role: 'alertdialog',
        ariaLabel: options.title,
      })
      .closed.pipe(map((result) => result === true));
  }
}
