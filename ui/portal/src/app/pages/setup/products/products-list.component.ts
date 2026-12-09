import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Maintain > Products (legacy menu "Product Maintain"). Placeholder: replaced by the screen's own component set. */
@Component({
  selector: 'app-products-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<p class="p-6 text-sm text-gray-500 dark:text-gray-400">Products</p>',
})
export class ProductsListComponent {}