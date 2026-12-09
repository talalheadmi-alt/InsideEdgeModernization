import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  ViewChild,
  computed,
  inject,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import { NavSearchResult } from '../../../core/navigation/menu.models';
import { NavigationService } from '../../../core/navigation/navigation.service';

const IS_MAC = typeof navigator !== 'undefined' && /Mac|iPhone|iPad/.test(navigator.platform || navigator.userAgent);

/** Header search over the user's menu (Ctrl/Cmd+K). Opens the chosen screen. */
@Component({
  selector: 'app-menu-search',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  template: `
    <div class="relative xl:w-80" role="search">
      <div
        class="group/input-group relative flex h-9 w-full min-w-0 items-center rounded-lg border border-gray-200 bg-gray-50 outline-hidden transition-colors has-focus:border-brand-300 has-focus:bg-white has-focus:ring-3 has-focus:ring-brand-500/15 dark:border-gray-800 dark:bg-gray-900 dark:has-focus:border-brand-500/50 dark:has-focus:bg-gray-900"
      >
        <span class="flex items-center ps-3 pe-2 text-gray-400 dark:text-gray-500" aria-hidden="true">
          <svg class="size-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
            <circle cx="11" cy="11" r="8" />
            <path d="m21 21-4.3-4.3" />
          </svg>
        </span>
        <input
          #input
          type="text"
          role="combobox"
          autocomplete="off"
          placeholder="Search screens..."
          aria-label="Search screens"
          aria-controls="menu-search-results"
          aria-autocomplete="list"
          [attr.aria-expanded]="open()"
          [attr.aria-activedescendant]="open() && highlighted() >= 0 ? 'menu-search-' + highlighted() : null"
          [value]="term()"
          (input)="onInput($event)"
          (focus)="open.set(term().trim().length > 0)"
          (keydown)="onKeydown($event)"
          class="h-full min-w-0 flex-1 rounded-none border-0 bg-transparent px-0 py-2 font-sans text-sm text-gray-800 shadow-none ring-0 placeholder:text-gray-400 focus:border-transparent focus:outline-hidden focus:ring-0 dark:bg-transparent dark:text-white/90 dark:placeholder:text-gray-500"
        />
        <kbd
          class="me-2 hidden items-center gap-0.5 rounded-md border border-gray-200 bg-white px-1.5 py-0.5 font-sans text-[11px] font-medium text-gray-500 sm:inline-flex dark:border-gray-700 dark:bg-gray-800 dark:text-gray-400"
        >
          {{ shortcut }}
        </kbd>
      </div>

      @if (open()) {
        <ul
          id="menu-search-results"
          role="listbox"
          class="custom-scrollbar absolute inset-x-0 top-full z-50 mt-2 max-h-80 overflow-y-auto rounded-xl border border-gray-200 bg-white p-1.5 shadow-theme-lg dark:border-gray-800 dark:bg-gray-900"
        >
          @for (result of results(); track result.id; let i = $index) {
            <li
              [id]="'menu-search-' + i"
              role="option"
              [attr.aria-selected]="i === highlighted()"
              (mousedown)="$event.preventDefault()"
              (click)="go(result)"
              (mouseenter)="highlighted.set(i)"
              class="cursor-pointer rounded-lg px-3 py-2"
              [class]="i === highlighted() ? 'bg-gray-100 dark:bg-white/[0.06]' : ''"
            >
              <span class="block text-sm font-medium text-gray-800 dark:text-white/90">{{ result.label }}</span>
              @if (result.path.length) {
                <span class="block text-xs text-gray-500 dark:text-gray-400">{{ result.path.join(' / ') }}</span>
              }
            </li>
          } @empty {
            <li class="px-3 py-2 text-sm text-gray-500 dark:text-gray-400">No screens found.</li>
          }
        </ul>
      }
    </div>
  `,
})
export class MenuSearchComponent {
  private readonly navigation = inject(NavigationService);
  private readonly router = inject(Router);
  private readonly host = inject(ElementRef<HTMLElement>);

  @ViewChild('input') input?: ElementRef<HTMLInputElement>;

  readonly shortcut = IS_MAC ? '⌘ K' : 'Ctrl K';
  readonly term = signal('');
  readonly open = signal(false);
  readonly highlighted = signal(-1);
  readonly results = computed(() => this.navigation.search(this.term()));

  focus(): void {
    this.input?.nativeElement.focus();
    this.input?.nativeElement.select();
  }

  onInput(event: Event): void {
    this.term.set((event.target as HTMLInputElement).value);
    this.open.set(this.term().trim().length > 0);
    this.highlighted.set(this.results().length ? 0 : -1);
  }

  onKeydown(event: KeyboardEvent): void {
    const count = this.results().length;
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        if (count) {
          this.open.set(true);
          this.highlighted.set((this.highlighted() + 1) % count);
        }
        break;
      case 'ArrowUp':
        event.preventDefault();
        if (count) this.highlighted.set((this.highlighted() - 1 + count) % count);
        break;
      case 'Enter': {
        const result = this.results()[this.highlighted()];
        if (this.open() && result) {
          event.preventDefault();
          this.go(result);
        }
        break;
      }
      case 'Escape':
        this.close();
        this.input?.nativeElement.blur();
        break;
    }
  }

  go(result: NavSearchResult): void {
    this.close();
    this.term.set('');
    void this.router.navigateByUrl(result.url);
  }

  close(): void {
    this.open.set(false);
    this.highlighted.set(-1);
  }

  @HostListener('document:keydown', ['$event'])
  onShortcut(event: KeyboardEvent): void {
    if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
      event.preventDefault();
      this.focus();
    }
  }

  @HostListener('document:mousedown', ['$event'])
  onDocumentMouseDown(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) {
      this.close();
    }
  }
}
