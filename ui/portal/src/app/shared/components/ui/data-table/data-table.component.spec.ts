import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataTableCellDirective, DataTableColumn, DataTableComponent, DataTableSort, formatCell, truthOf } from './data-table.component';

@Component({
  imports: [DataTableComponent],
  template: `
    <app-data-table [columns]="columns" [rows]="rows()" [loading]="loading()" [sort]="sort" (sortChange)="onSort($event)">
      <ng-template #rowActions let-row>
        <button type="button" class="row-action">{{ row['code'] }}</button>
      </ng-template>
    </app-data-table>
  `,
})
class HostComponent {
  columns: DataTableColumn[] = [
    { key: 'code', label: 'Code', sortable: true },
    { key: 'rate', label: 'Rate', kind: 'decimal', scale: 2 },
    { key: 'active', label: 'Active', kind: 'flag' },
    { key: 'since', label: 'Since', kind: 'date' },
  ];
  rows = signal<Record<string, unknown>[]>([
    { code: 'A', rate: 12.5, active: 'Y', since: '2024-12-25T00:00:00' },
    { code: 'B', rate: null, active: 'N', since: null },
  ]);
  loading = signal(false);
  sort: DataTableSort | null = null;
  changes: (DataTableSort | null)[] = [];

  onSort(sort: DataTableSort | null): void {
    this.sort = sort;
    this.changes.push(sort);
  }
}

@Component({
  imports: [DataTableComponent, DataTableCellDirective],
  template: `
    <app-data-table [columns]="columns" [rows]="rows">
      <ng-template appDataTableCell="code" let-value let-row="row" let-column="column">
        <strong class="custom-cell">{{ column.label }} {{ value }} / {{ row['rate'] }}</strong>
      </ng-template>
    </app-data-table>
  `,
})
class CustomCellHostComponent {
  columns: DataTableColumn[] = [
    { key: 'code', label: 'Code' },
    { key: 'rate', label: 'Rate', kind: 'decimal', scale: 2 },
  ];
  rows: Record<string, unknown>[] = [{ code: 'A', rate: 12.5 }];
}

describe('DataTableComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let element: HTMLElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(HostComponent);
    element = fixture.nativeElement;
    fixture.detectChanges();
  });

  it('formats cells by kind', () => {
    expect(formatCell(12.5, { key: 'x', label: 'x', kind: 'decimal', scale: 2 })).toBe('12.50');
    expect(formatCell('2024-12-25T08:30:00', { key: 'x', label: 'x', kind: 'dateTime' })).toBe('Dec 25, 2024, 08:30 AM');
    expect(formatCell(null, { key: 'x', label: 'x' })).toBe('');
    expect(truthOf('y')).toBeTrue();
    expect(truthOf(false)).toBeFalse();
    expect(truthOf('X')).toBeNull();
  });

  it('renders the rows with their actions', () => {
    const cells = Array.from(element.querySelectorAll('tbody tr:first-child td')).map((cell) => cell.textContent!.trim());
    expect(cells).toEqual(['A', '12.50', 'Yes', 'Dec 25, 2024', 'A']);
    expect(element.querySelectorAll('.row-action').length).toBe(2);
    expect(element.querySelector('tbody tr:nth-child(2)')!.textContent).toContain('No');
  });

  it('cycles the sort: ascending, descending, then none', () => {
    const header = () => element.querySelector<HTMLButtonElement>('[data-sort="code"]')!;
    header().click();
    fixture.detectChanges();
    expect(element.querySelector('th')!.getAttribute('aria-sort')).toBe('ascending');
    header().click();
    fixture.detectChanges();
    expect(element.querySelector('th')!.getAttribute('aria-sort')).toBe('descending');
    header().click();
    fixture.detectChanges();

    expect(fixture.componentInstance.changes).toEqual([{ key: 'code', direction: 'asc' }, { key: 'code', direction: 'desc' }, null]);
    expect(element.querySelector('[data-sort="rate"]')).toBeNull();
  });

  it('renders a custom template for the cells of one column', () => {
    const custom = TestBed.createComponent(CustomCellHostComponent);
    custom.detectChanges();
    const host = custom.nativeElement as HTMLElement;
    const cells = Array.from(host.querySelectorAll('tbody td')).map((cell) => cell.textContent!.trim());

    expect(cells).toEqual(['Code A / 12.5', '12.50']);
    expect(host.querySelector('tbody td:first-child strong.custom-cell')).not.toBeNull();
  });

  it('shows placeholders while loading and a message when empty', () => {
    fixture.componentInstance.rows.set([]);
    fixture.componentInstance.loading.set(true);
    fixture.detectChanges();
    expect(element.querySelectorAll('[data-testid="skeleton-row"]').length).toBe(5);

    fixture.componentInstance.loading.set(false);
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="empty-state"]')!.textContent).toContain('No records found.');
  });
});
