import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LaborCodeCommentsDialogComponent, LaborCodeCommentsDialogData } from './labor-code-comments-dialog.component';

describe('LaborCodeCommentsDialogComponent', () => {
  let fixture: ComponentFixture<LaborCodeCommentsDialogComponent>;
  let close: jasmine.Spy;

  function render(data: LaborCodeCommentsDialogData): HTMLElement {
    close = jasmine.createSpy('close');
    TestBed.configureTestingModule({
      imports: [LaborCodeCommentsDialogComponent],
      providers: [
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
      ],
    });
    fixture = TestBed.createComponent(LaborCodeCommentsDialogComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('hands the comments back with Ok, at most 255 characters (legacy PopupComments)', () => {
    const element = render({ comments: 'Call first.', readOnly: false });
    const text = element.querySelector('[data-testid="labor-comments-text"]') as HTMLTextAreaElement;
    expect(text.value).toBe('Call first.');
    text.value = 'x'.repeat(300);
    text.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="labor-comments-remaining"]')!.textContent).toContain('0 characters left');
    (element.querySelector('[data-testid="labor-comments-ok"]') as HTMLButtonElement).click();
    expect(close).toHaveBeenCalledWith('x'.repeat(255));
  });

  it('keeps the old comments with Cancel', () => {
    const element = render({ comments: 'Call first.', readOnly: false });
    (element.querySelector('[data-testid="labor-comments-cancel"]') as HTMLButtonElement).click();
    expect(close).toHaveBeenCalledWith();
  });

  it('only shows the comments without Update', () => {
    const element = render({ comments: 'Call first.', readOnly: true });
    expect((element.querySelector('[data-testid="labor-comments-text"]') as HTMLTextAreaElement).readOnly).toBeTrue();
    expect(element.querySelector('[data-testid="labor-comments-ok"]')).toBeNull();
    (element.querySelector('[data-testid="labor-comments-close"]') as HTMLButtonElement).click();
    expect(close).toHaveBeenCalledWith();
  });
});
