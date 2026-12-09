import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PaginationComponent, pageItems } from './pagination.component';

describe('pageItems', () => {
  it('shows every page when there are few', () => {
    expect(pageItems(1, 5)).toEqual([1, 2, 3, 4, 5]);
  });

  it('uses ellipses around the current page', () => {
    expect(pageItems(1, 20)).toEqual([1, 2, 3, 4, 5, 'ellipsis-end', 20]);
    expect(pageItems(10, 20)).toEqual([1, 'ellipsis-start', 9, 10, 11, 'ellipsis-end', 20]);
    expect(pageItems(19, 20)).toEqual([1, 'ellipsis-start', 16, 17, 18, 19, 20]);
  });
});

describe('PaginationComponent', () => {
  let fixture: ComponentFixture<PaginationComponent>;
  let element: HTMLElement;
  let pages: number[];
  let sizes: number[];

  beforeEach(() => {
    fixture = TestBed.createComponent(PaginationComponent);
    fixture.componentRef.setInput('page', 2);
    fixture.componentRef.setInput('pageSize', 25);
    fixture.componentRef.setInput('totalCount', 60);
    pages = [];
    sizes = [];
    fixture.componentInstance.pageChange.subscribe((page) => pages.push(page));
    fixture.componentInstance.pageSizeChange.subscribe((size) => sizes.push(size));
    element = fixture.nativeElement;
    fixture.detectChanges();
  });

  it('summarizes the rows shown', () => {
    expect(element.querySelector('[data-testid="pagination-summary"]')!.textContent).toContain('Showing 26-50 of 60');
    expect(element.querySelector('[aria-current="page"]')!.textContent!.trim()).toBe('2');
  });

  it('moves between pages', () => {
    element.querySelector<HTMLButtonElement>('[aria-label="Next page"]')!.click();
    element.querySelector<HTMLButtonElement>('[aria-label="Previous page"]')!.click();
    expect(pages).toEqual([3, 1]);
  });

  it('cannot go past the last page', () => {
    fixture.componentRef.setInput('page', 3);
    fixture.detectChanges();
    expect(element.querySelector<HTMLButtonElement>('[aria-label="Next page"]')!.disabled).toBeTrue();
  });

  it('changes the page size', () => {
    const select = element.querySelector<HTMLSelectElement>('select')!;
    select.value = '50';
    select.dispatchEvent(new Event('change'));
    expect(sizes).toEqual([50]);
  });

  it('says when there are no records', () => {
    fixture.componentRef.setInput('totalCount', 0);
    fixture.componentRef.setInput('page', 1);
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="pagination-summary"]')!.textContent).toContain('No records');
  });
});
