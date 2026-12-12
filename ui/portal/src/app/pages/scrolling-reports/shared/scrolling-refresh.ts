import { DestroyRef, computed, signal } from '@angular/core';

/**
 * The legacy automatic refresh of a scrolling report: a countdown that runs the refresh when it reaches zero and starts
 * again. It starts after the first retrieve, and a user with Update on the screen's refresh operation can stop it
 * ("Stop Automatic Refresh").
 */
export class ScrollingRefresh {
  private timer: ReturnType<typeof setInterval> | null = null;
  private seconds = 0;

  readonly remaining = signal(0);
  readonly stopped = signal(false);
  readonly running = signal(false);
  /** "m:ss" of the countdown. */
  readonly remainingText = computed(() => {
    const total = this.remaining();
    return `${Math.floor(total / 60)}:${String(total % 60).padStart(2, '0')}`;
  });

  constructor(
    destroyRef: DestroyRef,
    private readonly refresh: () => void,
  ) {
    destroyRef.onDestroy(() => this.clear());
  }

  /** Starts (or restarts) the countdown, unless the interval is 0 or the user stopped it. */
  start(seconds: number): void {
    this.seconds = seconds;
    this.clear();
    if (seconds <= 0 || this.stopped()) return;
    this.remaining.set(seconds);
    this.running.set(true);
    this.timer = setInterval(() => this.tick(), 1000);
  }

  /** Stop Automatic Refresh checked or unchecked. */
  setStopped(stopped: boolean): void {
    this.stopped.set(stopped);
    if (stopped) this.clear();
    else if (this.seconds > 0) this.start(this.seconds);
  }

  /** Stops the countdown without changing the user's choice (a new warehouse, Reset). */
  clear(): void {
    if (this.timer !== null) clearInterval(this.timer);
    this.timer = null;
    this.running.set(false);
  }

  private tick(): void {
    const next = this.remaining() - 1;
    if (next > 0) {
      this.remaining.set(next);
      return;
    }
    this.remaining.set(this.seconds);
    this.refresh();
  }
}
