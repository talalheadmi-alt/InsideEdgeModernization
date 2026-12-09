import { Component, HostListener, inject } from '@angular/core';
import { AsyncPipe } from '@angular/common';
import {
  AccentColor,
  ContainerMode,
  CustomizeService,
  Density,
  LayoutMode,
} from '../../../core/services/customize.service';
import { Theme, ThemeService } from '../../../core/services/theme.service';

interface Option<T extends string> {
  value: T;
  label: string;
  /** SVG path data (24x24 viewBox, stroke icon). */
  icon?: string;
  /** Swatch colour for the accent options. */
  swatch?: string;
}

@Component({
  selector: 'app-customize-panel',
  imports: [AsyncPipe],
  templateUrl: './customize-panel.component.html',
})
export class CustomizePanelComponent {
  readonly customize = inject(CustomizeService);
  private readonly themeService = inject(ThemeService);
  readonly theme$ = this.themeService.theme$;

  readonly themes: Option<Theme>[] = [
    {
      value: 'light',
      label: 'Light',
      icon: 'M12 3v2m0 14v2M5.64 5.64l1.42 1.42m9.88 9.88 1.42 1.42M3 12h2m14 0h2M5.64 18.36l1.42-1.42m9.88-9.88 1.42-1.42M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8Z',
    },
    { value: 'dark', label: 'Dark', icon: 'M21 12.8A9 9 0 1 1 11.2 3 7 7 0 0 0 21 12.8Z' },
    {
      value: 'auto',
      label: 'System',
      icon: 'M4 5h16v11H4zM8 20h8M12 16v4',
    },
  ];

  readonly colors: Option<AccentColor>[] = [
    { value: 'emerald', label: 'Emerald', swatch: 'bg-[#10b981]' },
    { value: 'blue', label: 'Blue', swatch: 'bg-[#0068b4]' },
    { value: 'violet', label: 'Violet', swatch: 'bg-[#7c3aed]' },
    { value: 'rose', label: 'Rose', swatch: 'bg-[#e11d48]' },
    { value: 'orange', label: 'Orange', swatch: 'bg-[#ea580c]' },
    { value: 'slate', label: 'Slate', swatch: 'bg-[#64748b]' },
  ];

  readonly densities: Option<Density>[] = [
    { value: 'compact', label: 'Compact', icon: 'M4 4h16v16H4zM4 9h16M4 14h16' },
    { value: 'comfortable', label: 'Comfortable', icon: 'M4 4h16v16H4zM4 8h16M4 12h16M4 16h16' },
    { value: 'spacious', label: 'Spacious', icon: 'M4 4h16v6H4zM4 14h16v6H4z' },
  ];

  readonly layouts: Option<LayoutMode>[] = [
    { value: 'sidebar', label: 'Sidebar', icon: 'M4 4h16v16H4zM9 4v16' },
    { value: 'topnav', label: 'Top Nav', icon: 'M4 4h16v16H4zM4 9h16' },
  ];

  readonly containers: Option<ContainerMode>[] = [
    { value: 'full', label: 'Full Width', icon: 'M3 5h18v14H3zM3 12h18M7 9l-3 3 3 3M17 9l3 3-3 3' },
    { value: 'boxed', label: 'Boxed', icon: 'M7 5h10v14H7zM3 12h4M17 12h4' },
  ];

  readonly optionBase =
    'flex flex-col items-center justify-center gap-2 rounded-lg border px-3 py-3 text-theme-xs transition-colors';
  readonly optionOn =
    'border-brand-500 bg-brand-50 text-brand-500 dark:border-brand-400 dark:bg-brand-500/10 dark:text-brand-400';
  readonly optionOff =
    'border-gray-200 text-gray-600 hover:bg-gray-50 dark:border-gray-800 dark:text-gray-400 dark:hover:bg-white/5';

  setTheme(theme: Theme): void {
    this.themeService.setTheme(theme);
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.customize.close();
  }
}
