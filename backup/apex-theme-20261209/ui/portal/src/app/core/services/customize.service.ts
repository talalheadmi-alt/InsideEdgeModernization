import { Injectable, computed, inject, signal } from '@angular/core';
import { ThemeService } from './theme.service';

export type AccentColor = 'emerald' | 'blue' | 'violet' | 'rose' | 'orange' | 'slate';
export type Density = 'compact' | 'comfortable' | 'spacious';
export type LayoutMode = 'sidebar' | 'topnav';
export type ContainerMode = 'full' | 'boxed';

interface CustomizeSettings {
  color: AccentColor;
  density: Density;
  layout: LayoutMode;
  container: ContainerMode;
}

const STORAGE_KEY = 'customize-settings';

export const DEFAULT_SETTINGS: CustomizeSettings = {
  color: 'blue',
  density: 'comfortable',
  layout: 'sidebar',
  container: 'boxed',
};

/** Holds the dashboard personalization state and mirrors it onto <html> data attributes. */
@Injectable({ providedIn: 'root' })
export class CustomizeService {
  private readonly themeService = inject(ThemeService);

  readonly isOpen = signal(false);
  readonly isTopNav = computed(() => this.layout() === 'topnav');
  readonly color = signal<AccentColor>(DEFAULT_SETTINGS.color);
  readonly density = signal<Density>(DEFAULT_SETTINGS.density);
  readonly layout = signal<LayoutMode>(DEFAULT_SETTINGS.layout);
  readonly container = signal<ContainerMode>(DEFAULT_SETTINGS.container);

  constructor() {
    const saved = this.load();
    this.color.set(saved.color);
    this.density.set(saved.density);
    this.layout.set(saved.layout);
    this.container.set(saved.container);
    this.apply();
  }

  open(): void {
    this.isOpen.set(true);
  }

  close(): void {
    this.isOpen.set(false);
  }

  setColor(value: AccentColor): void {
    this.color.set(value);
    this.persist();
  }

  setDensity(value: Density): void {
    this.density.set(value);
    this.persist();
  }

  setLayout(value: LayoutMode): void {
    this.layout.set(value);
    this.persist();
  }

  setContainer(value: ContainerMode): void {
    this.container.set(value);
    this.persist();
  }

  reset(): void {
    this.color.set(DEFAULT_SETTINGS.color);
    this.density.set(DEFAULT_SETTINGS.density);
    this.layout.set(DEFAULT_SETTINGS.layout);
    this.container.set(DEFAULT_SETTINGS.container);
    this.themeService.setTheme('light');
    this.persist();
  }

  private persist(): void {
    if (typeof localStorage !== 'undefined') {
      localStorage.setItem(
        STORAGE_KEY,
        JSON.stringify({
          color: this.color(),
          density: this.density(),
          layout: this.layout(),
          container: this.container(),
        } satisfies CustomizeSettings),
      );
    }
    this.apply();
  }

  private apply(): void {
    if (typeof document === 'undefined') return;
    const root = document.documentElement;
    root.dataset['color'] = this.color();
    root.dataset['density'] = this.density();
  }

  private load(): CustomizeSettings {
    try {
      const raw = typeof localStorage !== 'undefined' ? localStorage.getItem(STORAGE_KEY) : null;
      return { ...DEFAULT_SETTINGS, ...(raw ? (JSON.parse(raw) as Partial<CustomizeSettings>) : {}) };
    } catch {
      return { ...DEFAULT_SETTINGS };
    }
  }
}
