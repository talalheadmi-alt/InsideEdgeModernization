import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { BrnSonnerToaster } from '@spartan-ng/brain/sonner';
import { map } from 'rxjs';
import { ThemeService } from '../../../../core/services/theme.service';

/** Renders the toasts raised through ToastService. Place once, in the root component. */
@Component({
  selector: 'app-toaster',
  imports: [BrnSonnerToaster],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <brn-sonner-toaster
      [theme]="theme()"
      position="top-right"
      richColors
      closeButton
      [duration]="5000"
      [visibleToasts]="4"
      class="font-outfit"
    />
  `,
})
export class ToasterComponent {
  readonly theme = toSignal(inject(ThemeService).isDarkMode$.pipe(map((dark) => (dark ? 'dark' : 'light') as 'dark' | 'light')), {
    initialValue: 'light' as const,
  });
}
