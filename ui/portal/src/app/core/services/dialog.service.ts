import { Dialog, DialogRef } from '@angular/cdk/dialog';
import { ComponentType } from '@angular/cdk/portal';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export type DialogSize = 'sm' | 'md' | 'lg' | 'xl';

export interface DialogOptions<D> {
  data?: D;
  size?: DialogSize;
  /** Read by screen readers when the dialog opens. */
  ariaLabel?: string;
  role?: 'dialog' | 'alertdialog';
  /** Keep the dialog open on Escape and backdrop clicks. */
  disableClose?: boolean;
}

export interface DialogHandle<R> {
  readonly closed: Observable<R | undefined>;
  close(result?: R): void;
}

const MAX_WIDTHS: Record<DialogSize, string> = {
  sm: 'min(28rem, calc(100vw - 2rem))',
  md: 'min(36rem, calc(100vw - 2rem))',
  lg: 'min(48rem, calc(100vw - 2rem))',
  xl: 'min(64rem, calc(100vw - 2rem))',
};

/**
 * Opens modal dialogs (focus trap, Escape, aria-modal, scroll lock, focus restored on close).
 * Built on @angular/cdk/dialog; pages depend on this service only. Dialog components inject
 * `DialogRef` and `DIALOG_DATA` from @angular/cdk/dialog.
 */
@Injectable({ providedIn: 'root' })
export class DialogService {
  private readonly dialog = inject(Dialog);

  open<R = unknown, D = unknown, C = unknown>(component: ComponentType<C>, options: DialogOptions<D> = {}): DialogHandle<R> {
    const ref: DialogRef<R, C> = this.dialog.open<R, D, C>(component, {
      data: options.data,
      role: options.role ?? 'dialog',
      ariaModal: true,
      ariaLabel: options.ariaLabel ?? null,
      autoFocus: 'first-tabbable',
      restoreFocus: true,
      closeOnNavigation: true,
      disableClose: options.disableClose ?? false,
      hasBackdrop: true,
      backdropClass: ['bg-black/50', 'backdrop-blur-xs'],
      panelClass: ['ie-dialog-panel'],
      width: '100%',
      maxWidth: MAX_WIDTHS[options.size ?? 'md'],
    });
    return { closed: ref.closed, close: (result?: R) => ref.close(result) };
  }

  closeAll(): void {
    this.dialog.closeAll();
  }
}
