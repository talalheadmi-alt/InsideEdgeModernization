import { Component, HostListener, OnDestroy, inject } from '@angular/core';
import { SidebarService } from '../../../core/services/sidebar.service';
import { CommonModule } from '@angular/common';
import { AppSidebarComponent } from '../app-sidebar/app-sidebar.component';
import { BackdropComponent } from '../backdrop/backdrop.component';
import { RouterModule } from '@angular/router';
import { AppHeaderComponent } from '../app-header/app-header.component';
import { AppTopNavComponent } from '../app-top-nav/app-top-nav.component';
import { DialogService } from '../../../core/services/dialog.service';
import { CustomizeService } from '../../../core/services/customize.service';
import { CustomizePanelComponent } from '../../header/customize-panel/customize-panel.component';

/** Page change as in the Apex theme: the old page goes at once and the new one fades in (opacity only, 200 ms, ease-in-out). */
const PAGE_FADE_IN: Keyframe[] = [{ opacity: 0 }, { opacity: 1 }];
const PAGE_FADE_IN_TIMING: KeyframeAnimationOptions = { duration: 200, easing: 'ease-in-out' };

@Component({
  selector: 'app-layout',
  imports: [
    CommonModule,
    RouterModule,
    AppHeaderComponent,
    AppSidebarComponent,
    BackdropComponent,
    AppTopNavComponent,
    CustomizePanelComponent
  ],
  templateUrl: './app-layout.component.html',
})

export class AppLayoutComponent implements OnDestroy {
  private readonly dialogs = inject(DialogService);
  readonly customize = inject(CustomizeService);

  readonly isExpanded$;
  readonly isHovered$;
  readonly isMobileOpen$;

  /** The shell's first page (after a reload or sign-in) appears without a fade, as in Apex. */
  private firstPageShown = false;

  constructor(public sidebarService: SidebarService) {
    this.isExpanded$ = this.sidebarService.isExpanded$;
    this.isHovered$ = this.sidebarService.isHovered$;
    this.isMobileOpen$ = this.sidebarService.isMobileOpen$;
  }

  /**
   * Fades in the page the shell has switched to. The container fades rather than the page itself,
   * because most setup screens have a `display: contents` host, which has no box to fade.
   */
  onPageActivate(container: HTMLElement): void {
    if (!this.firstPageShown) {
      this.firstPageShown = true;
      return;
    }
    container.animate(PAGE_FADE_IN, PAGE_FADE_IN_TIMING);
  }

  /** Leaving the signed-in shell (sign-out, session ended) closes the dialogs its pages opened. */
  ngOnDestroy(): void {
    this.dialogs.closeAll();
  }

  @HostListener('window:resize')
  onResize() {
    if (window.innerWidth >= 1280) {
      this.sidebarService.setMobileOpen(false);
    }
  }

  get containerClasses() {
    return [
      'flex-1',
      'transition-all',
      'duration-300',
      'ease-in-out',
      (this.isExpanded$ || this.isHovered$) ? 'xl:ml-[288px]' : 'xl:ml-[72px]',
      this.isMobileOpen$ ? 'ml-0' : ''
    ];
  }

}
