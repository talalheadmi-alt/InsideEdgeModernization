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
    <div class="relative xl:w-107.5" role="search">
      <div
        class="group/input-group relative flex h-11 w-full min-w-0 items-center rounded-[10px] border border-gray-200 bg-transparent shadow-theme-xs outline-hidden transition-colors has-focus:border-brand-300 has-focus:ring-3 has-focus:ring-brand-500/20 dark:border-gray-800 dark:bg-white/3 dark:has-focus:border-brand-500/40"
      >
        <span class="flex items-center ps-3.5 pe-2 text-gray-500 dark:text-gray-400" aria-hidden="true">
          <svg class="size-5" viewBox="0 0 20 20" fill="none">
            <path
              fill-rule="evenodd"
              clip-rule="evenodd"
              d="M3.04175 9.37363C3.04175 5.87693 5.87711 3.04199 9.37508 3.04199C12.8731 3.04199 15.7084 5.87693 15.7084 9.37363C15.7084 12.8703 12.8731 15.7053 9.37508 15.7053C5.87711 15.7053 3.04175 12.8703 3.04175 9.37363ZM9.37508 1.54199C5.04902 1.54199 1.54175 5.04817 1.54175 9.37363C1.54175 13.6991 5.04902 17.2053 9.37508 17.2053C11.2674 17.2053 13.003 16.5344 14.357 15.4176L17.177 18.238C17.4699 18.5309 17.9448 18.5309 18.2377 18.238C18.5306 17.9451 18.5306 17.4703 18.2377 17.1774L15.418 14.3573C16.5365 13.0033 17.2084 11.2669 17.2084 9.37363C17.2084 5.04817 13.7011 1.54199 9.37508 1.54199Z"
              fill="currentColor"
            />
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
          class="h-full flex-1 rounded-none border-0 bg-transparent py-2.5 px-0 font-outfit text-sm text-gray-800 shadow-none ring-0 placeholder:text-gray-400 focus:border-transparent focus:outline-hidden focus:ring-0 dark:bg-transparent dark:text-white/90 dark:placeholder:text-white/30"
        />
        <kbd
          class="me-3.5 hidden items-center gap-0.5 rounded-lg border border-gray-200 bg-gray-50 px-1.75 py-[4.5px] text-xs tracking-[-0.2px] text-gray-500 sm:inline-flex dark:border-gray-800 dark:bg-white/3 dark:text-gray-400"
        >
          {{ shortcut }}
        </kbd>
      </div>

      @if (open()) {
        <ul
          id="menu-search-results"
          role="listbox"
          class="custom-scrollbar absolute inset-x-0 top-full z-50 mt-2 max-h-80 overflow-y-auto rounded-2xl border border-gray-200 bg-white p-2 shadow-theme-lg dark:border-gray-800 dark:bg-gray-900"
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
              [class]="i === highlighted() ? 'bg-gray-100 dark:bg-white/5' : ''"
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
