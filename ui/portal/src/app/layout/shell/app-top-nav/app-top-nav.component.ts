import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, HostListener, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterModule } from '@angular/router';
import { filter } from 'rxjs';
import { NavNode } from '../../../core/navigation/menu.models';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';
import { DropdownComponent } from '../../../shared/components/ui/dropdown/dropdown.component';
import { SafeHtmlPipe } from '../../../shared/pipe/safe-html.pipe';
import { isUrlActive } from '../app-sidebar/app-sidebar.component';
import { MENU_ICONS, menuIcon } from '../app-sidebar/menu-icons';

/** Horizontal menu under the header in the Top Nav layout (desktop): the sidebar's menu, top-level folders as dropdowns. */
@Component({
  selector: 'app-top-nav',
  imports: [ButtonComponent, CommonModule, DropdownComponent, RouterModule, SafeHtmlPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app-top-nav.component.html',
})
export class AppTopNavComponent {
  private readonly router = inject(Router);
  readonly navigation = inject(NavigationService);

  readonly fixedLinks = [{ name: 'Dashboard', path: '/', icon: MENU_ICONS.dashboard }];

  readonly currentUrl = signal(this.router.url);
  /** Id of the open top-level folder, or null. */
  readonly openId = signal<string | null>(null);
  /** The open panel lines up with the end of its button when the button sits past the middle of the screen. */
  readonly alignEnd = signal(false);

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe((event) => {
        this.currentUrl.set(event.urlAfterRedirects);
        this.close();
      });
  }

  isActive(link: string | null): boolean {
    return !!link && isUrlActive(this.currentUrl(), link);
  }

  /** A folder is highlighted when the current page is inside it. */
  containsActive(node: NavNode): boolean {
    return node.children.some((child) => (child.children.length ? this.containsActive(child) : this.isActive(child.url)));
  }

  iconFor(node: NavNode): string {
    return menuIcon(node.label, node.children.length > 0);
  }

  toggle(node: NavNode, event: Event): void {
    if (this.openId() === node.id) {
      this.close();
      return;
    }
    const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
    const rtl = getComputedStyle(event.currentTarget as HTMLElement).direction === 'rtl';
    const fromStart = rtl ? window.innerWidth - rect.right : rect.left;
    this.alignEnd.set(fromStart > window.innerWidth / 2);
    this.openId.set(node.id);
  }

  close(): void {
    this.openId.set(null);
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.close();
  }

  retry(): void {
    this.navigation.reload();
  }
}
