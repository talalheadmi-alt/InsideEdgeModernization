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
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { safeReturnUrl } from '../../core/auth/auth.service';
import { ThemeService } from '../../core/services/theme.service';

const SLIDE_COUNT = 3;
const SLIDE_INTERVAL_MS = 7500;
const REVEAL_SELECTOR = [
  'main > section:not(:first-of-type) h2',
  'main > section:not(:first-of-type) p',
  'main > section:not(:first-of-type) .capability-card',
  'main > section:not(:first-of-type) .reveal-block',
].join(',');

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
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly themeService = inject(ThemeService);
  private readonly browserWindow = this.document.defaultView;
  private timerId: number | undefined;

  @ViewChild('networkVideo') private networkVideo?: ElementRef<HTMLVideoElement>;

  readonly activeSlide = signal(0);
  readonly reducedMotion = signal(this.browserWindow?.matchMedia('(prefers-reduced-motion: reduce)').matches ?? false);
  readonly motionPaused = signal(this.reducedMotion());
  readonly motionButtonLabel = computed(() => (this.motionPaused() ? 'Play page motion' : 'Pause page motion'));
  readonly isDarkMode = toSignal(this.themeService.isDarkMode$, { initialValue: this.themeService.isDarkMode() });
  readonly themeButtonLabel = computed(() => (this.isDarkMode() ? 'Switch to light mode' : 'Switch to dark mode'));
  readonly signInQueryParams: { returnUrl: string } | null;

  constructor() {
    const returnUrl = safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
    this.signInQueryParams = returnUrl === '/' ? null : { returnUrl };

    afterNextRender(() => {
      this.setupSmoothScroll();
      if (!this.reducedMotion()) this.setupScrollMotion();

      if (this.motionPaused()) return;

      this.startTimer();

      const video = this.networkVideo?.nativeElement;
      if (video) {
        video.muted = true;
        void video.play().catch(() => undefined);
      }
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

  toggleTheme(): void {
    this.themeService.toggleTheme();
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

  /**
   * Scrolls to a section of this page in place. A plain `#id` link resolves against `<base href="/">`,
   * so following it would leave /welcome and reload the app at /#id.
   */
  scrollToSection(event: MouseEvent, id: string): void {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;

    const section = this.document.getElementById(id);
    if (!section) return;

    event.preventDefault();
    section.focus({ preventScroll: true });
    section.scrollIntoView({ behavior: this.reducedMotion() ? 'instant' : 'smooth', block: 'start' });
  }

  private setupSmoothScroll(): void {
    const root = this.document.documentElement;
    const previous = root.style.scrollBehavior;
    root.style.scrollBehavior = this.reducedMotion() ? 'auto' : 'smooth';
    this.destroyRef.onDestroy(() => (root.style.scrollBehavior = previous));
  }

  private setupScrollMotion(): void {
    const win = this.browserWindow;
    if (!win) return;

    const targets = Array.from(this.host.nativeElement.querySelectorAll<HTMLElement>(REVEAL_SELECTOR)).filter(
      (el, _i, all) => !all.some((other) => other !== el && other.contains(el)),
    );

    if (typeof IntersectionObserver !== 'undefined') {
      const observer = new IntersectionObserver(
        (entries) => {
          for (const entry of entries) {
            if (!entry.isIntersecting) continue;
            entry.target.classList.add('is-visible');
            observer.unobserve(entry.target);
          }
        },
        { threshold: 0.12, rootMargin: '0px 0px -8% 0px' },
      );
      for (const el of targets) {
        el.classList.add('scroll-reveal');
        const siblingIndex = el.parentElement ? Array.from(el.parentElement.children).indexOf(el) : 0;
        el.style.transitionDelay = `${Math.min(siblingIndex, 5) * 90}ms`;
        observer.observe(el);
      }
      this.destroyRef.onDestroy(() => observer.disconnect());
    }

    const shell = this.host.nativeElement.querySelector<HTMLElement>('.showcase-shell');
    if (!shell) return;
    let frame = 0;
    const update = () => {
      frame = 0;
      const progress = Math.min(Math.max(win.scrollY / (win.innerHeight || 1), 0), 1);
      shell.style.setProperty('--hero-progress', progress.toFixed(3));
    };
    const onScroll = () => {
      if (!frame) frame = win.requestAnimationFrame(update);
    };
    win.addEventListener('scroll', onScroll, { passive: true });
    this.destroyRef.onDestroy(() => {
      win.removeEventListener('scroll', onScroll);
      if (frame) win.cancelAnimationFrame(frame);
    });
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
