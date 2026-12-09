import { Component, Input } from '@angular/core';
import { RouterModule } from '@angular/router';

export interface BreadcrumbItem {
  label: string;
  /** Router link; plain text when missing (menu folders). */
  url?: string;
}

@Component({
  selector: 'app-page-breadcrumb',
  imports: [
    RouterModule,
  ],
  host: {
    class: 'block',
  },
  templateUrl: './page-breadcrumb.component.html',
  styles: ``
})
export class PageBreadcrumbComponent {
  @Input() pageTitle = '';
  /** Items between Home and the page title (for example the menu folders above the page). */
  @Input() trail: BreadcrumbItem[] = [];
}
