import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { NavSearchResult } from '../../../core/navigation/menu.models';
import { NavigationService, searchMenu } from '../../../core/navigation/navigation.service';
import { MenuSearchComponent } from './menu-search.component';

@Component({ template: '' })
class BlankComponent {}

const INDEX: NavSearchResult[] = [
  { id: 'menu-2', label: 'Countries', url: '/setup/countries', path: ['Admin'] },
  { id: 'menu-7', label: 'Order types', url: '/setup/order-types', path: ['Orders'] },
  { id: 'menu-8', label: 'Order status', url: '/setup/order-status', path: ['Orders'] },
];

describe('MenuSearchComponent', () => {
  let fixture: ComponentFixture<MenuSearchComponent>;
  let element: HTMLElement;
  let input: HTMLInputElement;
  let navigateByUrl: jasmine.Spy;

  function type(value: string): void {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  function key(name: string, init: KeyboardEventInit = {}): void {
    input.dispatchEvent(new KeyboardEvent('keydown', { key: name, bubbles: true, ...init }));
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [MenuSearchComponent],
      providers: [
        provideRouter([{ path: '**', component: BlankComponent }]),
        { provide: NavigationService, useValue: { search: (term: string) => searchMenu(INDEX, term) } },
      ],
    });
    navigateByUrl = spyOn(TestBed.inject(Router), 'navigateByUrl').and.resolveTo(true);
    fixture = TestBed.createComponent(MenuSearchComponent);
    element = fixture.nativeElement;
    fixture.detectChanges();
    input = element.querySelector('input')!;
  });

  it('lists the matching screens with their folders', () => {
    type('order');

    const options = Array.from(element.querySelectorAll('[role="option"]'));
    expect(options.length).toBe(2);
    expect(options[0].textContent).toContain('Order types');
    expect(options[0].textContent).toContain('Orders');
    expect(input.getAttribute('aria-expanded')).toBe('true');
  });

  it('opens the highlighted screen with the keyboard', () => {
    type('order');
    key('ArrowDown');
    expect(element.querySelector('[aria-selected="true"]')!.textContent).toContain('Order status');

    key('Enter');
    expect(navigateByUrl).toHaveBeenCalledWith('/setup/order-status');
    expect(element.querySelector('[role="listbox"]')).toBeNull();
    expect(input.value).toBe('');
  });

  it('opens a screen with the mouse', () => {
    type('countries');
    element.querySelector<HTMLElement>('[role="option"]')!.click();

    expect(navigateByUrl).toHaveBeenCalledWith('/setup/countries');
  });

  it('says when nothing matches and closes with Escape', () => {
    type('zzz');
    expect(element.querySelector('[role="listbox"]')!.textContent).toContain('No screens found.');

    key('Escape');
    expect(element.querySelector('[role="listbox"]')).toBeNull();
  });

  it('focuses the search with Ctrl+K', () => {
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'k', ctrlKey: true }));
    expect(document.activeElement).toBe(input);
  });
});
