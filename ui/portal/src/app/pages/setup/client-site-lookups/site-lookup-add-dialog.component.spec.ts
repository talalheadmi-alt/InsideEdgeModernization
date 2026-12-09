import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { TestBed } from '@angular/core/testing';
import { SiteLookupAddDialogComponent } from './site-lookup-add-dialog.component';

describe('SiteLookupAddDialogComponent', () => {
  let close: jasmine.Spy;

  function render(): { component: SiteLookupAddDialogComponent; element: HTMLElement } {
    close = jasmine.createSpy('close');
    TestBed.configureTestingModule({
      imports: [SiteLookupAddDialogComponent],
      providers: [
        { provide: DialogRef, useValue: { close } },
        {
          provide: DIALOG_DATA,
          useValue: { label: 'Site Status', available: [{ code: 'CR', description: 'CRITICAL', defaultInd: 'N' }, { code: 'W', description: 'WATCH', defaultInd: 'N' }] },
        },
      ],
    });
    const fixture = TestBed.createComponent(SiteLookupAddDialogComponent);
    fixture.detectChanges();
    return { component: fixture.componentInstance, element: fixture.nativeElement as HTMLElement };
  }

  it('filters the available codes and returns the picked ones', () => {
    const { component } = render();
    component.filterText.set('watch');
    expect(component.visible().map((c) => c.code)).toEqual(['W']);
    component.toggle('W', true);
    component.dialogRef.close(component.picked());
    expect(close).toHaveBeenCalledWith(['W']);
  });

  it('selects every code like the legacy "copy all"', () => {
    const { component, element } = render();
    component.pickAll();
    expect(component.picked()).toEqual(['CR', 'W']);
    expect(element.textContent).toContain('Add Site Status Codes');
  });
});
