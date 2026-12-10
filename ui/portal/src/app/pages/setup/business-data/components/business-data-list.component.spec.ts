import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BusinessDataRow, CONFIRM_SAVE_TEXT, CONFIRM_SAVE_TITLE, ENTER_NODE_NAME, SAVED_TEXT } from '../models/business-data.models';
import { BusinessDataApiService } from '../services/business-data-api.service';
import { BusinessDataListComponent, firstRowError } from './business-data-list.component';

const row = (displayMember: string, valueMember: string): BusinessDataRow => ({ seqNum: '', displayMember, valueMember, comment: '' });

describe('BusinessDataListComponent', () => {
  let fixture: ComponentFixture<BusinessDataListComponent>;
  let component: BusinessDataListComponent;
  let api: jasmine.SpyObj<BusinessDataApiService>;
  let confirmations: jasmine.SpyObj<ConfirmDialogService>;
  let toasts: jasmine.SpyObj<ToastService>;

  async function create(level: 'View' | 'Update'): Promise<void> {
    api = jasmine.createSpyObj<BusinessDataApiService>('BusinessDataApiService', ['roots', 'root', 'save']);
    api.roots.and.returnValue(of([{ name: 'ZETA', rowCount: 1 }, { name: 'ALPHA', rowCount: 0 }]));
    api.root.and.callFake((name: string) => of({ name, rows: name === 'ZETA' ? [row('One', '1')] : [] }));
    api.save.and.callFake((name: string, rows: BusinessDataRow[]) => of({ name, rows }));
    confirmations = jasmine.createSpyObj<ConfirmDialogService>('ConfirmDialogService', ['confirm']);
    confirmations.confirm.and.returnValue(of(true));
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success']);
    await TestBed.configureTestingModule({
      imports: [BusinessDataListComponent],
      providers: [
        { provide: BusinessDataApiService, useValue: api },
        { provide: ConfirmDialogService, useValue: confirmations },
        { provide: ToastService, useValue: toasts },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(BusinessDataListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  const element = () => fixture.nativeElement as HTMLElement;
  const click = (testId: string) => {
    (element().querySelector(`[data-testid="${testId}"]`) as HTMLButtonElement).click();
    fixture.detectChanges();
  };

  afterEach(() => fixture.destroy());

  it('lists the roots in file order and selects the first', async () => {
    await create('Update');
    expect(component.rootOptions().map((o) => o.value)).toEqual(['ZETA', 'ALPHA']);
    expect(component.selected()).toBe('ZETA');
  });

  it('shows the four legacy columns in order', async () => {
    await create('Update');
    const headers = Array.from(element().querySelectorAll('th')).map((th) => th.textContent?.trim());
    expect(headers.slice(0, 4)).toEqual(['Seq Num', 'Display Member', 'Value Member', 'Comment']);
  });

  it('Add Value appends a blank row and a row can be removed', async () => {
    await create('Update');
    click('add-value');
    expect(component.rows().length).toBe(2);
    expect(component.rows()[1]).toEqual(row('', ''));
    click('remove-row-0');
    expect(component.rows().length).toBe(1);
  });

  it('reports the legacy messages with a 0-based row index', () => {
    expect(firstRowError([row('a', 'b'), row('', 'x')])).toBe('Please Enter Display Member in row 1');
    expect(firstRowError([row('a', ''), row('', '')])).toBe('Please Enter Value Member in row 0');
    expect(firstRowError([row('a', 'b')])).toBeNull();
  });

  it('does not save and shows the message when a row is incomplete', async () => {
    await create('Update');
    click('add-value');
    click('business-data-save');
    expect(component.error()).toBe('Please Enter Display Member in row 1');
    expect(confirmations.confirm).not.toHaveBeenCalled();
  });

  it('does not save when the confirmation is answered No', async () => {
    await create('Update');
    click('add-value');
    component.setCell(1, 'displayMember', 'Two');
    component.setCell(1, 'valueMember', '2');
    confirmations.confirm.and.returnValue(of(false));
    component.save();
    expect(confirmations.confirm).toHaveBeenCalledWith(jasmine.objectContaining({ title: CONFIRM_SAVE_TITLE, message: CONFIRM_SAVE_TEXT }));
    expect(api.save).not.toHaveBeenCalled();
  });

  it('saves the changed root, toasts and reloads when the confirmation is answered Yes', async () => {
    await create('Update');
    click('add-value');
    component.setCell(1, 'displayMember', 'Two');
    component.setCell(1, 'valueMember', '2');
    component.save();
    expect(api.save).toHaveBeenCalledOnceWith('ZETA', [row('One', '1'), row('Two', '2')]);
    expect(toasts.success).toHaveBeenCalledWith(SAVED_TEXT);
    expect(api.roots).toHaveBeenCalledTimes(2);
  });

  it('Add Node rejects an empty name, a duplicate and an invalid name', async () => {
    await create('Update');
    component.addNode();
    expect(component.nodeError()).toBe(ENTER_NODE_NAME);
    component.nodeName.set(' zeta ');
    component.addNode();
    expect(component.nodeError()).toContain('already exists');
    component.nodeName.set('bad name');
    component.addNode();
    expect(component.nodeError()).toContain('not a valid node name');
    expect(component.roots().length).toBe(2);
  });

  it('Add Node adds an empty root and selects it', async () => {
    await create('Update');
    component.nodeName.set(' NEWROOT ');
    component.addNode();
    expect(component.roots().map((r) => r.name)).toEqual(['ZETA', 'ALPHA', 'NEWROOT']);
    expect(component.selected()).toBe('NEWROOT');
    expect(component.rows()).toEqual([]);
  });

  it('hides every edit control from a read-only user', async () => {
    await create('View');
    for (const id of ['add-value', 'business-data-save', 'add-node', 'node-name', 'remove-row-0']) {
      expect(element().querySelector(`[data-testid="${id}"]`)).toBeNull();
    }
    component.addValue();
    expect(component.rows().length).toBe(1);
  });
});
