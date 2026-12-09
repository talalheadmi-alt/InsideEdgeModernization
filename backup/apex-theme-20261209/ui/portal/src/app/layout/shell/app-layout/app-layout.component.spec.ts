import { TestBed } from '@angular/core/testing';
import { DialogService } from '../../../core/services/dialog.service';
import { AppLayoutComponent } from './app-layout.component';

describe('AppLayoutComponent', () => {
  it('closes open dialogs when the signed-in shell is left (sign-out, session ended)', () => {
    const closeAll = jasmine.createSpy('closeAll');
    TestBed.configureTestingModule({
      imports: [AppLayoutComponent],
      providers: [{ provide: DialogService, useValue: { closeAll } }],
    });
    TestBed.overrideComponent(AppLayoutComponent, { set: { imports: [], template: '' } });
    const fixture = TestBed.createComponent(AppLayoutComponent);
    fixture.detectChanges();

    fixture.destroy();

    expect(closeAll).toHaveBeenCalled();
  });
});
