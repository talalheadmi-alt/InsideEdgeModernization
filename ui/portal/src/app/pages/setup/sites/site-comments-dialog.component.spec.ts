import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  COMMENT_SAVED_MESSAGE,
  DELETE_COMMENT_MESSAGE,
  SiteCommentsDialogComponent,
  SiteCommentsDialogData,
  removeCommentCharacters,
} from './site-comments-dialog.component';
import { SitesApiService } from './sites-api.service';
import { SiteCommentDto } from './sites.models';

const STORED: SiteCommentDto = {
  siteId: 645124,
  comments: 'Gate code 1234',
  lastUpdateUserId: 7,
  lastUpdateUserName: '7 - Doe, Jane',
  lastUpdateDt: '2026-09-28T14:05:00',
  rowVersion: 'AAAAAAAAB9M=',
};

describe('SiteCommentsDialogComponent', () => {
  let fixture: ComponentFixture<SiteCommentsDialogComponent>;
  let component: SiteCommentsDialogComponent;
  let api: jasmine.SpyObj<SitesApiService>;
  let toasts: jasmine.SpyObj<ToastService>;
  let confirm: jasmine.Spy;
  let close: jasmine.Spy;

  function render(data: SiteCommentsDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [SiteCommentsDialogComponent],
      providers: [
        { provide: SitesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: toasts },
      ],
    });
    fixture = TestBed.createComponent(SiteCommentsDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function byTestId(element: HTMLElement, id: string): HTMLElement | null {
    return element.querySelector(`[data-testid="${id}"]`);
  }

  function type(element: HTMLElement, text: string): HTMLTextAreaElement {
    const box = byTestId(element, 'site-comments-text') as HTMLTextAreaElement;
    box.value = text;
    box.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    return box;
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<SitesApiService>('SitesApiService', ['comment', 'saveComment', 'deleteComment']);
    api.comment.and.returnValue(of(STORED));
    api.saveComment.and.returnValue(of({ ...STORED, comments: 'Call first', rowVersion: 'AAAAAAAAB9Q=' }));
    api.deleteComment.and.returnValue(of(undefined));
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success', 'warning', 'error']);
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    close = jasmine.createSpy('close');
  });

  it('shows the Site ID, the comment and who changed it last (legacy LoadingValue)', () => {
    const element = render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    expect(api.comment).toHaveBeenCalledWith(645124);
    expect(component.title).toBe('Site Comments of 645124 - TCS');
    expect(byTestId(element, 'site-comments-site-id')!.textContent!.trim()).toBe('645124');
    expect((byTestId(element, 'site-comments-text') as HTMLTextAreaElement).value).toBe('Gate code 1234');
    expect(byTestId(element, 'site-comments-updated-by')!.textContent!.trim()).toBe('7 - Doe, Jane');
    expect(byTestId(element, 'site-comments-updated-at')!.textContent!.trim()).toBe('09/28/2026 02:05 PM');
    expect(byTestId(element, 'site-comments-new')).toBeNull();
    expect(byTestId(element, 'site-comments-delete')).not.toBeNull();
    expect((byTestId(element, 'site-comments-save') as HTMLButtonElement).disabled).toBeTrue();
  });

  it('saves a changed comment trimmed with the row version it read and stays open', () => {
    const element = render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    type(element, '  Call first  ');
    expect((byTestId(element, 'site-comments-save') as HTMLButtonElement).disabled).toBeFalse();
    component.save();
    expect(api.saveComment).toHaveBeenCalledWith(645124, { comments: 'Call first', rowVersion: 'AAAAAAAAB9M=' });
    expect(toasts.success).toHaveBeenCalledWith(COMMENT_SAVED_MESSAGE);
    expect(component.record()!.rowVersion).toBe('AAAAAAAAB9Q=');
    expect(component.form.dirty).toBeFalse();
    expect(close).not.toHaveBeenCalled();
  });

  it('starts a site without a comment read-only until New, then adds the first comment (legacy btnNew_Click)', () => {
    api.comment.and.returnValue(of({ siteId: 645124 }));
    const element = render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    const box = byTestId(element, 'site-comments-text') as HTMLTextAreaElement;
    expect(box.readOnly).toBeTrue();
    expect(byTestId(element, 'site-comments-empty')).not.toBeNull();
    expect(byTestId(element, 'site-comments-delete')).toBeNull();
    expect(byTestId(element, 'site-comments-save')).toBeNull();
    (byTestId(element, 'site-comments-new') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(box.readOnly).toBeFalse();
    expect(byTestId(element, 'site-comments-new')).toBeNull();
    type(element, 'Call first');
    component.save();
    expect(api.saveComment).toHaveBeenCalledWith(645124, { comments: 'Call first', rowVersion: null });
  });

  it('refuses an empty comment and removes the characters < and > as they are typed', () => {
    const element = render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    type(element, '   ');
    component.save();
    fixture.detectChanges();
    expect(api.saveComment).not.toHaveBeenCalled();
    expect(component.commentError()).toBe('Comments is required.');
    expect(element.textContent).toContain('Comments is required.');
    const box = type(element, 'a <b> c');
    expect(box.value).toBe('a b c');
    expect(component.form.controls.comments.value).toBe('a b c');
    expect(removeCommentCharacters('<<x>>')).toBe('x');
  });

  it('deletes the comment after the confirmation and reloads it', () => {
    render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    api.comment.and.returnValue(of({ siteId: 645124 }));
    component.remove();
    expect(confirm.calls.mostRecent().args[0].message).toBe(DELETE_COMMENT_MESSAGE);
    expect(api.deleteComment).toHaveBeenCalledWith(645124);
    expect(api.comment).toHaveBeenCalledTimes(2);
    expect(component.hasComment()).toBeFalse();
  });

  it('shows a change made by another user and the reason of a refused save', () => {
    const element = render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    type(element, 'Call first');
    api.saveComment.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    component.save();
    expect(component.conflict()).toBeTrue();
    api.saveComment.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'site.locked', detail: 'This site is locked. Unlock it before changing its comments.' } })),
    );
    component.save();
    expect(component.error()).toBe('This site is locked. Unlock it before changing its comments.');
  });

  it('is read-only with View or for a locked site (legacy GetFormMode)', () => {
    const element = render({ siteId: 645124, siteName: 'TCS', permission: 'View' });
    expect((byTestId(element, 'site-comments-text') as HTMLTextAreaElement).readOnly).toBeTrue();
    expect(byTestId(element, 'site-comments-new')).toBeNull();
    expect(byTestId(element, 'site-comments-delete')).toBeNull();
    expect(byTestId(element, 'site-comments-save')).toBeNull();
    component.save();
    component.remove();
    expect(api.saveComment).not.toHaveBeenCalled();
    expect(api.deleteComment).not.toHaveBeenCalled();
    component.requestClose();
    expect(close).toHaveBeenCalled();
  });

  it('asks before closing with unsaved text', () => {
    const element = render({ siteId: 645124, siteName: 'TCS', permission: 'Update' });
    type(element, 'Call first');
    confirm.and.returnValue(of(false));
    component.requestClose();
    expect(close).not.toHaveBeenCalled();
    confirm.and.returnValue(of(true));
    component.requestClose();
    expect(close).toHaveBeenCalled();
  });
});
