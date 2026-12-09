import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ApplicationRef, Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ConfirmDialogService } from './confirm-dialog.service';
import { DialogService } from './dialog.service';

@Component({
  template: `<p class="probe-text">{{ data.text }}</p><button type="button" class="probe-close" (click)="ref.close('done')">Close</button>`,
})
class ProbeDialogComponent {
  readonly ref = inject<DialogRef<string>>(DialogRef);
  readonly data = inject<{ text: string }>(DIALOG_DATA);
}

describe('DialogService', () => {
  function render(): void {
    TestBed.inject(ApplicationRef).tick();
  }

  afterEach(() => TestBed.inject(DialogService).closeAll());

  it('opens a modal dialog with the data and returns its result', () => {
    const dialogs = TestBed.inject(DialogService);
    let result: string | undefined = 'none';
    dialogs
      .open<string, { text: string }>(ProbeDialogComponent, { data: { text: 'Hello' }, ariaLabel: 'Probe dialog', size: 'sm' })
      .closed.subscribe((value) => (result = value));
    render();

    const container = document.querySelector('[role="dialog"]')!;
    expect(container.getAttribute('aria-modal')).toBe('true');
    expect(container.getAttribute('aria-label')).toBe('Probe dialog');
    expect(document.querySelector('.probe-text')!.textContent).toBe('Hello');

    document.querySelector<HTMLButtonElement>('.probe-close')!.click();
    expect(result).toBe('done');
    expect(document.querySelector('.probe-text')).toBeNull();
  });

  it('closes every dialog', () => {
    const dialogs = TestBed.inject(DialogService);
    let closed = 0;
    dialogs.open(ProbeDialogComponent, { data: { text: 'A' } }).closed.subscribe(() => closed++);
    dialogs.open(ProbeDialogComponent, { data: { text: 'B' } }).closed.subscribe(() => closed++);
    render();

    dialogs.closeAll();
    expect(closed).toBe(2);
  });
});

describe('ConfirmDialogService', () => {
  function answer(testId: 'confirm-ok' | 'confirm-cancel'): boolean | undefined {
    let result: boolean | undefined;
    TestBed.inject(ConfirmDialogService)
      .confirm({ title: 'Delete record?', message: 'This cannot be undone.', confirmLabel: 'Delete', tone: 'danger' })
      .subscribe((value) => (result = value));
    TestBed.inject(ApplicationRef).tick();

    expect(document.querySelector('[role="alertdialog"]')).not.toBeNull();
    expect(document.querySelector('[data-testid="confirm-message"]')!.textContent).toContain('This cannot be undone.');
    document.querySelector<HTMLButtonElement>(`[data-testid="${testId}"]`)!.click();
    return result;
  }

  afterEach(() => TestBed.inject(DialogService).closeAll());

  it('emits true when confirmed', () => {
    expect(answer('confirm-ok')).toBeTrue();
  });

  it('emits false when cancelled', () => {
    expect(answer('confirm-cancel')).toBeFalse();
  });

  it('emits false when dismissed', () => {
    let result: boolean | undefined;
    TestBed.inject(ConfirmDialogService)
      .confirm({ title: 'Sure?', message: 'Really?' })
      .subscribe((value) => (result = value));
    TestBed.inject(DialogService).closeAll();

    expect(result).toBeFalse();
  });
});
