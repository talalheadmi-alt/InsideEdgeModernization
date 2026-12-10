import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { COMMENT_REQUIRED, MEMO_CODE_REQUIRED, ProductCommentsDialogComponent, ProductCommentsDialogData } from './product-comments-dialog.component';
import { ProductsApiService } from './products-api.service';
import { ProductCommentDto } from './products.models';

const COMMENT: ProductCommentDto = {
  commentKey: '20170315104242653',
  commentDt: '2017-03-15T10:42:42.653',
  commentTypeCd: 'PROD-PCK',
  commentTypeDesc: 'PICKING TICKET REPORT',
  comments: 'PICK FROM BIN 4',
  lastUpdatedBy: '13082 - SMITH, ANN',
  lastUpdateDt: '2017-03-15T10:42:42.653',
  rowVersion: 'AAAAAAAAB9E=',
};

describe('ProductCommentsDialogComponent', () => {
  let fixture: ComponentFixture<ProductCommentsDialogComponent>;
  let component: ProductCommentsDialogComponent;
  let api: jasmine.SpyObj<ProductsApiService>;
  let confirmed: boolean;

  function render(permission: ProductCommentsDialogData['permission'] = 'Update'): HTMLElement {
    TestBed.configureTestingModule({
      imports: [ProductCommentsDialogComponent],
      providers: [
        { provide: ProductsApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: { productKey: 5, productId: '2200-37300-102', productDesc: 'HEADSET', permission } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(confirmed) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(ProductCommentsDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    confirmed = true;
    api = jasmine.createSpyObj<ProductsApiService>('ProductsApiService', ['comments', 'memoCodes', 'addComment', 'deleteComment']);
    api.comments.and.returnValue(of([COMMENT]));
    api.memoCodes.and.returnValue(
      of([
        { code: 'PROD-PCK', description: 'PICKING TICKET REPORT' },
        { code: 'PROD-STA', description: 'STAGING TICKET REPORT' },
      ]),
    );
    api.addComment.and.returnValue(of([COMMENT, { ...COMMENT, commentKey: '20261209100000000', comments: 'STAGE FIRST' }]));
    api.deleteComment.and.returnValue(of(undefined));
  });

  it('lists the comments with the legacy dates', () => {
    const element = render();
    expect(element.querySelectorAll('[data-testid="product-comment-row"]').length).toBe(1);
    expect(element.textContent).toContain('PICK FROM BIN 4');
    expect(element.textContent).toContain('03/15/2017');
    expect(element.textContent).toContain('03/15/2017 10:42 AM');
    expect(component.memoOptions()).toEqual([
      { value: 'PROD-PCK', label: 'PROD-PCK - PICKING TICKET REPORT' },
      { value: 'PROD-STA', label: 'PROD-STA - STAGING TICKET REPORT' },
    ]);
  });

  it('needs a memo code and a comment (legacy 2032 and 17)', () => {
    render();
    component.add();
    expect(component.error()).toBe(MEMO_CODE_REQUIRED);
    component.setMemoCode('PROD-STA');
    component.add();
    expect(component.error()).toBe(COMMENT_REQUIRED);
    expect(api.addComment).not.toHaveBeenCalled();
  });

  it('adds a comment, without the characters < and >, and shows the saved list', () => {
    render();
    component.setMemoCode('PROD-STA');
    const input = document.createElement('textarea');
    input.value = 'STAGE <FIRST>';
    component.onComment({ target: input } as unknown as Event);
    expect(component.comment()).toBe('STAGE FIRST');
    component.add();
    expect(api.addComment).toHaveBeenCalledWith(5, { commentTypeCd: 'PROD-STA', comments: 'STAGE FIRST' });
    expect(component.rows().length).toBe(2);
    expect(component.comment()).toBe('');
  });

  it('deletes a comment after the confirmation with its row version', () => {
    render();
    component.remove(COMMENT);
    expect(api.deleteComment).toHaveBeenCalledWith(5, COMMENT.commentKey, COMMENT.rowVersion);
    expect(api.comments).toHaveBeenCalledTimes(2);

    confirmed = false;
    api.deleteComment.calls.reset();
    component.remove(COMMENT);
    expect(api.deleteComment).not.toHaveBeenCalled();
  });

  it('keeps the conflict message after reloading the list', () => {
    api.deleteComment.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render();
    component.remove(COMMENT);
    expect(component.error()).toBe('The comment was changed by another user. The list was reloaded.');
  });

  it('is read-only with the View permission', () => {
    const element = render('View');
    expect(api.memoCodes).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="product-comment-add"]')).toBeNull();
    expect(element.querySelector('[data-testid="product-comment-delete"]')).toBeNull();
  });
});
