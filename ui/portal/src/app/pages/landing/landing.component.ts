import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  ViewChild,
  afterNextRender,
  computed,
  inject,
  signal,
} from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { safeReturnUrl } from '../../core/auth/auth.service';

const SLIDE_COUNT = 3;
const SLIDE_INTERVAL_MS = 7500;

@Component({
  selector: 'app-landing',
  imports: [RouterLink],
  templateUrl: './landing.component.html',
  styleUrl: './landing.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingComponent {
  private readonly document = inject(DOCUMENT);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly browserWindow = this.document.defaultView;
  private timerId: number | undefined;

  @ViewChild('networkVideo') private networkVideo?: ElementRef<HTMLVideoElement>;

  readonly activeSlide = signal(0);
  readonly reducedMotion = signal(this.browserWindow?.matchMedia('(prefers-reduced-motion: reduce)').matches ?? false);
  readonly motionPaused = signal(this.reducedMotion());
  readonly motionButtonLabel = computed(() => (this.motionPaused() ? 'Play page motion' : 'Pause page motion'));
  readonly signInQueryParams: { returnUrl: string } | null;

  constructor() {
    const returnUrl = safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
    this.signInQueryParams = returnUrl === '/' ? null : { returnUrl };

    afterNextRender(() => {
      if (!this.motionPaused()) this.startTimer();
    });

    this.destroyRef.onDestroy(() => this.clearTimer());
  }

  selectSlide(index: number): void {
    if (index < 0 || index >= SLIDE_COUNT || index === this.activeSlide()) return;
    this.activeSlide.set(index);
    this.restartTimer();
  }

  nextSlide(): void {
    this.activeSlide.update((current) => (current + 1) % SLIDE_COUNT);
  }

  toggleMotion(): void {
    const shouldPause = !this.motionPaused();
    this.motionPaused.set(shouldPause);

    if (shouldPause) {
      this.clearTimer();
      this.networkVideo?.nativeElement.pause();
      return;
    }

    this.startTimer();
    void this.networkVideo?.nativeElement.play().catch(() => undefined);
  }

  private restartTimer(): void {
    if (this.motionPaused()) return;
    this.clearTimer();
    this.startTimer();
  }

  private startTimer(): void {
    if (!this.browserWindow || this.timerId !== undefined || this.motionPaused()) return;
    this.timerId = this.browserWindow.setInterval(() => this.nextSlide(), SLIDE_INTERVAL_MS);
  }

  private clearTimer(): void {
    if (!this.browserWindow || this.timerId === undefined) return;
    this.browserWindow.clearInterval(this.timerId);
    this.timerId = undefined;
  }
}
